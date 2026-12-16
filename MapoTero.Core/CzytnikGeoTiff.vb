Option Strict On
Option Explicit On

Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions
Imports BitMiracle.LibTiff.Classic

''' <summary>
''' Wyjątek zgłaszany przy próbie wczytania numerycznego modelu terenu (DEM/NMT) zamiast obrazu mapy.
''' </summary>
Public Class GeoTiffWysokosciowyException
    Inherits IOException

    Public Sub New(komunikat As String)
        MyBase.New(komunikat)
    End Sub
End Class

''' <summary>
''' Georeferencja afiniczna rastra (zgodna z world file / ModelTransformationTag):
'''   X_mapy = A * kolumna + B * wiersz + C
'''   Y_mapy = D * kolumna + E * wiersz + F
''' </summary>
Public NotInheritable Class GeoreferencjaGeoTiff
    Public Property A As Double
    Public Property B As Double
    Public Property C As Double
    Public Property D As Double
    Public Property E As Double
    Public Property F As Double
    Public Property KodEpsg As Integer?
    Public Property ZrodloGeoreferencji As String = String.Empty
    Public Property ZrodloCrs As String = String.Empty

    Public Function PikselNaWspolrzedne(px As Double, py As Double) As (X As Double, Y As Double)
        Return (A * px + B * py + C, D * px + E * py + F)
    End Function
End Class

''' <summary>Lekkie metadane rastra TIFF/GeoTIFF bez inicjalizacji bufora bloków ani dekodowania pikseli.</summary>
Public NotInheritable Class MetadaneGeoTiff
    Public Property Szerokosc As Integer
    Public Property Wysokosc As Integer
    Public Property CzyWysokosciowyNmt As Boolean
    Public Property MaGeoreferencje As Boolean
    Public Property Georeferencja As GeoreferencjaGeoTiff
End Class

''' <summary>
''' Strumieniowy czytnik zewnętrznych plików GeoTIFF oparty na BitMiracle.LibTiff.NET (.NET 10).
''' Wykorzystuje ReadRGBAStrip / ReadRGBATile z buforem LRU, poprawnie obsługuje dolną krawędź pasów/kafli
''' oraz odrzuca siatki wysokościowe DEM/NMT (16-bit INT i 32-bit float).
''' </summary>
Public NotInheritable Class CzytnikGeoTiff
    Implements IDisposable

    Private Const TagModelPixelScale As TiffTag = CType(33550, TiffTag)
    Private Const TagModelTiepoint As TiffTag = CType(33922, TiffTag)
    Private Const TagModelTransformation As TiffTag = CType(34264, TiffTag)
    Private Const TagGeoKeyDirectory As TiffTag = CType(34735, TiffTag)

    Private Const KeyModelType As Integer = 1024
    Private Const KeyGeographicType As Integer = 2048
    Private Const KeyProjectedCSType As Integer = 3072
    Private Const KeyRasterType As Integer = 1025
    Private Const RasterPixelIsPoint As Integer = 2

    Private Shared ReadOnly _lockExtender As New Object()
    Private Shared _extenderZarejestrowany As Boolean = False
    Private Shared _poprzedniExtender As Tiff.TiffExtendProc = Nothing

    Private _tiff As Tiff
    Private _disposed As Boolean = False

    Public ReadOnly Property Szerokosc As Integer
    Public ReadOnly Property Wysokosc As Integer
    Public ReadOnly Property CzyKafelkowany As Boolean
    Public ReadOnly Property SzerokoscKafla As Integer
    Public ReadOnly Property WysokoscKafla As Integer
    Public ReadOnly Property WierszyWPasie As Integer
    Public ReadOnly Property Georeferencja As GeoreferencjaGeoTiff

    Private ReadOnly _maksBlokowWCache As Integer
    Private ReadOnly _cacheSlownik As New Dictionary(Of Long, LinkedListNode(Of WpisBloku))()
    Private ReadOnly _cacheLru As New LinkedList(Of WpisBloku)()
    Private ReadOnly _lockOdczyt As New Object()

    Private NotInheritable Class WpisBloku
        Public Klucz As Long
        Public BuforAbgr As Integer()
        Public RealnaWysokosc As Integer
    End Class

    Public Sub New(sciezkaPliku As String, Optional maksBlokowWCache As Integer = 24)
        If Not File.Exists(sciezkaPliku) Then
            Throw New FileNotFoundException("Nie znaleziono pliku GeoTIFF.", sciezkaPliku)
        End If

        ZarejestrujTagiGeoTiff()
        _maksBlokowWCache = Math.Max(4, maksBlokowWCache)

        _tiff = Tiff.Open(sciezkaPliku, "r")
        If _tiff Is Nothing Then
            Throw New InvalidDataException(String.Format("Nie można otworzyć pliku jako prawidłowego TIFF/GeoTIFF: {0}", sciezkaPliku))
        End If

        Try
            WalidujZeToObrazRastrowy()

            Szerokosc = PobierzIntTag(_tiff, TiffTag.IMAGEWIDTH, 0)
            Wysokosc = PobierzIntTag(_tiff, TiffTag.IMAGELENGTH, 0)
            If Szerokosc <= 0 OrElse Wysokosc <= 0 Then
                Throw New InvalidDataException("Plik GeoTIFF ma nieprawidłowe wymiary obrazu.")
            End If

            CzyKafelkowany = _tiff.IsTiled()
            If CzyKafelkowany Then
                SzerokoscKafla = PobierzIntTag(_tiff, TiffTag.TILEWIDTH, 256)
                WysokoscKafla = PobierzIntTag(_tiff, TiffTag.TILELENGTH, 256)
                If SzerokoscKafla <= 0 OrElse WysokoscKafla <= 0 Then
                    Throw New InvalidDataException("Plik GeoTIFF ma nieprawidłowe wymiary kafli.")
                End If
            Else
                WierszyWPasie = PobierzIntTag(_tiff, TiffTag.ROWSPERSTRIP, Wysokosc)
                WierszyWPasie = Math.Min(Wysokosc, If(WierszyWPasie <= 0, Wysokosc, WierszyWPasie))
            End If

            Georeferencja = OdczytajGeoreferencje(_tiff, sciezkaPliku)
        Catch
            _tiff.Dispose()
            _tiff = Nothing
            Throw
        End Try
    End Sub

    ''' <summary>
    ''' Odczytuje wymiary, informację o rastrze NMT oraz georeferencję bez tworzenia bufora kafli i bez wyjątku przy braku georeferencji.
    ''' </summary>
    Public Shared Function OdczytajMetadane(sciezkaPliku As String) As MetadaneGeoTiff
        If Not File.Exists(sciezkaPliku) Then
            Throw New FileNotFoundException("Nie znaleziono pliku GeoTIFF.", sciezkaPliku)
        End If

        ZarejestrujTagiGeoTiff()
        Using tiff = BitMiracle.LibTiff.Classic.Tiff.Open(sciezkaPliku, "r")
            If tiff Is Nothing Then
                Throw New InvalidDataException(String.Format("Nie można otworzyć pliku jako prawidłowego TIFF/GeoTIFF: {0}", sciezkaPliku))
            End If

            Dim wynik As New MetadaneGeoTiff With {
                .Szerokosc = PobierzIntTag(tiff, TiffTag.IMAGEWIDTH, 0),
                .Wysokosc = PobierzIntTag(tiff, TiffTag.IMAGELENGTH, 0),
                .CzyWysokosciowyNmt = CzyRasterWysokosciowy(tiff)
            }
            If wynik.Szerokosc <= 0 OrElse wynik.Wysokosc <= 0 Then
                Throw New InvalidDataException("Plik TIFF ma nieprawidłowe wymiary obrazu.")
            End If

            Dim geo As GeoreferencjaGeoTiff = Nothing
            If SprobujOdczytacGeoreferencje(tiff, sciezkaPliku, geo) Then
                wynik.MaGeoreferencje = True
                wynik.Georeferencja = geo
            Else
                wynik.MaGeoreferencje = False
                wynik.Georeferencja = geo
            End If
            Return wynik
        End Using
    End Function

    Private Shared Sub ZarejestrujTagiGeoTiff()
        SyncLock _lockExtender
            If _extenderZarejestrowany Then Return
            _poprzedniExtender = Tiff.SetTagExtender(AddressOf RozszerzTagiGeoTiff)
            _extenderZarejestrowany = True
        End SyncLock
    End Sub

    Private Shared Sub RozszerzTagiGeoTiff(tif As Tiff)
        Dim pola As TiffFieldInfo() = {
            New TiffFieldInfo(TagModelPixelScale, -1, -1, TiffType.DOUBLE, FieldBit.Custom, True, True, "ModelPixelScaleTag"),
            New TiffFieldInfo(TagModelTiepoint, -1, -1, TiffType.DOUBLE, FieldBit.Custom, True, True, "ModelTiepointTag"),
            New TiffFieldInfo(TagModelTransformation, -1, -1, TiffType.DOUBLE, FieldBit.Custom, True, True, "ModelTransformationTag"),
            New TiffFieldInfo(TagGeoKeyDirectory, -1, -1, TiffType.SHORT, FieldBit.Custom, True, True, "GeoKeyDirectoryTag")
        }
        tif.MergeFieldInfo(pola, pola.Length)
        If _poprzedniExtender IsNot Nothing Then
            _poprzedniExtender.Invoke(tif)
        End If
    End Sub

    Private Sub WalidujZeToObrazRastrowy()
        Dim sampleFormat As Integer = PobierzIntTag(_tiff, TiffTag.SAMPLEFORMAT, CInt(BitMiracle.LibTiff.Classic.SampleFormat.UINT))
        Dim bitsPerSample As Integer = PobierzIntTag(_tiff, TiffTag.BITSPERSAMPLE, 8)
        Dim samplesPerPixel As Integer = PobierzIntTag(_tiff, TiffTag.SAMPLESPERPIXEL, 1)

        If sampleFormat = CInt(BitMiracle.LibTiff.Classic.SampleFormat.IEEEFP) Then
            Throw New GeoTiffWysokosciowyException(
                "Wskazany plik GeoTIFF zawiera numeryczny model terenu / dane zmiennoprzecinkowe (32-bit float DEM/NMT), a nie obraz mapy.")
        End If

        If sampleFormat = CInt(BitMiracle.LibTiff.Classic.SampleFormat.INT) AndAlso samplesPerPixel = 1 AndAlso bitsPerSample >= 16 Then
            Throw New GeoTiffWysokosciowyException(
                "Wskazany plik GeoTIFF zawiera 16-bitową siatkę wysokościową (signed INT DEM/NMT), a nie obraz mapy.")
        End If
    End Sub

    Private Shared Function CzyRasterWysokosciowy(tiff As Tiff) As Boolean
        Dim sampleFormat As Integer = PobierzIntTag(tiff, TiffTag.SAMPLEFORMAT, CInt(BitMiracle.LibTiff.Classic.SampleFormat.UINT))
        Dim bitsPerSample As Integer = PobierzIntTag(tiff, TiffTag.BITSPERSAMPLE, 8)
        Dim samplesPerPixel As Integer = PobierzIntTag(tiff, TiffTag.SAMPLESPERPIXEL, 1)
        If sampleFormat = CInt(BitMiracle.LibTiff.Classic.SampleFormat.IEEEFP) Then Return True
        Return sampleFormat = CInt(BitMiracle.LibTiff.Classic.SampleFormat.INT) AndAlso samplesPerPixel = 1 AndAlso bitsPerSample >= 16
    End Function

    Public Function WytnijFragmentBgra(x As Integer, y As Integer, szer As Integer, wys As Integer) As Byte()
        If _disposed Then Throw New ObjectDisposedException(NameOf(CzytnikGeoTiff))
        If szer <= 0 OrElse wys <= 0 Then
            Return Array.Empty(Of Byte)()
        End If

        Dim rozmiarBajty As Long = CLng(szer) * CLng(wys) * 4L
        If rozmiarBajty > Integer.MaxValue Then
            Throw New ArgumentOutOfRangeException(NameOf(szer), "Żądany fragment GeoTIFF przekracza dopuszczalny rozmiar bufora.")
        End If

        Dim wynik(CInt(rozmiarBajty) - 1) As Byte

        SyncLock _lockOdczyt
            For dy As Integer = 0 To wys - 1
                Dim currY As Integer = y + dy
                If currY < 0 OrElse currY >= Wysokosc Then Continue For

                Dim bazaWierszaDst As Integer = dy * szer * 4

                If CzyKafelkowany Then
                    KopiujWierszZKafli(currY, x, szer, wynik, bazaWierszaDst)
                Else
                    KopiujWierszZPasa(currY, x, szer, wynik, bazaWierszaDst)
                End If
            Next
        End SyncLock

        Return wynik
    End Function

    ''' <summary>Odczytuje pojedynczy piksel BGRA z wykorzystaniem pamięci podręcznej LRU bez alokacji tablicy pośredniej.</summary>
    Public Function PobierzPikselBgra(px As Integer, py As Integer, ByRef b As Byte, ByRef g As Byte, ByRef r As Byte, ByRef a As Byte) As Boolean
        If _disposed Then Throw New ObjectDisposedException(NameOf(CzytnikGeoTiff))
        If px < 0 OrElse px >= Szerokosc OrElse py < 0 OrElse py >= Wysokosc Then Return False

        SyncLock _lockOdczyt
            Dim abgr As Integer
            If CzyKafelkowany Then
                Dim kafelStartX As Integer = (px \ SzerokoscKafla) * SzerokoscKafla
                Dim kafelStartY As Integer = (py \ WysokoscKafla) * WysokoscKafla
                Dim blok As WpisBloku = PobierzKafelZLru(kafelStartX, kafelStartY)
                Dim lokalneX As Integer = px - kafelStartX
                Dim lokalneY As Integer = py - kafelStartY
                Dim odwroconeY As Integer = WysokoscKafla - 1 - lokalneY
                abgr = blok.BuforAbgr((odwroconeY * SzerokoscKafla) + lokalneX)
            Else
                Dim pasStartY As Integer = (py \ WierszyWPasie) * WierszyWPasie
                Dim blok As WpisBloku = PobierzPasZLru(pasStartY)
                Dim lokalneY As Integer = py - pasStartY
                Dim odwroconeY As Integer = blok.RealnaWysokosc - 1 - lokalneY
                abgr = blok.BuforAbgr((odwroconeY * Szerokosc) + px)
            End If
            b = CByte(Tiff.GetB(abgr))
            g = CByte(Tiff.GetG(abgr))
            r = CByte(Tiff.GetR(abgr))
            a = CByte(Tiff.GetA(abgr))
        End SyncLock

        Return True
    End Function

    Private Sub KopiujWierszZPasa(currY As Integer, startX As Integer, szer As Integer, dst As Byte(), bazaDst As Integer)
        Dim pasStartY As Integer = (currY \ WierszyWPasie) * WierszyWPasie
        Dim blok As WpisBloku = PobierzPasZLru(pasStartY)

        ' Ostatni niepełny pas: odwracanie względem realneWiersze - 1 - y
        Dim lokalneY As Integer = currY - pasStartY
        Dim odwroconeY As Integer = blok.RealnaWysokosc - 1 - lokalneY
        Dim bazaSrc As Integer = odwroconeY * Szerokosc

        For dx As Integer = 0 To szer - 1
            Dim px As Integer = startX + dx
            If px < 0 OrElse px >= Szerokosc Then Continue For

            Dim abgr As Integer = blok.BuforAbgr(bazaSrc + px)
            Dim di As Integer = bazaDst + (dx * 4)
            dst(di) = CByte(Tiff.GetB(abgr))
            dst(di + 1) = CByte(Tiff.GetG(abgr))
            dst(di + 2) = CByte(Tiff.GetR(abgr))
            dst(di + 3) = CByte(Tiff.GetA(abgr))
        Next
    End Sub

    Private Sub KopiujWierszZKafli(currY As Integer, startX As Integer, szer As Integer, dst As Byte(), bazaDst As Integer)
        Dim kafelStartY As Integer = (currY \ WysokoscKafla) * WysokoscKafla
        Dim lokalneY As Integer = currY - kafelStartY

        ' Kafel (także niepełny dolny): odwracanie zawsze względem tileLength - 1 - y ze stałym krokiem tileWidth
        Dim odwroconeY As Integer = WysokoscKafla - 1 - lokalneY
        Dim bazaWierszaKafla As Integer = odwroconeY * SzerokoscKafla

        Dim dx As Integer = 0
        While dx < szer
            Dim px As Integer = startX + dx
            If px < 0 OrElse px >= Szerokosc Then
                dx += 1
                Continue While
            End If

            Dim kafelStartX As Integer = (px \ SzerokoscKafla) * SzerokoscKafla
            Dim blok As WpisBloku = PobierzKafelZLru(kafelStartX, kafelStartY)
            Dim lokalneX As Integer = px - kafelStartX
            Dim doSkopiowania As Integer = Math.Min(SzerokoscKafla - lokalneX, Math.Min(szer - dx, Szerokosc - px))

            For k As Integer = 0 To doSkopiowania - 1
                Dim abgr As Integer = blok.BuforAbgr(bazaWierszaKafla + lokalneX + k)
                Dim di As Integer = bazaDst + ((dx + k) * 4)
                dst(di) = CByte(Tiff.GetB(abgr))
                dst(di + 1) = CByte(Tiff.GetG(abgr))
                dst(di + 2) = CByte(Tiff.GetR(abgr))
                dst(di + 3) = CByte(Tiff.GetA(abgr))
            Next

            dx += doSkopiowania
        End While
    End Sub

    Private Function PobierzPasZLru(pasStartY As Integer) As WpisBloku
        Dim klucz As Long = pasStartY
        Dim wezel As LinkedListNode(Of WpisBloku) = Nothing
        If _cacheSlownik.TryGetValue(klucz, wezel) Then
            _cacheLru.Remove(wezel)
            _cacheLru.AddFirst(wezel)
            Return wezel.Value
        End If

        Dim realnaWys As Integer = Math.Min(WierszyWPasie, Wysokosc - pasStartY)
        Dim liczbaPikseli As Long = CLng(Szerokosc) * CLng(realnaWys)
        If liczbaPikseli <= 0 OrElse liczbaPikseli > (Integer.MaxValue \ 4) Then
            Throw New IOException("Rozmiar pasa GeoTIFF przekracza dopuszczalną pojemność bufora.")
        End If
        Dim bufor(CInt(liczbaPikseli) - 1) As Integer
        If Not _tiff.ReadRGBAStrip(pasStartY, bufor) Then
            Throw New IOException(String.Format("Błąd dekodowania pasa GeoTIFF (wiersz {0}).", pasStartY))
        End If

        Return DodajDoLru(klucz, bufor, realnaWys)
    End Function

    Private Function PobierzKafelZLru(kafelStartX As Integer, kafelStartY As Integer) As WpisBloku
        Dim klucz As Long = (CLng(kafelStartY) << 32) Or CLng(kafelStartX)
        Dim wezel As LinkedListNode(Of WpisBloku) = Nothing
        If _cacheSlownik.TryGetValue(klucz, wezel) Then
            _cacheLru.Remove(wezel)
            _cacheLru.AddFirst(wezel)
            Return wezel.Value
        End If

        Dim bufor((SzerokoscKafla * WysokoscKafla) - 1) As Integer
        If Not _tiff.ReadRGBATile(kafelStartX, kafelStartY, bufor) Then
            Throw New IOException(String.Format("Błąd dekodowania kafla GeoTIFF ({0}, {1}).", kafelStartX, kafelStartY))
        End If

        Return DodajDoLru(klucz, bufor, WysokoscKafla)
    End Function

    Private Function DodajDoLru(klucz As Long, bufor As Integer(), realnaWys As Integer) As WpisBloku
        Dim wpis As New WpisBloku() With {
            .Klucz = klucz,
            .BuforAbgr = bufor,
            .RealnaWysokosc = realnaWys
        }
        Dim nowyWezel As New LinkedListNode(Of WpisBloku)(wpis)
        _cacheLru.AddFirst(nowyWezel)
        _cacheSlownik(klucz) = nowyWezel

        While _cacheLru.Count > _maksBlokowWCache
            Dim najstarszy As LinkedListNode(Of WpisBloku) = _cacheLru.Last
            _cacheLru.RemoveLast()
            _cacheSlownik.Remove(najstarszy.Value.Klucz)
        End While

        Return wpis
    End Function

    Private Shared Function OdczytajGeoreferencje(tiff As Tiff, sciezkaTiff As String) As GeoreferencjaGeoTiff
        Dim geo As GeoreferencjaGeoTiff = Nothing
        If Not SprobujOdczytacGeoreferencje(tiff, sciezkaTiff, geo) Then
            Throw New InvalidDataException(
                "Plik TIFF nie posiada tagów georeferencji GeoTIFF ani pliku towarzyszącego (.tfw / .tifw / .wld).")
        End If
        Return geo
    End Function

    Private Shared Function SprobujOdczytacGeoreferencje(tiff As Tiff, sciezkaTiff As String, ByRef geo As GeoreferencjaGeoTiff) As Boolean
        geo = New GeoreferencjaGeoTiff()
        Dim maTransformacje As Boolean = False

        Dim trans As Double() = PobierzDoubleArrayTag(tiff, TagModelTransformation)
        If trans IsNot Nothing AndAlso trans.Length >= 16 Then
            geo.A = trans(0)
            geo.B = trans(1)
            geo.C = trans(3)
            geo.D = trans(4)
            geo.E = trans(5)
            geo.F = trans(7)
            ' PixelIsPoint umieszcza (0,0) w środku piksela; przy obrocie oba wektory przesuwają narożnik.
            If OdczytajGeoKeyWartosc(tiff, KeyRasterType).GetValueOrDefault() = RasterPixelIsPoint Then
                geo.C -= 0.5 * (geo.A + geo.B)
                geo.F -= 0.5 * (geo.D + geo.E)
            End If
            geo.ZrodloGeoreferencji = "GeoTIFF (ModelTransformationTag)"
            maTransformacje = True
        Else
            Dim skala As Double() = PobierzDoubleArrayTag(tiff, TagModelPixelScale)
            Dim punkty As Double() = PobierzDoubleArrayTag(tiff, TagModelTiepoint)
            If skala IsNot Nothing AndAlso skala.Length >= 2 AndAlso punkty IsNot Nothing AndAlso punkty.Length >= 6 AndAlso
               skala(0) <> 0 AndAlso skala(1) <> 0 Then
                Dim iPx As Double = punkty(0)
                Dim jPy As Double = punkty(1)
                Dim xMap As Double = punkty(3)
                Dim yMap As Double = punkty(4)
                geo.A = skala(0)
                geo.B = 0.0
                geo.C = xMap - (iPx * skala(0))
                geo.D = 0.0
                geo.E = -Math.Abs(skala(1))
                geo.F = yMap + (jPy * Math.Abs(skala(1)))
                Dim rasterType As Integer? = OdczytajGeoKeyWartosc(tiff, KeyRasterType)
                If rasterType.HasValue AndAlso rasterType.Value = RasterPixelIsPoint Then
                    geo.C -= 0.5 * geo.A
                    geo.F -= 0.5 * geo.E
                End If
                geo.ZrodloGeoreferencji = "GeoTIFF (ModelPixelScale + ModelTiepoint)"
                maTransformacje = True
            Else
                maTransformacje = SprobujWczytacWorldFile(sciezkaTiff, geo)
            End If
        End If

        Dim epsgTag As Integer? = OdczytajEpsgZGeoKeys(tiff)
        If epsgTag.HasValue Then
            geo.KodEpsg = epsgTag
            geo.ZrodloCrs = String.Format("GeoTIFF GeoKey (EPSG:{0})", epsgTag.Value)
        Else
            Dim sciezkaPrj As String = Path.ChangeExtension(sciezkaTiff, ".prj")
            If File.Exists(sciezkaPrj) Then
                Dim epsgPrj As Integer? = RozpoznajEpsgZPlikuPrj(File.ReadAllText(sciezkaPrj))
                If epsgPrj.HasValue Then
                    geo.KodEpsg = epsgPrj
                    geo.ZrodloCrs = String.Format("Plik .prj (EPSG:{0})", epsgPrj.Value)
                End If
            End If
        End If

        Return maTransformacje
    End Function

    Private Shared Function OdczytajGeoKeyWartosc(tiff As Tiff, szukanyKeyId As Integer) As Integer?
        Dim pole As FieldValue() = tiff.GetField(TagGeoKeyDirectory)
        If pole Is Nothing OrElse pole.Length < 2 Then Return Nothing

        Dim klucze As Short() = pole(1).ToShortArray()
        If klucze Is Nothing OrElse klucze.Length < 4 Then Return Nothing

        Dim liczbaKluczy As Integer = CInt(klucze(3)) And &HFFFF
        For i As Integer = 0 To liczbaKluczy - 1
            Dim baza As Integer = 4 + (i * 4)
            If baza + 3 >= klucze.Length Then Exit For
            Dim keyId As Integer = CInt(klucze(baza)) And &HFFFF
            Dim tiffTagLoc As Integer = CInt(klucze(baza + 1)) And &HFFFF
            Dim wartosc As Integer = CInt(klucze(baza + 3)) And &HFFFF
            If keyId = szukanyKeyId AndAlso tiffTagLoc = 0 Then Return wartosc
        Next
        Return Nothing
    End Function

    Private Shared Function OdczytajEpsgZGeoKeys(tiff As Tiff) As Integer?
        Dim pole As FieldValue() = tiff.GetField(TagGeoKeyDirectory)
        If pole Is Nothing OrElse pole.Length < 2 Then Return Nothing

        Dim klucze As Short() = pole(1).ToShortArray()
        If klucze Is Nothing OrElse klucze.Length < 4 Then Return Nothing

        ' Bezalokacyjne rzutowanie bez znaku (obsługuje kody EPSG >= 32768, np. UTM 32633-32635)
        Dim liczbaKluczy As Integer = CInt(klucze(3)) And &HFFFF
        Dim epsgProj As Integer? = Nothing
        Dim epsgGeog As Integer? = Nothing
        Dim modelType As Integer = 0
        Dim projUzytkownika As Boolean = False

        For i As Integer = 0 To liczbaKluczy - 1
            Dim baza As Integer = 4 + (i * 4)
            If baza + 3 >= klucze.Length Then Exit For

            Dim keyId As Integer = CInt(klucze(baza)) And &HFFFF
            Dim tiffTagLoc As Integer = CInt(klucze(baza + 1)) And &HFFFF
            Dim wartosc As Integer = CInt(klucze(baza + 3)) And &HFFFF

            If tiffTagLoc <> 0 Then Continue For
            If keyId = KeyModelType Then modelType = wartosc
            If keyId = KeyProjectedCSType AndAlso wartosc = 32767 Then projUzytkownika = True
            If wartosc > 0 AndAlso wartosc <> 32767 Then
                If keyId = KeyProjectedCSType Then epsgProj = wartosc
                If keyId = KeyGeographicType Then epsgGeog = wartosc
            End If
        Next

        ' układ odwzorowany bez kodu EPSG (32767 - zdefiniowany przez użytkownika) ma w kluczu 2048 tylko układ bazowy
        ' (np. 4326) - zwrócenie go przesuwało mapę w złe miejsce; Nothing pozwala odczytać .prj albo wybrać układ (MT-BUG-020)
        If epsgProj Is Nothing AndAlso (projUzytkownika OrElse modelType = 1) Then Return Nothing
        Return If(epsgProj, epsgGeog)
    End Function

    Private Shared Function SprobujWczytacWorldFile(sciezkaTiff As String, geo As GeoreferencjaGeoTiff) As Boolean
        Dim katalog As String = If(Path.GetDirectoryName(sciezkaTiff), String.Empty)
        Dim baza As String = Path.Combine(katalog, Path.GetFileNameWithoutExtension(sciezkaTiff))
        ' .wld na końcu: MapoTero zapisuje w nim współrzędne WGS84 (dla .points), a nie układu rastra (MT-015)
        Dim kandydaci As String() = {baza & ".tfw", baza & ".tifw", sciezkaTiff & "w", baza & ".wld"}

        For Each plik As String In kandydaci
            If Not File.Exists(plik) Then Continue For
            Dim linie As String() = File.ReadAllLines(plik) _
                .Where(Function(l) Not String.IsNullOrWhiteSpace(l)) _
                .ToArray()
            If linie.Length < 6 Then Continue For

            Dim v(5) As Double
            Dim ok As Boolean = True
            For i As Integer = 0 To 5
                If Not Double.TryParse(linie(i).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, v(i)) Then
                    ok = False
                    Exit For
                End If
            Next
            If Not ok Then Continue For
            If plik.EndsWith(".wld", StringComparison.OrdinalIgnoreCase) AndAlso CzyWldWStopniachDlaUkladuMetrycznego(sciezkaTiff, v) Then Continue For

            geo.A = v(0)
            geo.D = v(1)
            geo.B = v(2)
            geo.E = v(3)
            geo.C = v(4) - (0.5 * v(0)) - (0.5 * v(2))
            geo.F = v(5) - (0.5 * v(1)) - (0.5 * v(3))
            geo.ZrodloGeoreferencji = String.Format("World file ({0})", Path.GetFileName(plik))
            Return True
        Next

        Return False
    End Function

    ''' <summary>
    ''' Czy plik .wld ma współrzędne w stopniach (jak .wld zapisywany przez MapoTero), choć .prj obok rastra opisuje
    ''' układ metryczny - wtedy .wld nie opisuje położenia tego rastra.
    ''' </summary>
    Private Shared Function CzyWldWStopniachDlaUkladuMetrycznego(sciezkaTiff As String, v As Double()) As Boolean
        Dim wStopniach = Math.Abs(v(0)) < 1 AndAlso Math.Abs(v(3)) < 1 AndAlso Math.Abs(v(4)) <= 180 AndAlso Math.Abs(v(5)) <= 90
        If Not wStopniach Then Return False
        Dim sciezkaPrj = Path.ChangeExtension(sciezkaTiff, ".prj")
        If Not File.Exists(sciezkaPrj) Then Return False
        Dim epsg = RozpoznajEpsgZPlikuPrj(File.ReadAllText(sciezkaPrj))
        Return epsg.HasValue AndAlso epsg.Value <> 4326 AndAlso epsg.Value <> 4258
    End Function

    Public Shared Function RozpoznajEpsgZPlikuPrj(wkt As String) As Integer?
        If String.IsNullOrWhiteSpace(wkt) Then Return Nothing

        Dim u As String = wkt.ToUpperInvariant()
        Dim czyProjekcja As Boolean = u.Contains("PROJCS") OrElse u.Contains("PROJCRS")
        Dim idxProj As Integer = Math.Max(u.IndexOf("PROJECTION", StringComparison.Ordinal),
                                          u.IndexOf("CONVERSION", StringComparison.Ordinal))
        Dim dopasowania As MatchCollection = Regex.Matches(wkt, "(?:AUTHORITY|ID)\s*\[\s*""EPSG""\s*,\s*""?(\d{4,5})""?\s*\]", RegexOptions.IgnoreCase)
        For i As Integer = dopasowania.Count - 1 To 0 Step -1
            Dim m As Match = dopasowania(i)
            Dim kod As Integer
            If Not Integer.TryParse(m.Groups(1).Value, NumberStyles.Integer, CultureInfo.InvariantCulture, kod) Then Continue For
            ' Pomijamy kody jednostek, elipsoid, datumów i parametrów (zakresy 6000-9999)
            If kod >= 6000 AndAlso kod <= 9999 Then Continue For
            ' W układzie odwzorowanym pomijamy EPSG zagnieżdżonego GEOGCS przed PROJECTION/CONVERSION
            If czyProjekcja AndAlso idxProj >= 0 AndAlso m.Index < idxProj Then Continue For
            Return kod
        Next

        If u.Contains("POLAND_CS92") OrElse u.Contains("PUWG_92") OrElse u.Contains("ETRF2000_PL_CS92") Then Return 2180
        If u.Contains("CS2000_ZONE_5") OrElse u.Contains("2000_STREF_5") OrElse u.Contains("POLAND_CS2000_ZONE_5") Then Return 2176
        If u.Contains("CS2000_ZONE_6") OrElse u.Contains("2000_STREF_6") OrElse u.Contains("POLAND_CS2000_ZONE_6") Then Return 2177
        If u.Contains("CS2000_ZONE_7") OrElse u.Contains("2000_STREF_7") OrElse u.Contains("POLAND_CS2000_ZONE_7") Then Return 2178
        If u.Contains("CS2000_ZONE_8") OrElse u.Contains("2000_STREF_8") OrElse u.Contains("POLAND_CS2000_ZONE_8") Then Return 2179
        If u.Contains("UTM_ZONE_33N") Then Return 32633
        If u.Contains("UTM_ZONE_34N") Then Return 32634
        If u.Contains("UTM_ZONE_35N") Then Return 32635
        If u.Contains("WEB_MERCATOR") OrElse u.Contains("PSEUDO_MERCATOR") Then Return 3857

        Dim mCm As Match = Regex.Match(wkt, "Central_Meridian""?\s*,\s*([0-9\.\-]+)", RegexOptions.IgnoreCase)
        Dim mFe As Match = Regex.Match(wkt, "False_Easting""?\s*,\s*([0-9\.\-]+)", RegexOptions.IgnoreCase)
        If mCm.Success AndAlso mFe.Success Then
            Dim cm As Double, fe As Double
            If Double.TryParse(mCm.Groups(1).Value, NumberStyles.Float, CultureInfo.InvariantCulture, cm) AndAlso
               Double.TryParse(mFe.Groups(1).Value, NumberStyles.Float, CultureInfo.InvariantCulture, fe) Then
                Dim mFn As Match = Regex.Match(wkt, "False_Northing""?\s*,\s*([0-9\.\-]+)", RegexOptions.IgnoreCase)
                Dim fn As Double = 0.0
                If mFn.Success Then Double.TryParse(mFn.Groups(1).Value, NumberStyles.Float, CultureInfo.InvariantCulture, fn)
                ' PL-1992 ma False_Northing = -5 300 000 - dawniej warunek fn = 0 wykluczał go, a układ z CM 19 i FN 0
                ' był błędnie uznawany za EPSG:2180 (MT-013)
                If Math.Abs(cm - 19.0) < 0.01 AndAlso Math.Abs(fe - 500000.0) < 1.0 AndAlso Math.Abs(fn + 5300000.0) < 1.0 Then Return 2180
                If Math.Abs(fn) < 1.0 Then
                    If Math.Abs(cm - 15.0) < 0.01 AndAlso Math.Abs(fe - 5500000.0) < 1.0 Then Return 2176
                    If Math.Abs(cm - 18.0) < 0.01 AndAlso Math.Abs(fe - 6500000.0) < 1.0 Then Return 2177
                    If Math.Abs(cm - 21.0) < 0.01 AndAlso Math.Abs(fe - 7500000.0) < 1.0 Then Return 2178
                    If Math.Abs(cm - 24.0) < 0.01 AndAlso Math.Abs(fe - 8500000.0) < 1.0 Then Return 2179
                    If Math.Abs(cm - 15.0) < 0.01 AndAlso Math.Abs(fe - 500000.0) < 1.0 Then Return 32633
                    If Math.Abs(cm - 21.0) < 0.01 AndAlso Math.Abs(fe - 500000.0) < 1.0 Then Return 32634
                    If Math.Abs(cm - 27.0) < 0.01 AndAlso Math.Abs(fe - 500000.0) < 1.0 Then Return 32635
                End If
            End If
        End If

        If u.StartsWith("GEOGCS") AndAlso (u.Contains("WGS_1984") OrElse u.Contains("WGS 84")) Then Return 4326
        Return Nothing
    End Function

    Private Shared Function PobierzIntTag(tiff As Tiff, tag As TiffTag, domyslna As Integer) As Integer
        Dim pole As FieldValue() = tiff.GetField(tag)
        If pole Is Nothing OrElse pole.Length = 0 Then Return domyslna
        Return pole(0).ToInt()
    End Function

    Private Shared Function PobierzDoubleArrayTag(tiff As Tiff, tag As TiffTag) As Double()
        Dim pole As FieldValue() = tiff.GetField(tag)
        If pole Is Nothing OrElse pole.Length < 2 Then Return Nothing
        Return pole(1).ToDoubleArray()
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If _disposed Then Return
        _disposed = True
        SyncLock _lockOdczyt
            _cacheSlownik.Clear()
            _cacheLru.Clear()
            If _tiff IsNot Nothing Then
                _tiff.Dispose()
                _tiff = Nothing
            End If
        End SyncLock
    End Sub
End Class
