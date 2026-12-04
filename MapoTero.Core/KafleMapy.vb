'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.IO.Compression
Imports System.Text

''' <summary>Prostokąt w WGS84 (stopnie).</summary>
Public Structure ProstokatGeo
    Public Polnoc As Double
    Public Poludnie As Double
    Public Wschod As Double
    Public Zachod As Double

    Public Sub New(polnoc As Double, poludnie As Double, wschod As Double, zachod As Double)
        Me.Polnoc = polnoc
        Me.Poludnie = poludnie
        Me.Wschod = wschod
        Me.Zachod = zachod
    End Sub

    Public ReadOnly Property Poprawny As Boolean
        Get
            Return Polnoc > Poludnie AndAlso Wschod > Zachod
        End Get
    End Property

    ''' <summary>Prostokąt opisany na zasięgu z innego układu (obejmuje cały obraz, z marginesami w narożnikach).</summary>
    Public Shared Function Opisany(uklad As UkladWspolrzednych, z As Zasieg) As ProstokatGeo
        Dim srodekX As Double = (z.XDol + z.XGora) / 2
        Dim srodekY As Double = (z.YLewy + z.YPrawy) / 2
        Dim n() As PunktGeo = {
            uklad.DoWgs84(z.LewyGorny), uklad.DoWgs84(z.PrawyGorny),
            uklad.DoWgs84(z.PrawyDolny), uklad.DoWgs84(z.LewyDolny),
            uklad.DoWgs84(New PunktXY(z.XGora, srodekY)), uklad.DoWgs84(New PunktXY(z.XDol, srodekY)),
            uklad.DoWgs84(New PunktXY(srodekX, z.YLewy)), uklad.DoWgs84(New PunktXY(srodekX, z.YPrawy))}
        Dim p As New ProstokatGeo(Double.MinValue, Double.MaxValue, Double.MinValue, Double.MaxValue)
        For Each g In n
            p.Polnoc = Math.Max(p.Polnoc, g.Szerokosc)
            p.Poludnie = Math.Min(p.Poludnie, g.Szerokosc)
            p.Wschod = Math.Max(p.Wschod, g.Dlugosc)
            p.Zachod = Math.Min(p.Zachod, g.Dlugosc)
        Next
        Return p
    End Function

    ''' <summary>
    ''' Prostokąt wpisany w obraz z innego układu (w całości pokryty obrazem). Obraz z układu kartograficznego jest
    ''' w WGS84 lekko obrócony - prostokąt wpisany pozwala uniknąć białych klinów na krawędziach map bez przezroczystości.
    ''' </summary>
    Public Shared Function Wpisany(uklad As UkladWspolrzednych, z As Zasieg) As ProstokatGeo
        Dim lg = uklad.DoWgs84(z.LewyGorny), pg = uklad.DoWgs84(z.PrawyGorny), pd = uklad.DoWgs84(z.PrawyDolny), ld = uklad.DoWgs84(z.LewyDolny)
        'boki obrazu nie są w WGS84 prostymi - sprawdzane są także środki boków
        Dim sg = uklad.DoWgs84(New PunktXY(z.XGora, (z.YLewy + z.YPrawy) / 2))
        Dim sd = uklad.DoWgs84(New PunktXY(z.XDol, (z.YLewy + z.YPrawy) / 2))
        Dim sl = uklad.DoWgs84(New PunktXY((z.XDol + z.XGora) / 2, z.YLewy))
        Dim sp = uklad.DoWgs84(New PunktXY((z.XDol + z.XGora) / 2, z.YPrawy))
        Return New ProstokatGeo(Math.Min(Math.Min(lg.Szerokosc, pg.Szerokosc), sg.Szerokosc),
                                Math.Max(Math.Max(ld.Szerokosc, pd.Szerokosc), sd.Szerokosc),
                                Math.Min(Math.Min(pg.Dlugosc, pd.Dlugosc), sp.Dlugosc),
                                Math.Max(Math.Max(lg.Dlugosc, ld.Dlugosc), sl.Dlugosc))
    End Function
End Structure

''' <summary>Kafel mapy w siatce Web Mercator (XYZ, jak OpenStreetMap).</summary>
Public Structure KafelXYZ
    Public X As Integer
    Public Y As Integer
    Public Z As Integer

    Public Sub New(x As Integer, y As Integer, z As Integer)
        Me.X = x
        Me.Y = y
        Me.Z = z
    End Sub

    ''' <summary>Numer wiersza w schemacie TMS (MBTiles): wiersze liczone od dołu.</summary>
    Public ReadOnly Property WierszTms As Integer
        Get
            Return (1 << Z) - 1 - Y
        End Get
    End Property
End Structure

''' <summary>Obliczenia siatki kafli Web Mercator (EPSG:3857) używanej przez mapy internetowe i MBTiles.</summary>
Public NotInheritable Class WebMercator

    Private Sub New()
    End Sub

    ''' <summary>Rozmiar kafla w pikselach.</summary>
    Public Const RozmiarKafla As Integer = 256
    ''' <summary>Graniczna szerokość geograficzna odwzorowania.</summary>
    Public Const MaksSzerokosc As Double = 85.0511287798066

    ''' <summary>Globalna współrzędna piksela X (0 .. 256*2^z) dla długości geograficznej.</summary>
    Public Shared Function PikselX(dlugosc As Double, z As Integer) As Double
        Return (dlugosc + 180) / 360 * RozmiarKafla * (1L << z)
    End Function

    ''' <summary>Globalna współrzędna piksela Y (od północy) dla szerokości geograficznej.</summary>
    Public Shared Function PikselY(szerokosc As Double, z As Integer) As Double
        Dim s As Double = Math.Max(-MaksSzerokosc, Math.Min(MaksSzerokosc, szerokosc)) * Math.PI / 180
        Return (1 - Math.Log(Math.Tan(s) + 1 / Math.Cos(s)) / Math.PI) / 2 * RozmiarKafla * (1L << z)
    End Function

    ''' <summary>Długość geograficzna dla globalnej współrzędnej piksela X.</summary>
    Public Shared Function Dlugosc(px As Double, z As Integer) As Double
        Return px / (RozmiarKafla * (1L << z)) * 360 - 180
    End Function

    ''' <summary>Szerokość geograficzna dla globalnej współrzędnej piksela Y.</summary>
    Public Shared Function Szerokosc(py As Double, z As Integer) As Double
        Dim n As Double = Math.PI * (1 - 2 * py / (RozmiarKafla * (1L << z)))
        Return Math.Atan(Math.Sinh(n)) * 180 / Math.PI
    End Function

    ''' <summary>Kafle pokrywające prostokąt na danym poziomie: (xMin, yMin, xMax, yMax).</summary>
    Public Shared Function ZakresKafli(p As ProstokatGeo, z As Integer) As Tuple(Of Integer, Integer, Integer, Integer)
        Dim maks As Integer = (1 << z) - 1
        Dim x0 As Integer = Math.Clamp(CInt(Math.Floor(PikselX(p.Zachod, z) / RozmiarKafla)), 0, maks)
        Dim x1 As Integer = Math.Clamp(CInt(Math.Floor((PikselX(p.Wschod, z) - 0.000001) / RozmiarKafla)), x0, maks)
        Dim y0 As Integer = Math.Clamp(CInt(Math.Floor(PikselY(p.Polnoc, z) / RozmiarKafla)), 0, maks)
        Dim y1 As Integer = Math.Clamp(CInt(Math.Floor((PikselY(p.Poludnie, z) - 0.000001) / RozmiarKafla)), y0, maks)
        Return Tuple.Create(x0, y0, x1, y1)
    End Function

    ''' <summary>Liczba kafli pokrywających prostokąt na danym poziomie.</summary>
    Public Shared Function LiczbaKafli(p As ProstokatGeo, z As Integer) As Long
        Dim r = ZakresKafli(p, z)
        Return CLng(r.Item3 - r.Item1 + 1) * (r.Item4 - r.Item2 + 1)
    End Function

    ''' <summary>Rozmiar piksela w metrach na danej szerokości i poziomie powiększenia.</summary>
    Public Shared Function RozmiarPiksela(szerokosc As Double, z As Integer) As Double
        Return 2 * Math.PI * 6378137.0 * Math.Cos(szerokosc * Math.PI / 180) / (RozmiarKafla * (1L << z))
    End Function

    ''' <summary>Najmniejszy poziom, na którym piksel kafla nie jest większy od piksela źródła (pełna szczegółowość).</summary>
    Public Shared Function PoziomDlaRozdzielczosci(pikselMetry As Double, szerokosc As Double) As Integer
        For z = 0 To 22
            If RozmiarPiksela(szerokosc, z) <= pikselMetry * 1.0001 Then Return z
        Next
        Return 22
    End Function

End Class

''' <summary>Zakres kafli jednego poziomu powiększenia (numery kafli XYZ, wiersze od północy).</summary>
Public Structure ZakresKafliPoziomu
    Public Z As Integer
    Public XMin As Integer
    Public YMin As Integer
    Public XMax As Integer
    Public YMax As Integer

    Public Sub New(z As Integer, xMin As Integer, yMin As Integer, xMax As Integer, yMax As Integer)
        Me.Z = z
        Me.XMin = xMin
        Me.YMin = yMin
        Me.XMax = xMax
        Me.YMax = yMax
    End Sub

    ''' <summary>Zakres kafli prostokąta na danym poziomie.</summary>
    Public Shared Function Dla(p As ProstokatGeo, z As Integer) As ZakresKafliPoziomu
        Dim r = WebMercator.ZakresKafli(p, z)
        Return New ZakresKafliPoziomu(z, r.Item1, r.Item2, r.Item3, r.Item4)
    End Function

    Public ReadOnly Property Kolumny As Integer
        Get
            Return XMax - XMin + 1
        End Get
    End Property

    Public ReadOnly Property Wiersze As Integer
        Get
            Return YMax - YMin + 1
        End Get
    End Property
End Structure

''' <summary>
''' Mapy offline programu OruxMaps: folder z bazą kafli OruxMapsImages.db i plikiem kalibracji &lt;nazwa&gt;.otrk2.xml.
''' Kafle każdego poziomu numerowane są od lewego górnego kafla poziomu (x, y od 0), a położenie poziomu opisuje kalibracja.
''' </summary>
Public NotInheritable Class MapaOruxMaps

    Private Sub New()
    End Sub

    ''' <summary>Nazwa bazy kafli wymagana przez OruxMaps.</summary>
    Public Const NazwaBazy As String = "OruxMapsImages.db"

    ''' <summary>Rozszerzenie pliku kalibracji.</summary>
    Public Const RozszerzenieKalibracji As String = ".otrk2.xml"

    ''' <summary>Plik kalibracji: mapa wielopoziomowa (poziomy w siatce Web Mercator, kafle 256 px).</summary>
    Public Shared Function Kalibracja(nazwa As String, poziomy As IEnumerable(Of ZakresKafliPoziomu)) As String
        Dim ci = CultureInfo.InvariantCulture
        Const f As String = "0.00000000"
        Dim nl As String = ChrW(10)
        Dim bok As Double = WebMercator.RozmiarKafla
        Dim sb As New StringBuilder()
        sb.Append("<?xml version=""1.0"" encoding=""UTF-8""?>").Append(nl)
        sb.Append("<OruxTracker xmlns=""http://oruxtracker.com/app/res/calibration"" versionCode=""3.0"">").Append(nl)
        sb.Append("<MapCalibration layers=""true"" layerLevel=""0"">").Append(nl)
        sb.Append("<MapName><![CDATA[").Append(Cdata(nazwa)).Append("]]></MapName>").Append(nl)
        For Each p In poziomy
            Dim polnoc As Double = WebMercator.Szerokosc(p.YMin * bok, p.Z)
            Dim poludnie As Double = WebMercator.Szerokosc((p.YMax + 1) * bok, p.Z)
            Dim zachod As Double = WebMercator.Dlugosc(p.XMin * bok, p.Z)
            Dim wschod As Double = WebMercator.Dlugosc((p.XMax + 1) * bok, p.Z)
            Dim nazwaPoziomu As String = nazwa & " " & p.Z.ToString(ci)
            sb.Append("<MapCalibration layers=""false"" layerLevel=""").Append(p.Z.ToString(ci)).Append(""">").Append(nl)
            sb.Append("<MapName><![CDATA[").Append(Cdata(nazwaPoziomu)).Append("]]></MapName>").Append(nl)
            sb.Append("<MapChunks xMax=""").Append(p.Kolumny.ToString(ci)).Append(""" yMax=""").Append(p.Wiersze.ToString(ci)).
               Append(""" datum=""WGS84"" projection=""Mercator"" img_height=""256"" img_width=""256"" file_name=""").
               Append(Security.SecurityElement.Escape(nazwaPoziomu)).Append(""" />").Append(nl)
            sb.Append("<MapDimensions height=""").Append((CLng(p.Wiersze) * WebMercator.RozmiarKafla).ToString(ci)).Append(""" width=""").
               Append((CLng(p.Kolumny) * WebMercator.RozmiarKafla).ToString(ci)).Append(""" />").Append(nl)
            sb.Append("<MapBounds minLat=""").Append(poludnie.ToString(f, ci)).Append(""" maxLat=""").Append(polnoc.ToString(f, ci)).
               Append(""" minLon=""").Append(zachod.ToString(f, ci)).Append(""" maxLon=""").Append(wschod.ToString(f, ci)).Append(""" />").Append(nl)
            sb.Append("<CalibrationPoints>").Append(nl)
            Punkt(sb, "TL", zachod, polnoc)
            Punkt(sb, "BR", wschod, poludnie)
            Punkt(sb, "TR", wschod, polnoc)
            Punkt(sb, "BL", zachod, poludnie)
            sb.Append("</CalibrationPoints>").Append(nl)
            sb.Append("</MapCalibration>").Append(nl)
        Next
        sb.Append("</MapCalibration>").Append(nl)
        sb.Append("</OruxTracker>").Append(nl)
        Return sb.ToString()
    End Function

    Private Shared Sub Punkt(sb As StringBuilder, naroznik As String, dlugosc As Double, szerokosc As Double)
        Dim ci = CultureInfo.InvariantCulture
        sb.Append("<CalibrationPoint corner=""").Append(naroznik).Append(""" lon=""").Append(dlugosc.ToString("0.00000000", ci)).
           Append(""" lat=""").Append(szerokosc.ToString("0.00000000", ci)).Append(""" />").Append(ChrW(10))
    End Sub

    ''' <summary>Tekst bezpieczny w sekcji CDATA.</summary>
    Private Shared Function Cdata(tekst As String) As String
        Return If(tekst, "").Replace("]]>", "]] >")
    End Function

    ''' <summary>Nazwa folderu i plików mapy bez znaków niedozwolonych w nazwach plików Windows i Androida.</summary>
    Public Shared Function NazwaPliku(tekst As String) As String
        Dim sb As New StringBuilder()
        For Each c In If(tekst, "")
            If "<>:""/\|?*".IndexOf(c) >= 0 OrElse Char.IsControl(c) Then
                sb.Append("_"c)
            Else
                sb.Append(c)
            End If
        Next
        Dim wynik As String = sb.ToString().Trim().TrimEnd("."c).Trim()
        Return If(wynik = "", "mapa", wynik)
    End Function

End Class

''' <summary>
''' Baza kafli SQLiteDB (format RMaps / BigPlanet) - mapy offline OsmAnd i Locus Map. Numer poziomu zapisywany jest
''' odwrotnie (z = 17 - poziom), tak jak w plikach tworzonych przez RMaps i MOBAC; OsmAnd rozpoznaje to po polu
''' tilenumbering = BigPlanet w tabeli info.
''' </summary>
Public NotInheritable Class MapaSQLiteDB

    Private Sub New()
    End Sub

    ''' <summary>Numer poziomu w kolumnie z bazy dla poziomu powiększenia (i odwrotnie - przeliczenie jest symetryczne).</summary>
    Public Shared Function ZapisanyPoziom(poziom As Integer) As Integer
        Return 17 - poziom
    End Function

End Class

''' <summary>Podział mapy na kafle KMZ w WGS84 (bez obrotu - wymagane przez odbiorniki Garmin).</summary>
Public Class PlanKmz

    ''' <summary>Obszar mapy.</summary>
    Public ReadOnly Property Obszar As ProstokatGeo
    ''' <summary>Rozmiar piksela w stopniach (szerokość, długość geograficzna).</summary>
    Public ReadOnly Property PikselSzerokosc As Double
    Public ReadOnly Property PikselDlugosc As Double
    ''' <summary>Rozmiar całego obrazu w pikselach.</summary>
    Public ReadOnly Property SzerokoscPx As Integer
    Public ReadOnly Property WysokoscPx As Integer
    ''' <summary>Liczba kolumn i wierszy kafli.</summary>
    Public ReadOnly Property Kolumny As Integer
    Public ReadOnly Property Wiersze As Integer
    ''' <summary>Maksymalny bok kafla w pikselach.</summary>
    Public ReadOnly Property BokKafla As Integer
    ''' <summary>Ile razy zmniejszono rozdzielczość, aby zmieścić się w limicie liczby kafli (1 - bez zmniejszenia).</summary>
    Public ReadOnly Property Pomniejszenie As Double
    Private ReadOnly _liczbaKafliAktywnych As Integer = -1

    ''' <param name="obszar">Obszar mapy w WGS84.</param>
    ''' <param name="pikselMetry">Rozmiar piksela źródła w metrach.</param>
    ''' <param name="bokKafla">Maksymalny bok kafla (Garmin: 1024).</param>
    ''' <param name="maksKafli">Maksymalna liczba kafli (Garmin: 100); 0 - bez limitu.</param>
    ''' <param name="filtrKafli">Opcjonalny filtr sprawdzający, czy kafel o podanym zasięgu zawiera dane (dla korytarza lub rzadkich segmentów).</param>
    Public Sub New(obszar As ProstokatGeo, pikselMetry As Double, bokKafla As Integer, maksKafli As Integer,
                   Optional filtrKafli As Func(Of ProstokatGeo, Boolean) = Nothing)
        If pikselMetry <= 0 OrElse bokKafla <= 0 Then
            Throw New ArgumentOutOfRangeException(If(pikselMetry <= 0, NameOf(pikselMetry), NameOf(bokKafla)), "Parametry planu KMZ muszą być dodatnie.")
        End If
        Me.Obszar = obszar
        Me.BokKafla = bokKafla
        Dim mSz As Double, mDl As Double
        Georeferencja.MetrowNaStopien((obszar.Polnoc + obszar.Poludnie) / 2, mSz, mDl)

        ' wymiary obrazu i siatki kafli przy danym pomniejszeniu; Nothing - liczby nie mieszczą się w Integer
        Dim wymiary = Function(s As Double) As (W As Integer, H As Integer, K As Integer, R As Integer)?
                          Dim pSz As Double = pikselMetry * s / mSz
                          Dim pDl As Double = pikselMetry * s / mDl
                          Dim wLong As Long = Math.Max(1L, CLng(Math.Min(Long.MaxValue / 4, Math.Ceiling((obszar.Wschod - obszar.Zachod) / pDl - 0.000001))))
                          Dim hLong As Long = Math.Max(1L, CLng(Math.Min(Long.MaxValue / 4, Math.Ceiling((obszar.Polnoc - obszar.Poludnie) / pSz - 0.000001))))
                          Dim kLong As Long = CLng(Math.Ceiling(wLong / CDbl(bokKafla)))
                          Dim rLong As Long = CLng(Math.Ceiling(hLong / CDbl(bokKafla)))
                          If wLong > Integer.MaxValue OrElse hLong > Integer.MaxValue OrElse kLong * rLong > Integer.MaxValue Then Return Nothing
                          Return (CInt(wLong), CInt(hLong), CInt(kLong), CInt(rLong))
                      End Function

        ' liczba kafli z danymi; liczenie przerywane po przekroczeniu limitu (dawniej zawsze cała siatka, MT-007)
        Dim aktywne = Function(d As (W As Integer, H As Integer, K As Integer, R As Integer), limit As Integer) As Integer
                          Dim liczba = 0
                          Dim pDlugosc = (obszar.Wschod - obszar.Zachod) / d.W
                          Dim pSzerokosc = (obszar.Polnoc - obszar.Poludnie) / d.H
                          For ir = 0 To d.R - 1
                              Dim y0 = CInt(CLng(d.H) * ir \ d.R)
                              Dim y1 = CInt(CLng(d.H) * (ir + 1) \ d.R)
                              For ik = 0 To d.K - 1
                                  Dim x0 = CInt(CLng(d.W) * ik \ d.K)
                                  Dim x1 = CInt(CLng(d.W) * (ik + 1) \ d.K)
                                  Dim zasieg = New ProstokatGeo(obszar.Polnoc - y0 * pSzerokosc, obszar.Polnoc - y1 * pSzerokosc,
                                                                obszar.Zachod + x1 * pDlugosc, obszar.Zachod + x0 * pDlugosc)
                                  If filtrKafli(zasieg) Then
                                      liczba += 1
                                      If limit > 0 AndAlso liczba > limit Then Return liczba
                                  End If
                              Next
                          Next
                          Return liczba
                      End Function

        ' najmniejsze pomniejszenie, przy którym cała siatka mieści się w limicie (bez filtra)
        Dim skala As Double = 1
        Dim wym = wymiary(skala)
        Do While Not wym.HasValue OrElse (maksKafli > 0 AndAlso wym.Value.K * wym.Value.R > maksKafli)
            If Not wym.HasValue AndAlso maksKafli <= 0 Then Throw New InvalidOperationException("Rozmiar planu KMZ przekracza dopuszczalną liczbę pikseli lub kafli.")
            skala *= If(wym.HasValue, 1.05, 1.25)
            wym = wymiary(skala)
        Loop

        Dim liczbaAktywnych As Integer = -1
        If filtrKafli IsNot Nothing Then
            If maksKafli > 0 AndAlso skala > 1 Then
                ' z filtrem kafli z danymi wystarcza mniejsze pomniejszenie: wyszukiwanie binarne między 1 a skalą
                ' całej siatki (dawniej kroki co 5% z liczeniem całej siatki w każdym kroku mogły zamrozić program)
                Dim dolna As Double = 1, gorna As Double = skala
                Dim wDolna = wymiary(dolna)
                If wDolna.HasValue AndAlso aktywne(wDolna.Value, maksKafli) <= maksKafli Then
                    gorna = dolna
                Else
                    For iteracja = 1 To 30
                        If gorna / dolna < 1.01 Then Exit For
                        Dim srodek = Math.Sqrt(dolna * gorna)
                        Dim wSrodek = wymiary(srodek)
                        If wSrodek.HasValue AndAlso aktywne(wSrodek.Value, maksKafli) <= maksKafli Then gorna = srodek Else dolna = srodek
                    Next
                End If
                skala = gorna
                wym = wymiary(skala)
            End If
            liczbaAktywnych = aktywne(wym.Value, 0)
        End If

        Dim d0 = wym.Value
        'piksel dopasowany tak, by obraz dokładnie wypełniał obszar
        _SzerokoscPx = d0.W : _WysokoscPx = d0.H : _Kolumny = d0.K : _Wiersze = d0.R
        _PikselDlugosc = (obszar.Wschod - obszar.Zachod) / d0.W
        _PikselSzerokosc = (obszar.Polnoc - obszar.Poludnie) / d0.H
        _Pomniejszenie = skala
        _liczbaKafliAktywnych = liczbaAktywnych
    End Sub

    ''' <summary>Liczba kafli (jeśli stosowano filtr kafli z danymi - liczba faktycznych kafli, inaczej Kolumny * Wiersze).</summary>
    Public ReadOnly Property LiczbaKafli As Integer
        Get
            If _liczbaKafliAktywnych >= 0 Then Return _liczbaKafliAktywnych
            Return Kolumny * Wiersze
        End Get
    End Property

    ''' <summary>Zakres pikseli kafla (wiersz i kolumna od 0): x0, y0, szerokość, wysokość.</summary>
    Public Function PikseleKafla(wiersz As Integer, kolumna As Integer) As Tuple(Of Integer, Integer, Integer, Integer)
        'kafle możliwie równej wielkości (ostatni nie jest wąskim paskiem)
        Dim x0 As Integer = CInt(CLng(SzerokoscPx) * kolumna \ Kolumny)
        Dim x1 As Integer = CInt(CLng(SzerokoscPx) * (kolumna + 1) \ Kolumny)
        Dim y0 As Integer = CInt(CLng(WysokoscPx) * wiersz \ Wiersze)
        Dim y1 As Integer = CInt(CLng(WysokoscPx) * (wiersz + 1) \ Wiersze)
        Return Tuple.Create(x0, y0, x1 - x0, y1 - y0)
    End Function

    ''' <summary>Zasięg kafla w WGS84.</summary>
    Public Function ZasiegKafla(wiersz As Integer, kolumna As Integer) As ProstokatGeo
        Dim p = PikseleKafla(wiersz, kolumna)
        Return New ProstokatGeo(Obszar.Polnoc - p.Item2 * PikselSzerokosc, Obszar.Polnoc - (p.Item2 + p.Item4) * PikselSzerokosc,
                                Obszar.Zachod + (p.Item1 + p.Item3) * PikselDlugosc, Obszar.Zachod + p.Item1 * PikselDlugosc)
    End Function

    ''' <summary>
    ''' Dzieli kafle mapy na tomy (spójne geograficznie bloki), z których żaden nie przekracza podanej liczby kafli (np. 100).
    ''' </summary>
    Public Function WyznaczTomy(maksKafliNaTom As Integer, Optional filtrKafli As Func(Of ProstokatGeo, Boolean) = Nothing) As IList(Of TomKmz)
        Dim aktywne As New List(Of Tuple(Of Integer, Integer))()
        For w = 0 To Wiersze - 1
            For k = 0 To Kolumny - 1
                If filtrKafli Is Nothing OrElse filtrKafli(ZasiegKafla(w, k)) Then
                    aktywne.Add(Tuple.Create(w, k))
                End If
            Next
        Next

        If maksKafliNaTom <= 0 OrElse aktywne.Count <= maksKafliNaTom Then
            Dim calyObszar = If(aktywne.Count > 0, ObszarKafli(aktywne), Obszar)
            Return New List(Of TomKmz) From {New TomKmz(1, 1, calyObszar, aktywne)}
        End If

        Dim minTomow As Integer = CInt(Math.Ceiling(aktywne.Count / CDbl(maksKafliNaTom)))
        Dim blokWiersze As Integer = 1
        Dim blokKolumny As Integer = 1

        While True
            Dim pasuje As Boolean = True
            Dim liczbaBlokow As Integer = blokWiersze * blokKolumny
            Dim liczniki(liczbaBlokow - 1) As Integer
            Dim bloki(liczbaBlokow - 1) As List(Of Tuple(Of Integer, Integer))
            For Each kfl In aktywne
                Dim bw As Integer = Math.Clamp(CInt(((CLng(kfl.Item1) + 1L) * blokWiersze - 1L) \ Wiersze), 0, blokWiersze - 1)
                Dim bk As Integer = Math.Clamp(CInt(((CLng(kfl.Item2) + 1L) * blokKolumny - 1L) \ Kolumny), 0, blokKolumny - 1)
                Dim idxBloku As Integer = bw * blokKolumny + bk
                liczniki(idxBloku) += 1
                If liczniki(idxBloku) > maksKafliNaTom Then
                    pasuje = False
                    Exit For
                End If
                If bloki(idxBloku) Is Nothing Then bloki(idxBloku) = New List(Of Tuple(Of Integer, Integer))()
                bloki(idxBloku).Add(kfl)
            Next

            If pasuje Then
                Dim niepuste As Integer = 0
                For Each b In bloki
                    If b IsNot Nothing Then niepuste += 1
                Next
                If niepuste >= minTomow Then
                    Dim wynik As New List(Of TomKmz)(niepuste)
                    Dim numerTomu As Integer = 0
                    For Each b In bloki
                        If b Is Nothing Then Continue For
                        numerTomu += 1
                        wynik.Add(New TomKmz(numerTomu, niepuste, ObszarKafli(b), b))
                    Next
                    Return wynik
                End If
            End If

            If (Wiersze / CDbl(blokWiersze)) >= (Kolumny / CDbl(blokKolumny)) Then
                blokWiersze += 1
            Else
                blokKolumny += 1
            End If
        End While
        Return New List(Of TomKmz)()
    End Function

    Private Function ObszarKafli(kafle As IList(Of Tuple(Of Integer, Integer))) As ProstokatGeo
        If kafle.Count = 0 Then Return Obszar
        Dim pMin = ZasiegKafla(kafle(0).Item1, kafle(0).Item2)
        Dim n = pMin.Polnoc, s = pMin.Poludnie, w = pMin.Zachod, e = pMin.Wschod
        For i = 1 To kafle.Count - 1
            Dim z = ZasiegKafla(kafle(i).Item1, kafle(i).Item2)
            n = Math.Max(n, z.Polnoc)
            s = Math.Min(s, z.Poludnie)
            w = Math.Min(w, z.Zachod)
            e = Math.Max(e, z.Wschod)
        Next
        Return New ProstokatGeo(n, s, e, w)
    End Function

End Class

''' <summary>Tom mapy KMZ (część całości mieszcząca się w zadanym limicie kafli, np. 100).</summary>
Public Class TomKmz
    Public ReadOnly Property Numer As Integer
    Public ReadOnly Property LiczbaTomow As Integer
    Public ReadOnly Property Obszar As ProstokatGeo
    Public ReadOnly Property Kafle As IReadOnlyList(Of Tuple(Of Integer, Integer))

    Public Sub New(numer As Integer, liczbaTomow As Integer, obszar As ProstokatGeo, kafle As IList(Of Tuple(Of Integer, Integer)))
        Me.Numer = numer
        Me.LiczbaTomow = liczbaTomow
        Me.Obszar = obszar
        Me.Kafle = New List(Of Tuple(Of Integer, Integer))(kafle).AsReadOnly()
    End Sub

    Public ReadOnly Property LiczbaKafli As Integer
        Get
            Return Kafle.Count
        End Get
    End Property
End Class

''' <summary>Zapis pliku KMZ: archiwum ZIP z dokumentem doc.kml i kaflami w folderze "files".</summary>
Public Class ZapisKmz
    Implements IDisposable

    Private ReadOnly _plik As FileStream
    Private ReadOnly _zip As ZipArchive
    Private ReadOnly _kml As New StringBuilder()
    Private ReadOnly _nazwa As String
    Private ReadOnly _kolejnosc As Integer
    Private _zakonczony As Boolean

    ''' <summary>Opis mapy w dokumencie KML (np. źródło danych i data pobrania); pusty - bez opisu.</summary>
    Public Property Opis As String = ""

    ''' <param name="kolejnoscRysowania">drawOrder nakładek (Garmin: mapy o wyższej wartości rysowane są na wierzchu).</param>
    Public Sub New(sciezka As String, nazwa As String, kolejnoscRysowania As Integer)
        _plik = New FileStream(sciezka, FileMode.Create, FileAccess.ReadWrite)
        _zip = New ZipArchive(_plik, ZipArchiveMode.Create, True)
        _nazwa = nazwa
        _kolejnosc = kolejnoscRysowania
    End Sub

    ''' <summary>Dodaje kafel (obraz JPEG) z jego zasięgiem.</summary>
    Public Sub DodajKafel(nazwaPliku As String, obraz() As Byte, zasieg As ProstokatGeo)
        Dim wpis = _zip.CreateEntry("files/" & nazwaPliku, CompressionLevel.NoCompression)
        Using s = wpis.Open()
            s.Write(obraz, 0, obraz.Length)
        End Using
        Dim ci = CultureInfo.InvariantCulture
        Const f As String = "0.0000000000"
        _kml.Append("<GroundOverlay>").Append(ChrW(10))
        _kml.Append("<name>").Append(Security.SecurityElement.Escape(Path.GetFileNameWithoutExtension(nazwaPliku))).Append("</name>").Append(ChrW(10))
        _kml.Append("<drawOrder>").Append(_kolejnosc.ToString(ci)).Append("</drawOrder>").Append(ChrW(10))
        _kml.Append("<Icon><href>files/").Append(Security.SecurityElement.Escape(nazwaPliku)).Append("</href></Icon>").Append(ChrW(10))
        _kml.Append("<LatLonBox><north>").Append(zasieg.Polnoc.ToString(f, ci)).Append("</north><south>").Append(zasieg.Poludnie.ToString(f, ci)).
             Append("</south><east>").Append(zasieg.Wschod.ToString(f, ci)).Append("</east><west>").Append(zasieg.Zachod.ToString(f, ci)).
             Append("</west></LatLonBox>").Append(ChrW(10))
        _kml.Append("</GroundOverlay>").Append(ChrW(10))
    End Sub

    ''' <summary>Zapisuje doc.kml i zamyka archiwum.</summary>
    Public Sub Zakoncz()
        Dim doc As New StringBuilder()
        doc.Append("<?xml version=""1.0"" encoding=""UTF-8""?>").Append(ChrW(10))
        doc.Append("<kml xmlns=""http://www.opengis.net/kml/2.2"">").Append(ChrW(10))
        doc.Append("<Folder>").Append(ChrW(10))
        doc.Append("<name>").Append(Security.SecurityElement.Escape(_nazwa)).Append("</name>").Append(ChrW(10))
        If Not String.IsNullOrEmpty(Opis) Then
            doc.Append("<description>").Append(Security.SecurityElement.Escape(Opis)).Append("</description>").Append(ChrW(10))
        End If
        doc.Append(_kml)
        doc.Append("</Folder>").Append(ChrW(10))
        doc.Append("</kml>").Append(ChrW(10))
        Dim wpis = _zip.CreateEntry("doc.kml", CompressionLevel.Optimal)
        Using s = wpis.Open()
            Dim b() As Byte = New UTF8Encoding(False).GetBytes(doc.ToString())
            s.Write(b, 0, b.Length)
        End Using
        Dispose()
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If Not _zakonczony Then
            _zakonczony = True
            Try
                _zip?.Dispose()
            Finally
                _plik?.Dispose()
            End Try
        End If
    End Sub

End Class

''' <summary>
''' Interpolacja przeliczeń współrzędnych w obrębie kafla: dokładne przeliczenie tylko w węzłach siatki
''' (np. co 16 pikseli), między nimi interpolacja dwuliniowa - błąd pomijalny, a obliczenia wielokrotnie szybsze.
''' </summary>
Public Class SiatkaPrzeliczen

    Private ReadOnly _x(,) As Double
    Private ReadOnly _y(,) As Double
    Private ReadOnly _krok As Integer
    Private ReadOnly _szer As Integer
    Private ReadOnly _wys As Integer

    ''' <param name="szerokosc">Szerokość obszaru w pikselach.</param>
    ''' <param name="wysokosc">Wysokość obszaru w pikselach.</param>
    ''' <param name="krok">Odstęp węzłów siatki w pikselach.</param>
    ''' <param name="przelicz">Przeliczenie dla środka piksela (px, py) - wynik w układzie źródła.</param>
    Public Sub New(szerokosc As Integer, wysokosc As Integer, krok As Integer, przelicz As Func(Of Double, Double, PunktXY))
        _krok = krok
        _szer = szerokosc
        _wys = wysokosc
        Dim nx As Integer = szerokosc \ krok + 2
        Dim ny As Integer = wysokosc \ krok + 2
        ReDim _x(nx - 1, ny - 1)
        ReDim _y(nx - 1, ny - 1)
        Dim xMin As Double = Double.MaxValue, xMax As Double = Double.MinValue, yMin As Double = Double.MaxValue, yMax As Double = Double.MinValue
        For j = 0 To ny - 1
            For i = 0 To nx - 1
                Dim p = przelicz(i * krok, j * krok)
                _x(i, j) = p.X
                _y(i, j) = p.Y
                xMin = Math.Min(xMin, p.X) : xMax = Math.Max(xMax, p.X)
                yMin = Math.Min(yMin, p.Y) : yMax = Math.Max(yMax, p.Y)
            Next
        Next
        _Obszar = New Zasieg(xMin, yMin, xMax, yMax)
    End Sub

    ''' <summary>Prostokąt w układzie źródła obejmujący wszystkie węzły siatki (zasięg obszaru po przeliczeniu).</summary>
    Public ReadOnly Property Obszar As Zasieg

    ''' <summary>Przeliczony punkt dla piksela (px, py).</summary>
    Public Function Punkt(px As Double, py As Double) As PunktXY
        Dim fx As Double = px / _krok, fy As Double = py / _krok
        Dim i As Integer = Math.Min(_x.GetLength(0) - 2, Math.Max(0, CInt(Math.Floor(fx))))
        Dim j As Integer = Math.Min(_x.GetLength(1) - 2, Math.Max(0, CInt(Math.Floor(fy))))
        Dim tx As Double = fx - i, ty As Double = fy - j
        Dim x As Double = (_x(i, j) * (1 - tx) + _x(i + 1, j) * tx) * (1 - ty) + (_x(i, j + 1) * (1 - tx) + _x(i + 1, j + 1) * tx) * ty
        Dim y As Double = (_y(i, j) * (1 - tx) + _y(i + 1, j) * tx) * (1 - ty) + (_y(i, j + 1) * (1 - tx) + _y(i + 1, j + 1) * tx) * ty
        Return New PunktXY(x, y)
    End Function

End Class

''' <summary>Tryb mieszania (blending mode) warstw rastrowych przy kompozycji kafelków.</summary>
Public Enum TrybMieszania
    ''' <summary>1 Zwykły - standardowe nakładanie z kryciem (Normal / Alpha Blending).</summary>
    Zwykly = 0
    ''' <summary>2 Mnożenie (Multiply) - jak w QGIS/Photoshopie; biel znika, ciemne linie zachowują maksymalny kontrast.</summary>
    Mnozenie = 1
    ''' <summary>3 Ciemniej (Darken) - wybiera ciemniejszy kolor z obu warstw.</summary>
    Ciemniej = 2
    ''' <summary>4 Jaśniej (Lighten) - wybiera jaśniejszy kolor z obu warstw (np. jasne szlaki/cieki wodne na ciemnym tle).</summary>
    Jasniej = 3
    ''' <summary>5 Ekran (Screen) - rozjaśnia tło, czerń staje się niewidoczna (odwrotność mnożenia).</summary>
    Ekran = 4
    ''' <summary>6 Nakładka (Overlay) - łączy mnożenie i ekran, podbijając kontrast (idealne dla cieniowania rzeźby terenu / hillshade).</summary>
    Nakladka = 5
    ''' <summary>
    ''' 7 Rzeźba terenu - dla cieniowania rzeźby (hillshade): jasność 180/255, którą cieniowanie ma na płaskim terenie
    ''' (słońce 45° nad horyzontem), jest neutralna - płaski teren zachowuje barwy mapy, stoki w cieniu ciemnieją,
    ''' a oświetlone lekko jaśnieją. Mnożenie kładło na całej mapie szarą zasłonę (płaski teren ma 180, nie 255),
    ''' a przy małym kryciu rzeźba była niewidoczna; nakładka rozjaśniała płaski teren i zmieniała barwy.
    ''' Starsze wersje programu czytają tę wartość jako tryb Zwykły.
    ''' </summary>
    RzezbaTerenu = 6
    ''' <summary>
    ''' 8 Tylko w lukach - warstwa uzupełniająca: wypełnia luki (przezroczyste miejsca, puste kafle) warstwy leżącej
    ''' bezpośrednio nad nią i jest pobierana tylko dla segmentów, w których ta warstwa ma luki. Nakładana jak tryb Zwykły.
    ''' Starsze wersje programu czytają tę wartość jako tryb Zwykły (pobierają wtedy całą warstwę).
    ''' </summary>
    UzupelnijLuki = 7
End Enum

Public Module TrybMieszaniaRozszerzenia
    Public Function NazwaWyswietlana(t As TrybMieszania) As String
        Select Case t
            Case TrybMieszania.Mnozenie : Return "2 Mnożenie"
            Case TrybMieszania.Ciemniej : Return "3 Ciemniej"
            Case TrybMieszania.Jasniej : Return "4 Jaśniej"
            Case TrybMieszania.Ekran : Return "5 Ekran"
            Case TrybMieszania.Nakladka : Return "6 Nakładka"
            Case TrybMieszania.RzezbaTerenu : Return "7 Rzeźba terenu"
            Case TrybMieszania.UzupelnijLuki : Return "8 Tylko w lukach"
            Case Else : Return "1 Zwykły"
        End Select
    End Function

    Public Function ZTekstu(tekst As String) As TrybMieszania
        If String.IsNullOrWhiteSpace(tekst) Then Return TrybMieszania.Zwykly
        Dim t = tekst.Trim().ToLowerInvariant()
        If t.StartsWith("2") OrElse t.Contains("mnoż") OrElse t.Contains("mnoz") OrElse t.Contains("mult") Then Return TrybMieszania.Mnozenie
        If t.StartsWith("3") OrElse t.Contains("ciemn") OrElse t.Contains("dark") Then Return TrybMieszania.Ciemniej
        If t.StartsWith("4") OrElse t.Contains("jaśn") OrElse t.Contains("jasn") OrElse t.Contains("light") Then Return TrybMieszania.Jasniej
        If t.StartsWith("5") OrElse t.Contains("ekran") OrElse t.Contains("screen") Then Return TrybMieszania.Ekran
        If t.StartsWith("6") OrElse t.Contains("nakład") OrElse t.Contains("naklad") OrElse t.Contains("overlay") Then Return TrybMieszania.Nakladka
        If t.StartsWith("7") OrElse t.Contains("rzeźb") OrElse t.Contains("rzezb") OrElse t.Contains("hillshade") Then Return TrybMieszania.RzezbaTerenu
        If t.StartsWith("8") OrElse t.Contains("luk") OrElse t.Contains("fallback") Then Return TrybMieszania.UzupelnijLuki
        Return TrybMieszania.Zwykly
    End Function

    Public ReadOnly WszystkieNazwy As String() = {
        "1 Zwykły",
        "2 Mnożenie",
        "3 Ciemniej",
        "4 Jaśniej",
        "5 Ekran",
        "6 Nakładka",
        "7 Rzeźba terenu",
        "8 Tylko w lukach"
    }

    ''' <summary>Jasność cieniowania rzeźby na płaskim terenie (255 · sin 45°) - neutralna w trybie Rzeźba terenu.</summary>
    Public Const JasnoscPlaskiegoTerenu As Double = 180.0 / 255.0

    ''' <summary>Najmocniejsze rozjaśnienie oświetlonych stoków w trybie Rzeźba terenu (mocniejsze przepalało barwy).</summary>
    Public Const MaksRozjasnienieRzezby As Double = 1.2

    ''' <summary>Współczynnik jasności piksela mapy dla cieniowania o jasności <paramref name="szarosc"/> (0-1) w trybie Rzeźba terenu.</summary>
    Public Function WspolczynnikRzezby(szarosc As Double) As Double
        Return Math.Max(0.0, Math.Min(MaksRozjasnienieRzezby, szarosc / JasnoscPlaskiegoTerenu))
    End Function
End Module
