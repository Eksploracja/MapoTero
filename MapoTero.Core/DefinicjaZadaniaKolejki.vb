'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO
Imports System.Text.Json
Imports System.Text.Json.Serialization

''' <summary>Rodzaj operacji wykonywanej przez pojedynczy wpis kolejki.</summary>
Public Enum RodzajOperacjiKolejki
    PobierzSegmenty = 0
    EksportujSesje = 1
    PobierzIEksportuj = 2
    EksportujCad = 3
    EksportujAtlasPdf = 4
End Enum

''' <summary>Ścieżka wykonania eksportu w Silniku (standardowa lub wieloskalowa).</summary>
Public Enum RodzajWykonaniaEksportu
    Standardowy = 0
    WieloskalowyZeZrodelPoziomow = 1
    KompilacjaMbtiles = 2
End Enum

''' <summary>Trwała definicja pojedynczej warstwy w zadaniu kolejki (niezależna od bieżącego drzewa warstw).</summary>
Public NotInheritable Class WarstwaZadaniaKolejki
    Public Property Zbior As String = ""
    Public Property Nazwa As String = ""
    Public Property Adres As String = ""
    Public Property Krycie As Integer = 100
    Public Property TrybMieszania As String = ""
    Public Property FormatObrazu As String = ""
    Public Property OdciskKonfiguracji As String = ""
    Public Property TypUslugi As TypUslugiMapowej = TypUslugiMapowej.Nieznana
    Public Property Subdomeny As String = ""
    Public Property ZMin As Integer = 0
    Public Property ZMax As Integer = 0
    Public Property RozmiarKafla As Integer = 0
    Public Property Nakladka As Boolean
    Public Property OdstepMs As Integer = 0
    Public Property MaksWatkow As Integer = 0
    Public Property Referer As String = ""
    Public Property Atrybucja As String = ""
    Public Property MaksRozmiarSegmentu As Integer = 0
    Public Property IgnorujSsl As Boolean

    ''' <summary>
    ''' Warstwa zadania z adresem i parametrami usługi ze zbioru map. Kolejka nie czyta zbiorów map, więc bez tych danych
    ''' nie ma skąd pobrać segmentów. Adres podany wprost ma pierwszeństwo przed adresem zbioru.
    ''' </summary>
    Public Shared Function ZeZrodla(zbior As String, nazwa As String, adres As String, krycie As Integer, tryb As TrybMieszania,
                                    zrodlo As PlikWarstw, Optional domyslnyFormat As String = "") As WarstwaZadaniaKolejki
        Dim w As New WarstwaZadaniaKolejki With {
            .Zbior = If(zbior, ""),
            .Nazwa = If(nazwa, ""),
            .Adres = If(adres, ""),
            .Krycie = krycie,
            .TrybMieszania = tryb.ToString(),
            .FormatObrazu = If(domyslnyFormat, "")
        }
        If zrodlo Is Nothing Then Return w
        If String.IsNullOrWhiteSpace(w.Adres) Then w.Adres = If(zrodlo.Adres, "")
        w.FormatObrazu = If(zrodlo.FormatObrazu, "")
        w.TypUslugi = zrodlo.Typ
        w.Subdomeny = String.Join(",", zrodlo.Subdomeny)
        w.ZMin = zrodlo.ZMin
        w.ZMax = zrodlo.ZMax
        w.RozmiarKafla = zrodlo.RozmiarKafla
        w.Nakladka = zrodlo.Nakladka
        w.OdstepMs = zrodlo.OdstepMs
        w.MaksWatkow = zrodlo.MaksWatkow
        w.Referer = If(zrodlo.Referer, "")
        w.Atrybucja = If(zrodlo.Atrybucja, "")
        w.MaksRozmiarSegmentu = zrodlo.MaksRozmiarSegmentu
        w.IgnorujSsl = zrodlo.IgnorujSsl
        Return w
    End Function

    Public Function Kopia() As WarstwaZadaniaKolejki
        Return New WarstwaZadaniaKolejki With {
            .Zbior = Zbior,
            .Nazwa = Nazwa,
            .Adres = Adres,
            .Krycie = Krycie,
            .TrybMieszania = TrybMieszania,
            .FormatObrazu = FormatObrazu,
            .OdciskKonfiguracji = OdciskKonfiguracji,
            .TypUslugi = TypUslugi,
            .Subdomeny = Subdomeny,
            .ZMin = ZMin,
            .ZMax = ZMax,
            .RozmiarKafla = RozmiarKafla,
            .Nakladka = Nakladka,
            .OdstepMs = OdstepMs,
            .MaksWatkow = MaksWatkow,
            .Referer = Referer,
            .Atrybucja = Atrybucja,
            .MaksRozmiarSegmentu = MaksRozmiarSegmentu,
            .IgnorujSsl = IgnorujSsl
        }
    End Function
End Class

''' <summary>Trwały opis obszaru i siatki segmentów zapisany w zadaniu kolejki.</summary>
Public NotInheritable Class ParametryObszaruKolejki
    Public Property KodEpsg As Integer = 2180
    Public Property XDol As Double
    Public Property XGora As Double
    Public Property YLewy As Double
    Public Property YPrawy As Double
    Public Property PikselMetry As Double = 0.5
    Public Property BokSegmentuPiksele As Integer = 2000
    Public Property NumeracjaTekst As String = "y_x"
    Public Property IdentyfikatorPlanu As String = ""
    Public Property GeometriaObszaru As String = ""

    Public Function Kopia() As ParametryObszaruKolejki
        Return New ParametryObszaruKolejki With {
            .KodEpsg = KodEpsg,
            .XDol = XDol,
            .XGora = XGora,
            .YLewy = YLewy,
            .YPrawy = YPrawy,
            .PikselMetry = PikselMetry,
            .BokSegmentuPiksele = BokSegmentuPiksele,
            .NumeracjaTekst = NumeracjaTekst,
            .IdentyfikatorPlanu = IdentyfikatorPlanu,
            .GeometriaObszaru = GeometriaObszaru
        }
    End Function
End Class

''' <summary>Trwała kopia parametrów pobierania segmentów w chwili dodania zadania do kolejki.</summary>
Public NotInheritable Class ParametryPobieraniaKolejki
    Public Property FormatObrazu As String = "jpeg"
    Public Property Prefiks As String = "_"
    Public Property LiczbaWatkow As Integer = 4
    Public Property LimitCzasuSekundy As Integer = 60
    Public Property IloscProb As Integer = 3
    Public Property PrzerwaSekundy As Integer = 5
    Public Property Przezroczystosc As Boolean
    Public Property PonawiajBialeSegmenty As Boolean = True
    Public Property ZachowajKafleWmts As Boolean
    Public Property JakoscJpegWmts As Integer = 90
    Public Property IgnorujSsl As Boolean
    Public Property Odswiez As Boolean

    Public Function Kopia() As ParametryPobieraniaKolejki
        Return New ParametryPobieraniaKolejki With {
            .FormatObrazu = FormatObrazu,
            .Prefiks = Prefiks,
            .LiczbaWatkow = LiczbaWatkow,
            .LimitCzasuSekundy = LimitCzasuSekundy,
            .IloscProb = IloscProb,
            .PrzerwaSekundy = PrzerwaSekundy,
            .Przezroczystosc = Przezroczystosc,
            .PonawiajBialeSegmenty = PonawiajBialeSegmenty,
            .ZachowajKafleWmts = ZachowajKafleWmts,
            .JakoscJpegWmts = JakoscJpegWmts,
            .IgnorujSsl = IgnorujSsl,
            .Odswiez = Odswiez
        }
    End Function
End Class

''' <summary>
''' Plik użytkownika, z którego korzysta zadanie (np. ślad na arkuszu). Rozmiar i data pozwalają rozpoznać, że plik zmieniono
''' po dodaniu zadania: kolejka nie używa wtedy nowej treści, tylko prosi o decyzję.
''' </summary>
Public NotInheritable Class OdwolanieDoPlikuKolejki
    Public Property Sciezka As String = ""
    Public Property Rozmiar As Long
    Public Property ZmienionoUtc As DateTime

    ''' <summary>Odwołanie do istniejącego pliku w jego obecnym stanie.</summary>
    Public Shared Function ZPliku(sciezka As String) As OdwolanieDoPlikuKolejki
        Dim info As New FileInfo(Path.GetFullPath(sciezka))
        If Not info.Exists Then Throw New FileNotFoundException($"Nie znaleziono pliku: {info.FullName}", info.FullName)
        Return New OdwolanieDoPlikuKolejki With {.Sciezka = info.FullName, .Rozmiar = info.Length, .ZmienionoUtc = info.LastWriteTimeUtc}
    End Function

    ''' <summary>Opis różnicy względem chwili dodania zadania; pusty tekst - plik się nie zmienił.</summary>
    ''' <param name="nazwaPliku">Czym jest plik, np. „Plik śladu”.</param>
    Public Function OpisZmiany(nazwaPliku As String) As String
        Dim info As New FileInfo(Sciezka)
        If Not info.Exists Then Return $"{nazwaPliku} nie istnieje: {Sciezka}. Przywróć plik albo dodaj eksport ponownie."
        If info.Length <> Rozmiar OrElse info.LastWriteTimeUtc <> ZmienionoUtc Then
            Return $"{nazwaPliku} zmienił się po dodaniu zadania: {Sciezka}. Dodaj eksport ponownie, żeby użyć nowej treści."
        End If
        Return ""
    End Function

    Public Function Kopia() As OdwolanieDoPlikuKolejki
        Return New OdwolanieDoPlikuKolejki With {.Sciezka = Sciezka, .Rozmiar = Rozmiar, .ZmienionoUtc = ZmienionoUtc}
    End Function
End Class

''' <summary>Pliki georeferencji zapisywane obok arkusza (odpowiednik OpcjeGeoreferencji z Silnika).</summary>
Public NotInheritable Class GeoreferencjaKolejki
    Public Property WorldFile As Boolean = True
    Public Property Map As Boolean
    Public Property Tab As Boolean
    Public Property Kml As Boolean
    Public Property Gmi As Boolean
    Public Property WldPoints As Boolean

    Public Function Kopia() As GeoreferencjaKolejki
        Return New GeoreferencjaKolejki With {
            .WorldFile = WorldFile,
            .Map = Map,
            .Tab = Tab,
            .Kml = Kml,
            .Gmi = Gmi,
            .WldPoints = WldPoints
        }
    End Function
End Class

''' <summary>
''' Siatka kilometrowa w zadaniu (odpowiednik ParametrySiatkiKilometrowej z Silnika). Kolor jest liczbą ARGB, bo System.Drawing.Color
''' nie zapisuje się poprawnie do JSON.
''' </summary>
Public NotInheritable Class SiatkaKilometrowaKolejki
    Public Property UkladSiatki As UkladSiatkiWydruku = UkladSiatkiWydruku.Puwg1992
    Public Property KrokMetry As Integer = 1000
    Public Property KrokSekundy As Integer
    Public Property TylkoRamka As Boolean
    Public Property BialyMarginesMm As Double
    Public Property StylRamki As StylRamkiSiatki = StylRamkiSiatki.CienkaLinia
    Public Property StopkaRedakcyjna As Boolean
    Public Property TytulStopki As String = ""
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly
    Public Property KolorArgb As Integer = &HA5194182
    Public Property GruboscLiniiPx As Single = 1.5F
    Public Property RozmiarCzcionkiPt As Single = 9.0F
    Public Property Opisy As OpisySiatkiArkusza = OpisySiatkiArkusza.GoraILewa
    Public Property OpisujPelneMetry As Boolean
    Public Property MarginesEtykietPx As Integer = 10

    Public Function Kopia() As SiatkaKilometrowaKolejki
        Return New SiatkaKilometrowaKolejki With {
            .UkladSiatki = UkladSiatki,
            .KrokMetry = KrokMetry,
            .KrokSekundy = KrokSekundy,
            .TylkoRamka = TylkoRamka,
            .BialyMarginesMm = BialyMarginesMm,
            .StylRamki = StylRamki,
            .StopkaRedakcyjna = StopkaRedakcyjna,
            .TytulStopki = TytulStopki,
            .TrybMieszania = TrybMieszania,
            .KolorArgb = KolorArgb,
            .GruboscLiniiPx = GruboscLiniiPx,
            .RozmiarCzcionkiPt = RozmiarCzcionkiPt,
            .Opisy = Opisy,
            .OpisujPelneMetry = OpisujPelneMetry,
            .MarginesEtykietPx = MarginesEtykietPx
        }
    End Function
End Class

''' <summary>Siatka heksagonalna w zadaniu (odpowiednik NakladkaHeksagonalna z Silnika). X - północ, Y - wschód.</summary>
Public NotInheritable Class SiatkaHeksagonalnaKolejki
    Public Property KodEpsg As Integer = 2180
    ''' <summary>Siatka przechodzi na układ mapy, gdy mapa ma inny układ niż siatka.</summary>
    Public Property UkladZgodnyZMapa As Boolean
    Public Property PoczatekX As Double
    Public Property PoczatekY As Double
    Public Property Rozstaw As Double = 1000
    Public Property WierzcholekUGory As Boolean
    Public Property Numeracja As Boolean
    Public Property KolorArgb As Integer = &HFF000000
    Public Property Grubosc As Single = 1.0F
    Public Property Krycie As Integer = 60
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly

    Public Function Kopia() As SiatkaHeksagonalnaKolejki
        Return New SiatkaHeksagonalnaKolejki With {
            .KodEpsg = KodEpsg,
            .UkladZgodnyZMapa = UkladZgodnyZMapa,
            .PoczatekX = PoczatekX,
            .PoczatekY = PoczatekY,
            .Rozstaw = Rozstaw,
            .WierzcholekUGory = WierzcholekUGory,
            .Numeracja = Numeracja,
            .KolorArgb = KolorArgb,
            .Grubosc = Grubosc,
            .Krycie = Krycie,
            .TrybMieszania = TrybMieszania
        }
    End Function
End Class

''' <summary>Dane do opisu mapy znane w chwili dodania zadania (odpowiednik <see cref="MetadaneMapy"/>).</summary>
Public NotInheritable Class MetadaneKolejki
    Public Property Tytul As String = ""
    ''' <summary>Data pobrania sesji; Nothing - nieznana.</summary>
    Public Property DataPobrania As Date?
    Public Property Zrodla As New List(Of String)
    Public Property Warstwy As New List(Of String)

    Public Shared Function ZMetadanych(m As MetadaneMapy) As MetadaneKolejki
        If m Is Nothing Then Return Nothing
        Return New MetadaneKolejki With {
            .Tytul = m.Tytul, .DataPobrania = m.DataPobrania,
            .Zrodla = New List(Of String)(m.Zrodla), .Warstwy = New List(Of String)(m.Warstwy)}
    End Function

    Public Function DoMetadanych() As MetadaneMapy
        Dim m As New MetadaneMapy With {.Tytul = If(Tytul, ""), .DataPobrania = DataPobrania}
        If Zrodla IsNot Nothing Then m.Zrodla.AddRange(Zrodla)
        If Warstwy IsNot Nothing Then m.Warstwy.AddRange(Warstwy)
        Return m
    End Function

    Public Function Kopia() As MetadaneKolejki
        Return New MetadaneKolejki With {
            .Tytul = Tytul,
            .DataPobrania = DataPobrania,
            .Zrodla = If(Zrodla IsNot Nothing, New List(Of String)(Zrodla), New List(Of String)),
            .Warstwy = If(Warstwy IsNot Nothing, New List(Of String)(Warstwy), New List(Of String))
        }
    End Function
End Class

''' <summary>Punkt notatki zapisany w zadaniu (odpowiednik <see cref="PunktWektorowy"/>). Pozycja w WGS84.</summary>
Public NotInheritable Class PunktNakladkiKolejki
    Public Property Szerokosc As Double
    Public Property Dlugosc As Double
    Public Property Etykieta As String = ""
    Public Property Opis As String = ""
    Public Property Ikona As IkonaPoi?
    ''' <summary>Kolor ARGB punktu; Nothing - kolor ze stylu warstwy.</summary>
    Public Property KolorArgb As Integer?

    Public Function Kopia() As PunktNakladkiKolejki
        Return New PunktNakladkiKolejki With {
            .Szerokosc = Szerokosc,
            .Dlugosc = Dlugosc,
            .Etykieta = Etykieta,
            .Opis = Opis,
            .Ikona = Ikona,
            .KolorArgb = KolorArgb
        }
    End Function
End Class

''' <summary>
''' Warstwa nakładki wektorowej w zadaniu (odpowiednik <see cref="WarstwaWektorowa"/>). Obiekty z pliku kolejka wczytuje
''' ponownie przed eksportem; notatki nie mają pliku, więc zadanie przechowuje ich punkty.
''' </summary>
Public NotInheritable Class NakladkaWektorowaKolejki
    Public Property Nazwa As String = ""
    ''' <summary>Plik nakładki; Nothing - notatki z listy <see cref="Punkty"/>.</summary>
    Public Property Plik As OdwolanieDoPlikuKolejki
    ''' <summary>Tabela w pliku GeoPackage; pusta dla pozostałych formatów.</summary>
    Public Property NazwaWarstwyGpkg As String = ""
    Public Property Widoczna As Boolean = True
    Public Property JestNotatkami As Boolean
    Public Property Styl As New StylWarstwyWektorowej()
    Public Property Punkty As New List(Of PunktNakladkiKolejki)

    Public Function Kopia() As NakladkaWektorowaKolejki
        Dim k As New NakladkaWektorowaKolejki With {
            .Nazwa = Nazwa,
            .Plik = Plik?.Kopia(),
            .NazwaWarstwyGpkg = NazwaWarstwyGpkg,
            .Widoczna = Widoczna,
            .JestNotatkami = JestNotatkami,
            .Styl = If(Styl IsNot Nothing, Styl.Kopia(), New StylWarstwyWektorowej())
        }
        If Punkty IsNot Nothing Then
            For Each p In Punkty
                If p IsNot Nothing Then k.Punkty.Add(p.Kopia())
            Next
        End If
        Return k
    End Function
End Class

''' <summary>
''' Mapa z innego folderu sesji nakładana na mapę zadania (odpowiednik WarstwaEksportu z Silnika). Kolejka czyta segmenty
''' z folderu ponownie, więc zadanie zapisuje ich siatkę i nazewnictwo. X - północ, Y - wschód.
''' </summary>
Public NotInheritable Class NakladkaSesjiKolejki
    Public Property Folder As String = ""
    Public Property KodEpsg As Integer = 2180
    Public Property XDol As Double
    Public Property YLewy As Double
    Public Property XGora As Double
    Public Property YPrawy As Double
    Public Property PikselMetry As Double = 1.0
    Public Property BokSegmentuPiksele As Integer
    Public Property NumeracjaTekst As String = "y_x"
    Public Property Prefiks As String = "_"
    ''' <summary>Rozszerzenie plików segmentów bez kropki.</summary>
    Public Property Rozszerzenie As String = "jpg"
    ''' <summary>Liczba segmentów w chwili dodania zadania. Gdy zostało ich mniej, mapa miałaby dziury w nakładce.</summary>
    Public Property LiczbaSegmentow As Integer
    ''' <summary>Krycie od 0 do 1; nakładki z kryciem 0 nie widać na mapie.</summary>
    Public Property Krycie As Double = 1.0
    Public Property TrybMieszania As TrybMieszania = TrybMieszania.Zwykly
    Public Property BialePrzezroczyste As Boolean
    ''' <summary>Korekta obrazu samej nakładki; Nothing - brak.</summary>
    Public Property Korekta As OpcjeKorekcjiMip
    Public Property Opis As String = ""
    Public Property AdresSerwera As String = ""

    Public Function Kopia() As NakladkaSesjiKolejki
        Return New NakladkaSesjiKolejki With {
            .Folder = Folder,
            .KodEpsg = KodEpsg,
            .XDol = XDol,
            .YLewy = YLewy,
            .XGora = XGora,
            .YPrawy = YPrawy,
            .PikselMetry = PikselMetry,
            .BokSegmentuPiksele = BokSegmentuPiksele,
            .NumeracjaTekst = NumeracjaTekst,
            .Prefiks = Prefiks,
            .Rozszerzenie = Rozszerzenie,
            .LiczbaSegmentow = LiczbaSegmentow,
            .Krycie = Krycie,
            .TrybMieszania = TrybMieszania,
            .BialePrzezroczyste = BialePrzezroczyste,
            .Korekta = Korekta?.Kopia(),
            .Opis = Opis,
            .AdresSerwera = AdresSerwera
        }
    End Function
End Class

''' <summary>
''' Trwała kopia parametrów eksportu mapy w chwili dodania zadania do kolejki. Wartości domyślne muszą dawać wynik sprzed
''' dodania pola, bo dostają je zadania zapisane starszą wersją, serie map i kreator. Nowe pole dopisz też w Kopia().
''' </summary>
Public NotInheritable Class ParametryEksportuKolejki
    Public Property Rodzaj As RodzajEksportu = RodzajEksportu.MBTiles
    Public Property TrybWykonania As RodzajWykonaniaEksportu = RodzajWykonaniaEksportu.Standardowy
    Public Property NazwaMapy As String = ""
    Public Property PlikDocelowy As String = ""
    Public Property PoziomMin As Integer = 10
    Public Property PoziomMax As Integer = 16
    Public Property KaflePng As Boolean
    Public Property Nakladka As Boolean
    Public Property JakoscJpeg As Integer = 85
    Public Property PolitykaZapisu As PolitykaZapisuWyniku = PolitykaZapisuWyniku.TylkoNowePliki
    Public Property Korekcja As New OpcjeKorekcjiMip()
    ''' <summary>KMZ Garmin: limit kafli, podział na tomy; KMZ Garmin i JNX: kolejność rysowania w odbiorniku.</summary>
    Public Property MaksKafli As Integer = 100
    Public Property PodzialNaTomy As Boolean
    Public Property KolejnoscRysowania As Integer = 50
    ''' <summary>Arkusz (RodzajEksportu.GeoTiff): format pliku, piramidy i pliki georeferencji.</summary>
    Public Property FormatArkusza As FormatArkusza = FormatArkusza.GeoTiffJpeg
    Public Property PiramidyGeoTiff As Boolean = True
    Public Property Georeferencja As New GeoreferencjaKolejki()
    ''' <summary>Białe piksele mapy podstawowej stają się przezroczyste.</summary>
    Public Property BialePrzezroczyste As Boolean
    ''' <summary>Plik GPX/KML ze śladem rysowanym na arkuszu; Nothing - brak.</summary>
    Public Property SladArkusza As OdwolanieDoPlikuKolejki
    ''' <summary>Siatki rysowane na mapie; Nothing - brak.</summary>
    Public Property SiatkaKilometrowa As SiatkaKilometrowaKolejki
    Public Property SiatkaHeksagonalna As SiatkaHeksagonalnaKolejki
    ''' <summary>Dane do opisu mapy; Nothing - opis powstaje z nazwy mapy, warstw i daty dodania zadania (serie map, kreator).</summary>
    Public Property Metadane As MetadaneKolejki
    ''' <summary>Własne nakładki wektorowe i notatki w kolejności rysowania; pusta lista - brak.</summary>
    Public Property NakladkiWektorowe As New List(Of NakladkaWektorowaKolejki)
    ''' <summary>Mapy z innych folderów sesji nakładane na mapę podstawową (od dołu do góry); pusta lista - brak.</summary>
    Public Property NakladkiSesji As New List(Of NakladkaSesjiKolejki)

    Public Function Kopia() As ParametryEksportuKolejki
        Dim k As New ParametryEksportuKolejki With {
            .Rodzaj = Rodzaj,
            .TrybWykonania = TrybWykonania,
            .NazwaMapy = NazwaMapy,
            .PlikDocelowy = PlikDocelowy,
            .PoziomMin = PoziomMin,
            .PoziomMax = PoziomMax,
            .KaflePng = KaflePng,
            .Nakladka = Nakladka,
            .JakoscJpeg = JakoscJpeg,
            .PolitykaZapisu = PolitykaZapisu,
            .Korekcja = If(Korekcja IsNot Nothing, Korekcja.Kopia(), New OpcjeKorekcjiMip()),
            .MaksKafli = MaksKafli,
            .PodzialNaTomy = PodzialNaTomy,
            .KolejnoscRysowania = KolejnoscRysowania,
            .FormatArkusza = FormatArkusza,
            .PiramidyGeoTiff = PiramidyGeoTiff,
            .Georeferencja = If(Georeferencja IsNot Nothing, Georeferencja.Kopia(), New GeoreferencjaKolejki()),
            .BialePrzezroczyste = BialePrzezroczyste,
            .SladArkusza = SladArkusza?.Kopia(),
            .SiatkaKilometrowa = SiatkaKilometrowa?.Kopia(),
            .SiatkaHeksagonalna = SiatkaHeksagonalna?.Kopia(),
            .Metadane = Metadane?.Kopia()
        }
        If NakladkiWektorowe IsNot Nothing Then
            For Each n In NakladkiWektorowe
                If n IsNot Nothing Then k.NakladkiWektorowe.Add(n.Kopia())
            Next
        End If
        If NakladkiSesji IsNot Nothing Then
            For Each n In NakladkiSesji
                If n IsNot Nothing Then k.NakladkiSesji.Add(n.Kopia())
            Next
        End If
        Return k
    End Function
End Class

''' <summary>Pojedynczy stopień skali w wieloskalowym zadaniu kolejki (4E.1).</summary>
Public NotInheritable Class StopienSkaliKolejki
    Public Property NazwaStopnia As String = ""
    Public Property FolderSesji As String = ""
    Public Property PikselMetry As Double = 1.0
    Public Property PoziomMin As Integer = 10
    Public Property PoziomMax As Integer = 14
    Public Property Warstwy As New List(Of WarstwaZadaniaKolejki)

    Public Function Kopia() As StopienSkaliKolejki
        Dim k As New StopienSkaliKolejki With {
            .NazwaStopnia = NazwaStopnia,
            .FolderSesji = FolderSesji,
            .PikselMetry = PikselMetry,
            .PoziomMin = PoziomMin,
            .PoziomMax = PoziomMax
        }
        If Warstwy IsNot Nothing Then
            For Each w In Warstwy
                If w IsNot Nothing Then k.Warstwy.Add(w.Kopia())
            Next
        End If
        Return k
    End Function
End Class

''' <summary>
''' Niezależny, wersjonowany model zadania kolejki (bez odwołań do kontrolek UI, delegatów ani klientów HTTP).
''' </summary>
Public NotInheritable Class DefinicjaZadaniaKolejki

    ''' <summary>2 - opcje KMZ, arkusza, georeferencji, białego tła, śladu, siatek, opisu mapy, nakładek wektorowych i nakładek z innych sesji w parametrach eksportu.</summary>
    Public Const AktualnaWersjaSchematu As Integer = 2

    Public Property WersjaSchematu As Integer = AktualnaWersjaSchematu
    Public Property Id As String = Guid.NewGuid().ToString("N")
    Public Property Nazwa As String = ""
    Public Property Kolejnosc As Integer
    Public Property UtworzonoUtc As DateTime = DateTime.UtcNow
    Public Property RodzajOperacji As RodzajOperacjiKolejki = RodzajOperacjiKolejki.PobierzIEksportuj
    Public Property FolderSesji As String = ""
    Public Property IdWoluminuSesji As String = ""
    Public Property IdWoluminuWyniku As String = ""
    Public Property Stan As StanZadaniaKolejki = StanZadaniaKolejki.Oczekuje
    Public Property KomunikatStanu As String = ""
    Public Property IdZadaniaNadrzednego As String = ""

    Public Property Obszar As New ParametryObszaruKolejki()
    Public Property Warstwy As New List(Of WarstwaZadaniaKolejki)
    Public Property Pobieranie As New ParametryPobieraniaKolejki()
    Public Property Eksport As New ParametryEksportuKolejki()
    Public Property StopnieSkali As New List(Of StopienSkaliKolejki)

    Private Shared ReadOnly _opcjeJson As New JsonSerializerOptions With {
        .WriteIndented = True,
        .PropertyNameCaseInsensitive = True
    }

    Shared Sub New()
        _opcjeJson.Converters.Add(New JsonStringEnumConverter())
    End Sub

    ''' <summary>Tworzy głęboką kopię definicji zadania, izolowaną od dalszych zmian w formularzu lub innych zadaniach.</summary>
    Public Function Kopia() As DefinicjaZadaniaKolejki
        Dim wynik As New DefinicjaZadaniaKolejki With {
            .WersjaSchematu = WersjaSchematu,
            .Id = Id,
            .Nazwa = Nazwa,
            .Kolejnosc = Kolejnosc,
            .UtworzonoUtc = UtworzonoUtc,
            .RodzajOperacji = RodzajOperacji,
            .FolderSesji = FolderSesji,
            .IdWoluminuSesji = IdWoluminuSesji,
            .IdWoluminuWyniku = IdWoluminuWyniku,
            .Stan = Stan,
            .KomunikatStanu = KomunikatStanu,
            .IdZadaniaNadrzednego = IdZadaniaNadrzednego,
            .Obszar = If(Obszar IsNot Nothing, Obszar.Kopia(), New ParametryObszaruKolejki()),
            .Pobieranie = If(Pobieranie IsNot Nothing, Pobieranie.Kopia(), New ParametryPobieraniaKolejki()),
            .Eksport = If(Eksport IsNot Nothing, Eksport.Kopia(), New ParametryEksportuKolejki())
        }
        If Warstwy IsNot Nothing Then
            For Each w In Warstwy
                If w IsNot Nothing Then wynik.Warstwy.Add(w.Kopia())
            Next
        End If
        If StopnieSkali IsNot Nothing Then
            For Each s In StopnieSkali
                If s IsNot Nothing Then wynik.StopnieSkali.Add(s.Kopia())
            Next
        End If
        Return wynik
    End Function

    Public Function DoJson() As String
        Return JsonSerializer.Serialize(Me, _opcjeJson)
    End Function

    Public Shared Function ZJson(json As String) As DefinicjaZadaniaKolejki
        If String.IsNullOrWhiteSpace(json) Then
            Throw New ArgumentException("Pusty zapis definicji zadania kolejki.", NameOf(json))
        End If
        Dim odczyt = JsonSerializer.Deserialize(Of DefinicjaZadaniaKolejki)(json, _opcjeJson)
        If odczyt Is Nothing Then
            Throw New InvalidOperationException("Nie udało się odczytać definicji zadania kolejki.")
        End If
        'nieznane pola zostałyby pominięte bez śladu i mapa powstałaby bez części ustawień
        If odczyt.WersjaSchematu > AktualnaWersjaSchematu Then
            Throw New InvalidOperationException($"Zadanie zapisano w nowszej wersji programu (wersja zapisu {odczyt.WersjaSchematu}).")
        End If
        'brakujące pola mają już wartości domyślne, a następny zapis zawiera wszystkie pola bieżącej wersji
        odczyt.WersjaSchematu = AktualnaWersjaSchematu
        If odczyt.Obszar Is Nothing Then odczyt.Obszar = New ParametryObszaruKolejki()
        If odczyt.Warstwy Is Nothing Then odczyt.Warstwy = New List(Of WarstwaZadaniaKolejki)
        If odczyt.Pobieranie Is Nothing Then odczyt.Pobieranie = New ParametryPobieraniaKolejki()
        If odczyt.Eksport Is Nothing Then odczyt.Eksport = New ParametryEksportuKolejki()
        If odczyt.Eksport.Korekcja Is Nothing Then odczyt.Eksport.Korekcja = New OpcjeKorekcjiMip()
        If odczyt.Eksport.Georeferencja Is Nothing Then odczyt.Eksport.Georeferencja = New GeoreferencjaKolejki()
        If odczyt.Eksport.NakladkiWektorowe Is Nothing Then odczyt.Eksport.NakladkiWektorowe = New List(Of NakladkaWektorowaKolejki)
        If odczyt.Eksport.NakladkiSesji Is Nothing Then odczyt.Eksport.NakladkiSesji = New List(Of NakladkaSesjiKolejki)
        If odczyt.StopnieSkali Is Nothing Then odczyt.StopnieSkali = New List(Of StopienSkaliKolejki)
        Return odczyt
    End Function

End Class
