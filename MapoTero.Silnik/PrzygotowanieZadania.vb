'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports MapoTero.Core

''' <summary>
''' Buduje obiekty wykonawcze Silnika (<see cref="ZadaniePobierania"/>, <see cref="ZadanieEksportu"/>)
''' wyłącznie z trwałej definicji zadania kolejki, bez odczytywania bieżących ustawień formularza ani globalnej numeracji domyślnej.
''' </summary>
Public NotInheritable Class PrzygotowanieZadania

    Private Sub New()
    End Sub

    Public Shared Function UtworzSiatke(obszar As ParametryObszaruKolejki) As Siatka
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        Dim zasieg As New Zasieg(obszar.XDol, obszar.YLewy, obszar.XGora, obszar.YPrawy)
        Return New Siatka(zasieg, obszar.PikselMetry, obszar.BokSegmentuPiksele)
    End Function

    Public Shared Function UtworzZadaniePobierania(zadanie As DefinicjaZadaniaKolejki) As ZadaniePobierania
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Pobieranie Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów pobierania.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)

        Dim folderSesji = Path.GetFullPath(zadanie.FolderSesji)
        If Not folderSesji.EndsWith(Path.DirectorySeparatorChar) Then
            folderSesji &= Path.DirectorySeparatorChar
        End If

        Dim warstwy As New List(Of String)
        Dim krycia As New List(Of Integer)
        Dim adresy As New List(Of String)
        Dim zbiory As New List(Of String)
        Dim trybyMieszania As New List(Of String)
        Dim zrodlaMap As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)

        If zadanie.Warstwy IsNot Nothing Then
            For i = 0 To zadanie.Warstwy.Count - 1
                Dim w = zadanie.Warstwy(i)
                If w Is Nothing Then Continue For
                Dim nazwaZbioru = If(String.IsNullOrWhiteSpace(w.Zbior), $"zbior_{i + 1}", w.Zbior)
                warstwy.Add(If(w.Nazwa, ""))
                krycia.Add(w.Krycie)
                adresy.Add(If(w.Adres, ""))
                zbiory.Add(nazwaZbioru)
                trybyMieszania.Add(If(w.TrybMieszania, ""))

                If Not zrodlaMap.ContainsKey(nazwaZbioru) Then
                    Dim pw As New PlikWarstw With {
                        .Adres = If(w.Adres, ""),
                        .FormatObrazu = If(String.IsNullOrWhiteSpace(w.FormatObrazu), zadanie.Pobieranie.FormatObrazu, w.FormatObrazu),
                        .IgnorujSsl = zadanie.Pobieranie.IgnorujSsl OrElse w.IgnorujSsl,
                        .Typ = w.TypUslugi,
                        .ZMin = w.ZMin,
                        .ZMax = w.ZMax,
                        .RozmiarKafla = w.RozmiarKafla,
                        .Nakladka = w.Nakladka,
                        .OdstepMs = w.OdstepMs,
                        .MaksWatkow = w.MaksWatkow,
                        .Referer = If(w.Referer, ""),
                        .Atrybucja = If(w.Atrybucja, ""),
                        .MaksRozmiarSegmentu = w.MaksRozmiarSegmentu
                    }
                    If Not String.IsNullOrWhiteSpace(w.Subdomeny) Then
                        For Each sd In w.Subdomeny.Split({","c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                            Dim t = sd.Trim()
                            If t <> "" Then pw.Subdomeny.Add(t)
                        Next
                    End If
                    pw.Warstwy.Add(New WarstwaMapy With {.Nazwa = If(w.Nazwa, "")})
                    zrodlaMap(nazwaZbioru) = pw
                Else
                    zrodlaMap(nazwaZbioru).Warstwy.Add(New WarstwaMapy With {.Nazwa = If(w.Nazwa, "")})
                End If
            Next
        End If

        Dim trybyTekst = If(trybyMieszania.Any(Function(t) Not String.IsNullOrWhiteSpace(t)),
                            String.Join(";", trybyMieszania), "")

        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        Dim wynik As New ZadaniePobierania With {
            .Folder = folderSesji,
            .Uklad = uklad,
            .Siatka = siatka,
            .Warstwy = warstwy,
            .Krycia = krycia,
            .Adresy = adresy,
            .Zbiory = zbiory,
            .TrybyMieszania = trybyTekst,
            .ZrodlaMap = zrodlaMap,
            .AdresSerwera = If(adresy.Count > 0, adresy(0), ""),
            .Format = If(String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu), "jpeg", zadanie.Pobieranie.FormatObrazu),
            .Prefiks = If(zadanie.Pobieranie.Prefiks, "_"),
            .Numeracja = styl,
            .LiczbaWatkow = Math.Max(1, zadanie.Pobieranie.LiczbaWatkow),
            .LimitCzasuSekundy = Math.Max(5, zadanie.Pobieranie.LimitCzasuSekundy),
            .IloscProb = Math.Max(1, zadanie.Pobieranie.IloscProb),
            .PrzerwaSekundy = Math.Max(0, zadanie.Pobieranie.PrzerwaSekundy),
            .Przezroczystosc = zadanie.Pobieranie.Przezroczystosc,
            .PonawiajBialeSegmenty = zadanie.Pobieranie.PonawiajBialeSegmenty,
            .ZachowajKafleWmts = zadanie.Pobieranie.ZachowajKafleWmts,
            .JakoscJpegWmts = zadanie.Pobieranie.JakoscJpegWmts,
            .IgnorujSsl = zadanie.Pobieranie.IgnorujSsl,
            .Odswiez = zadanie.Pobieranie.Odswiez,
            .ZapisujStanSegmentow = True,
            .PlanObszaru = planObszaru
        }
        If planObszaru IsNot Nothing AndAlso planObszaru.Obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat Then
            wynik.PominSegment = planObszaru.FiltrPominieciaSegmentow()
        End If
        Return wynik
    End Function

    Public Shared Function UtworzPlanObszaru(obszar As ParametryObszaruKolejki, siatka As Siatka, uklad As UkladWspolrzednych) As PlanSegmentowObszaru
        If obszar Is Nothing OrElse String.IsNullOrWhiteSpace(obszar.GeometriaObszaru) Then Return Nothing
        'nieczytelny obrys kończy zadanie błędem - dawniej był pomijany i kolejka bez komunikatu pobierała cały prostokąt
        Dim geom = GeometriaSesji.ZJson(obszar.GeometriaObszaru)
        If geom.Rodzaj = RodzajObszaruPobierania.Prostokat Then Return Nothing
        If Not geom.Poprawny Then Throw New InvalidDataException("Obrys obszaru zapisany w zadaniu jest nieprawidłowy.")
        Dim plan = PlanSegmentowObszaru.Utworz(geom, siatka, uklad)
        If plan.CzyPusty Then Throw New InvalidDataException("Obrys obszaru zapisany w zadaniu nie obejmuje żadnego segmentu mapy.")
        Return plan
    End Function

    ''' <summary>
    ''' Pobrania potrzebne zadaniu: jedno albo - w mapie wieloskalowej - osobne dla każdego stopnia (własny folder, piksel i warstwy).
    ''' </summary>
    Public Shared Function UtworzListePobran(zadanie As DefinicjaZadaniaKolejki) As List(Of DefinicjaZadaniaKolejki)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim wynik As New List(Of DefinicjaZadaniaKolejki)
        If zadanie.Eksport IsNot Nothing AndAlso zadanie.Eksport.TrybWykonania <> RodzajWykonaniaEksportu.Standardowy AndAlso
           zadanie.StopnieSkali IsNot Nothing Then
            For Each st In zadanie.StopnieSkali
                If st Is Nothing OrElse String.IsNullOrWhiteSpace(st.FolderSesji) Then Continue For
                Dim z = zadanie.Kopia()
                z.FolderSesji = st.FolderSesji
                z.Obszar.PikselMetry = st.PikselMetry
                z.Obszar.IdentyfikatorPlanu = ""
                If st.Warstwy IsNot Nothing AndAlso st.Warstwy.Count > 0 Then
                    z.Warstwy.Clear()
                    For Each w In st.Warstwy
                        If w IsNot Nothing Then z.Warstwy.Add(w.Kopia())
                    Next
                End If
                wynik.Add(z)
            Next
        End If
        If wynik.Count = 0 Then wynik.Add(zadanie)
        Return wynik
    End Function

    ''' <summary>Parametry sesji zapisywane przez kolejkę w conf.txt (te same pola, które zapisuje okno główne) i jej obszar.</summary>
    Friend Shared Function UtworzKonfiguracjeSesji(zadanie As DefinicjaZadaniaKolejki) As (Konfiguracja As KonfiguracjaSesji, Obszar As ObszarPobierania)
        Dim pobieranie = UtworzZadaniePobierania(zadanie)
        Dim kultura = CultureInfo.InvariantCulture
        Dim z = pobieranie.Siatka.Obszar
        Dim conf As New KonfiguracjaSesji With {
            .Folder = pobieranie.Folder,
            .RodzajMapy = If(pobieranie.Zbiory.Count > 0, pobieranie.Zbiory(0), ""),
            .AdresSerwera = pobieranie.AdresSerwera,
            .XDol = z.XDol.ToString(kultura), .YLewy = z.YLewy.ToString(kultura),
            .XGora = z.XGora.ToString(kultura), .YPrawy = z.YPrawy.ToString(kultura),
            .RozmiarPiksela = pobieranie.Siatka.RozmiarPiksela.ToString(kultura),
            .BokSegmentuPx = pobieranie.Siatka.BokSegmentuPx.ToString(kultura),
            .UkladEpsg = pobieranie.Uklad.Epsg,
            .KrycieWarstw = If(pobieranie.Krycia.Any(Function(k) k < ZestawWarstw.PelneKrycie),
                               String.Join(";", pobieranie.Krycia.Select(Function(k) k.ToString(kultura))), ""),
            .AdresyWarstw = ZestawWarstw.Polacz(pobieranie.Adresy),
            .ZbioryWarstw = ZestawWarstw.Polacz(pobieranie.Zbiory),
            .Prefiks = pobieranie.Prefiks,
            .Format = pobieranie.Format,
            .Numeracja = Siatka.TekstStylu(pobieranie.Numeracja),
            .Przezroczystosc = pobieranie.Przezroczystosc,
            .DataPobrania = DateTime.Today.ToString("yyyy-MM-dd", kultura)
        }
        'conf.txt przechowuje numery trybów mieszania, a definicja zadania - ich nazwy
        Dim tryby = ZestawWarstw.TrybyMieszaniaZTekstu(pobieranie.TrybyMieszania, pobieranie.Warstwy.Count)
        If tryby.Any(Function(t) t <> TrybMieszania.Zwykly) Then
            conf.TrybyMieszaniaWarstw = String.Join(";", tryby.Select(Function(t) CInt(t).ToString(kultura)))
        End If
        If pobieranie.Warstwy.Count > conf.Warstwy.Length Then
            Throw New InvalidOperationException($"Sesja może mieć najwyżej {conf.Warstwy.Length} warstw.")
        End If
        conf.LiczbaWarstw = pobieranie.Warstwy.Count
        For i = 0 To pobieranie.Warstwy.Count - 1
            conf.Warstwy(i) = pobieranie.Warstwy(i)
        Next

        Dim plan = If(pobieranie.PlanObszaru,
                      PlanSegmentowObszaru.Utworz(ObszarPobierania.ZProstokata(z, pobieranie.Uklad), pobieranie.Siatka, pobieranie.Uklad))
        conf.IdentyfikatorPlanu = plan.IdentyfikatorPlanu
        If plan.Obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat AndAlso plan.Obszar.Rodzaj <> RodzajObszaruPobierania.Korytarz Then
            conf.WymaganaGeometria = GeometriaSesji.NazwaPlikuObszaru
        End If
        Return (conf, plan.Obszar)
    End Function

    ''' <summary>
    ''' Przed pobieraniem: sprawdza, czy folder jest pusty albo zawiera tę samą sesję, i zapisuje w nim conf.txt z geometrią obszaru.
    ''' Zwraca opis konfliktu, gdy folder należy do innej mapy (nic wtedy nie zapisuje) - segmenty o tych samych nazwach
    ''' zostałyby uznane za pobrane i w mapie znalazłby się fragment innej mapy. Pusty tekst - można pobierać.
    ''' </summary>
    Public Shared Function PrzygotujFolderSesji(zadanie As DefinicjaZadaniaKolejki) As String
        Dim dane = UtworzKonfiguracjeSesji(zadanie)
        Dim folder = dane.Konfiguracja.Folder
        Dim plikConf = Path.Combine(folder, "conf.txt")
        If File.Exists(plikConf) Then
            Dim zapisana As KonfiguracjaSesji
            Try
                zapisana = KonfiguracjaSesji.Wczytaj(plikConf, NarzedziaTekstu.KodowanieSystemowe())
            Catch
                Return $"Nie można odczytać pliku conf.txt w folderze sesji {folder}. Dodaj zadanie ponownie z nowym folderem sesji."
            End Try
            If dane.Konfiguracja.TaSamaSiatka(zapisana) Then Return ""
            Return $"Folder sesji {folder} należy do innej mapy (inny obszar, skala lub warstwy). Dodaj zadanie ponownie z nowym folderem sesji."
        End If
        If dane.Konfiguracja.LiczbaPlikowSegmentow(folder) > 0 Then
            Return $"Folder {folder} zawiera segmenty bez pliku conf.txt, więc nie wiadomo, z jakiej mapy pochodzą. Dodaj zadanie ponownie z nowym folderem sesji."
        End If

        GeometriaSesji.ZapiszPareSesjiAtomowo(folder, dane.Konfiguracja, NarzedziaTekstu.KodowanieSystemowe(), dane.Obszar)
        Dim plikKorytarza = Path.Combine(folder, Korytarz.NazwaPliku)
        If dane.Obszar.Rodzaj = RodzajObszaruPobierania.Korytarz Then
            dane.Obszar.Korytarz.Zapisz(plikKorytarza)
        ElseIf File.Exists(plikKorytarza) Then
            File.Delete(plikKorytarza)
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Przed samym eksportem: sprawdza, czy foldery sesji nadal zawierają mapę o siatce i układzie z zadania. Po dodaniu zadania
    ''' użytkownik mógł pobrać do folderu inną mapę, a pliki segmentów mają te same nazwy, więc eksport umieściłby ją w złym
    ''' miejscu. Folder bez conf.txt nie jest sprawdzany. Pusty tekst - można eksportować.
    ''' </summary>
    Public Shared Function KonfliktSiatkiSesji(zadanie As DefinicjaZadaniaKolejki) As String
        For Each sesja In UtworzListePobran(zadanie)
            If Not File.Exists(Path.Combine(sesja.FolderSesji, "conf.txt")) Then Continue For
            Dim konflikt = InnaMapaWFolderze(sesja.FolderSesji, "sesji", UtworzSiatke(sesja.Obszar), sesja.Obszar.KodEpsg)
            If konflikt <> "" Then Return konflikt
        Next
        Return ""
    End Function

    ''' <summary>Porównuje siatkę i układ z zadania z plikiem conf.txt w folderze; pusty tekst - ta sama mapa.</summary>
    ''' <param name="czego">Czym jest folder, np. „sesji”.</param>
    Private Shared Function InnaMapaWFolderze(folder As String, czego As String, a As Siatka, kodEpsg As Integer) As String
        Dim conf As KonfiguracjaSesji
        Try
            conf = KonfiguracjaSesji.Wczytaj(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
        Catch ex As Exception
            Return $"Nie można odczytać pliku conf.txt w folderze {czego} {folder}: {OpisBledu.Z(ex)}"
        End Try
        'zadania CAD i atlasu mogą nie mieć własnego obszaru - biorą siatkę wprost z conf.txt
        If Not a.Poprawna Then Return ""
        Dim b = conf.SiatkaSesji()
        Dim tolerancja = a.RozmiarPiksela * 0.01
        If conf.UkladEpsg <> kodEpsg OrElse a.BokSegmentuPx <> b.BokSegmentuPx OrElse
           a.LiczbaKolumn <> b.LiczbaKolumn OrElse a.LiczbaWierszy <> b.LiczbaWierszy OrElse
           Math.Abs(a.RozmiarPiksela - b.RozmiarPiksela) > a.RozmiarPiksela * 0.000001 OrElse
           Math.Abs(a.Obszar.XDol - b.Obszar.XDol) > tolerancja OrElse Math.Abs(a.Obszar.YLewy - b.Obszar.YLewy) > tolerancja Then
            Return $"Folder {czego} {folder} zawiera teraz inną mapę niż w chwili dodania zadania (inny obszar, skala lub układ). Dodaj eksport ponownie."
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Foldery nakładek z innych sesji, które widać na mapie. Nakładka z zerowym kryciem nie wpływa na mapę, więc jej folder
    ''' nie jest sprawdzany ani blokowany.
    ''' </summary>
    Public Shared Function FolderyNakladekSesji(zadanie As DefinicjaZadaniaKolejki) As List(Of String)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Return WidoczneNakladkiSesji(zadanie).Select(Function(n) Path.GetFullPath(n.Folder)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    Private Shared Function WidoczneNakladkiSesji(zadanie As DefinicjaZadaniaKolejki) As IEnumerable(Of NakladkaSesjiKolejki)
        Return If(zadanie.Eksport?.NakladkiSesji, New List(Of NakladkaSesjiKolejki)).Where(Function(n) n IsNot Nothing AndAlso n.Krycie > 0)
    End Function

    ''' <summary>
    ''' Opis zmiany w folderze widocznej nakładki z innej sesji; pusty tekst - można eksportować. Okno przyjmuje tylko folder
    ''' z conf.txt, więc - inaczej niż w <see cref="KonfliktSiatkiSesji"/> - brak tego pliku też zatrzymuje zadanie.
    ''' </summary>
    Private Shared Function ZmienionaNakladkaSesji(zadanie As DefinicjaZadaniaKolejki) As String
        For Each n In WidoczneNakladkiSesji(zadanie)
            If Not Directory.Exists(n.Folder) Then
                Return $"Folder nakładki „{n.Opis}”” nie istnieje: {n.Folder}. Przywróć folder albo dodaj eksport ponownie."
            End If
            If Not File.Exists(Path.Combine(n.Folder, "conf.txt")) Then
                Return $"W folderze nakładki „{n.Opis}”” nie ma pliku conf.txt: {n.Folder}. Przywróć plik albo dodaj eksport ponownie."
            End If
            Dim siatka = SiatkaNakladki(n)
            Dim konflikt = InnaMapaWFolderze(n.Folder, $"nakładki „{n.Opis}””", siatka, n.KodEpsg)
            If konflikt <> "" Then Return konflikt
            Dim obecne = ZrodloNakladki(n, siatka).LiczbaSegmentow
            If obecne < n.LiczbaSegmentow Then
                Return $"W folderze nakładki „{n.Opis}”” ubyło segmentów (jest {obecne}, było {n.LiczbaSegmentow}): {n.Folder}. " &
                       "Pobierz je ponownie albo dodaj eksport od nowa."
            End If
        Next
        Return ""
    End Function

    Private Shared Function SiatkaNakladki(n As NakladkaSesjiKolejki) As Siatka
        Return New Siatka(New Zasieg(n.XDol, n.YLewy, n.XGora, n.YPrawy), n.PikselMetry, n.BokSegmentuPiksele)
    End Function

    Private Shared Function ZrodloNakladki(n As NakladkaSesjiKolejki, siatka As Siatka) As ZrodloSegmentow
        Return New ZrodloSegmentow(n.Folder, If(n.Prefiks, "_"), Siatka.StylZTekstu(n.NumeracjaTekst), n.Rozszerzenie, siatka) With {
            .BialePrzezroczyste = n.BialePrzezroczyste}
    End Function

    Private Shared Function ZapiszNakladkiSesji(nakladki As IEnumerable(Of WarstwaEksportu)) As List(Of NakladkaSesjiKolejki)
        Dim wynik As New List(Of NakladkaSesjiKolejki)
        For Each w In nakladki
            'warstwy bez źródła eksport też pomija (WarstwyRenderowania)
            If w?.Zrodlo Is Nothing Then Continue For
            Dim s = w.Zrodlo.Siatka
            wynik.Add(New NakladkaSesjiKolejki With {
                .Folder = Path.GetFullPath(w.Zrodlo.Folder), .KodEpsg = w.Uklad.Epsg,
                .XDol = s.Obszar.XDol, .YLewy = s.Obszar.YLewy, .XGora = s.Obszar.XGora, .YPrawy = s.Obszar.YPrawy,
                .PikselMetry = s.RozmiarPiksela, .BokSegmentuPiksele = s.BokSegmentuPx,
                .NumeracjaTekst = Siatka.TekstStylu(w.Zrodlo.Styl), .Prefiks = w.Zrodlo.Prefiks, .Rozszerzenie = w.Zrodlo.Rozszerzenie,
                .LiczbaSegmentow = w.Zrodlo.LiczbaSegmentow, .Krycie = w.Krycie, .TrybMieszania = w.TrybMieszania,
                .BialePrzezroczyste = w.Zrodlo.BialePrzezroczyste, .Korekta = w.Korekta?.Kopia(),
                .Opis = w.Opis, .AdresSerwera = w.AdresSerwera})
        Next
        Return wynik
    End Function

    Private Shared Function OdtworzNakladkeSesji(n As NakladkaSesjiKolejki) As WarstwaEksportu
        Dim uklad = UkladWspolrzednych.SprobujZKodu(n.KodEpsg)
        'ZKodu podstawiłby PL-1992 i nakładka trafiłaby w inne miejsce
        If uklad Is Nothing Then Throw New InvalidOperationException($"Nieobsługiwany układ nakładki „{n.Opis}””: EPSG:{n.KodEpsg}.")
        Return New WarstwaEksportu With {
            .Zrodlo = ZrodloNakladki(n, SiatkaNakladki(n)), .Uklad = uklad, .Krycie = n.Krycie, .TrybMieszania = n.TrybMieszania,
            .Korekta = n.Korekta?.Kopia(), .Opis = If(n.Opis, ""), .AdresSerwera = If(n.AdresSerwera, "")}
    End Function

    Public Shared Function SprawdzKompletnosc(zadanie As DefinicjaZadaniaKolejki) As RaportKompletnosciSesji
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)
        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        Return KontrolaKompletnosciSesji.Sprawdz(zadanie.FolderSesji, siatka, uklad, rozszerzenie, prefiks, styl, False, planObszaru)
    End Function

    ''' <summary>
    ''' Parametry eksportu do zapisania w zadaniu kolejki. Odwrotność <see cref="UtworzZadanieEksportu"/>: opcję dodaną tutaj
    ''' trzeba tam odtworzyć.
    ''' </summary>
    Public Shared Function UtworzParametryEksportu(z As ZadanieEksportu) As ParametryEksportuKolejki
        If z Is Nothing Then Throw New ArgumentNullException(NameOf(z))
        Dim g = If(z.Georeferencja, New OpcjeGeoreferencji())
        Return New ParametryEksportuKolejki With {
            .Rodzaj = z.Rodzaj,
            .PlikDocelowy = z.Plik,
            .NazwaMapy = z.Nazwa,
            .PoziomMin = z.PoziomMin,
            .PoziomMax = z.PoziomMax,
            .KaflePng = z.KaflePng,
            .Nakladka = z.Nakladka,
            .JakoscJpeg = z.JakoscJpeg,
            .Korekcja = If(z.KorekcjaMip IsNot Nothing, z.KorekcjaMip.Kopia(), New OpcjeKorekcjiMip()),
            .MaksKafli = z.MaksKafli,
            .PodzialNaTomy = z.PodzialNaTomy,
            .KolejnoscRysowania = z.KolejnoscRysowania,
            .FormatArkusza = z.FormatArkusza,
            .PiramidyGeoTiff = z.PiramidyGeoTiff,
            .Georeferencja = New GeoreferencjaKolejki With {
                .WorldFile = g.WorldFile, .Map = g.Map, .Tab = g.Tab, .Kml = g.Kml, .Gmi = g.Gmi, .WldPoints = g.WldPoints},
            .BialePrzezroczyste = z.Zrodlo IsNot Nothing AndAlso z.Zrodlo.BialePrzezroczyste,
            .SladArkusza = If(String.IsNullOrEmpty(z.PlikSladuWydruku), Nothing, OdwolanieDoPlikuKolejki.ZPliku(z.PlikSladuWydruku)),
            .SiatkaKilometrowa = ZapiszSiatkeKilometrowa(z.SiatkaKilometrowa),
            .SiatkaHeksagonalna = ZapiszSiatkeHeksagonalna(z.SiatkaHeksagonalna),
            .Metadane = MetadaneKolejki.ZMetadanych(z.Metadane),
            .NakladkiWektorowe = ZapiszNakladki(z.NakladkiWektorowe),
            .NakladkiSesji = ZapiszNakladkiSesji(z.Nakladki),
            .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
        }
    End Function

    Private Shared Function ZapiszSiatkeKilometrowa(s As ParametrySiatkiKilometrowej) As SiatkaKilometrowaKolejki
        If s Is Nothing Then Return Nothing
        Return New SiatkaKilometrowaKolejki With {
            .UkladSiatki = s.UkladSiatki, .KrokMetry = s.KrokMetry, .KrokSekundy = s.KrokSekundy, .TylkoRamka = s.TylkoRamka,
            .BialyMarginesMm = s.BialyMarginesMm, .StylRamki = s.StylRamki, .StopkaRedakcyjna = s.StopkaRedakcyjna,
            .TytulStopki = s.TytulStopki, .TrybMieszania = s.TrybMieszania, .KolorArgb = s.KolorLinii.ToArgb(),
            .GruboscLiniiPx = s.GruboscLiniiPx, .RozmiarCzcionkiPt = s.RozmiarCzcionkiPt, .Opisy = s.Opisy,
            .OpisujPelneMetry = s.OpisujPelneMetry, .MarginesEtykietPx = s.MarginesEtykietPx}
    End Function

    Private Shared Function OdtworzSiatkeKilometrowa(s As SiatkaKilometrowaKolejki) As ParametrySiatkiKilometrowej
        If s Is Nothing Then Return Nothing
        Return New ParametrySiatkiKilometrowej With {
            .UkladSiatki = s.UkladSiatki, .KrokMetry = s.KrokMetry, .KrokSekundy = s.KrokSekundy, .TylkoRamka = s.TylkoRamka,
            .BialyMarginesMm = s.BialyMarginesMm, .StylRamki = s.StylRamki, .StopkaRedakcyjna = s.StopkaRedakcyjna,
            .TytulStopki = If(s.TytulStopki, ""), .TrybMieszania = s.TrybMieszania, .KolorLinii = Color.FromArgb(s.KolorArgb),
            .GruboscLiniiPx = s.GruboscLiniiPx, .RozmiarCzcionkiPt = s.RozmiarCzcionkiPt, .Opisy = s.Opisy,
            .OpisujPelneMetry = s.OpisujPelneMetry, .MarginesEtykietPx = s.MarginesEtykietPx}
    End Function

    Private Shared Function ZapiszSiatkeHeksagonalna(h As NakladkaHeksagonalna) As SiatkaHeksagonalnaKolejki
        If h Is Nothing Then Return Nothing
        Return New SiatkaHeksagonalnaKolejki With {
            .KodEpsg = h.Uklad.Epsg, .UkladZgodnyZMapa = h.UkladZgodnyZMapa,
            .PoczatekX = h.Siatka.Poczatkowy.X, .PoczatekY = h.Siatka.Poczatkowy.Y, .Rozstaw = h.Siatka.Rozstaw,
            .WierzcholekUGory = h.Siatka.WierzcholekUGory, .Numeracja = h.Numeracja, .KolorArgb = h.KolorLinii.ToArgb(),
            .Grubosc = h.Grubosc, .Krycie = h.Krycie, .TrybMieszania = h.TrybMieszania}
    End Function

    Private Shared Function OdtworzSiatkeHeksagonalna(h As SiatkaHeksagonalnaKolejki, ukladMapy As UkladWspolrzednych) As NakladkaHeksagonalna
        If h Is Nothing Then Return Nothing
        'ten sam obiekt układu co mapa: rysowanie porównuje układy przez Is i w innym układzie dzieli krawędzie heksów na odcinki
        Dim uklad = If(h.KodEpsg = ukladMapy.Epsg, ukladMapy, UkladWspolrzednych.SprobujZKodu(h.KodEpsg))
        'ZKodu podstawiłby PL-1992 i siatka trafiłaby w inne miejsce
        If uklad Is Nothing Then Throw New InvalidOperationException($"Nieobsługiwany układ siatki heksagonalnej: EPSG:{h.KodEpsg}.")
        Return New NakladkaHeksagonalna(uklad, New SiatkaHeksagonalna(New PunktXY(h.PoczatekX, h.PoczatekY), h.Rozstaw, h.WierzcholekUGory),
                                        h.Numeracja, Color.FromArgb(h.KolorArgb), h.Krycie, h.Grubosc, h.TrybMieszania, h.UkladZgodnyZMapa)
    End Function

    Private Shared Function ZapiszNakladki(zestaw As ZestawNakladekWektorowych) As List(Of NakladkaWektorowaKolejki)
        Dim wynik As New List(Of NakladkaWektorowaKolejki)
        If zestaw Is Nothing Then Return wynik
        For Each w In zestaw.Warstwy
            Dim n As New NakladkaWektorowaKolejki With {
                .Nazwa = w.Nazwa, .NazwaWarstwyGpkg = w.NazwaWarstwyGpkg, .Widoczna = w.Widoczna, .JestNotatkami = w.JestNotatkami,
                .Styl = w.Styl.Kopia()}
            If Not String.IsNullOrEmpty(w.SciezkaPliku) Then
                n.Plik = StanPlikuNakladki(w)
            ElseIf w.Linie.Count > 0 OrElse w.Poligony.Count > 0 Then
                Throw New InvalidOperationException($"Nakładka „{w.Nazwa}”” ma linie lub poligony, a nie ma pliku, z którego kolejka mogłaby je wczytać.")
            Else
                For Each p In w.Punkty
                    n.Punkty.Add(New PunktNakladkiKolejki With {
                        .Szerokosc = p.Pozycja.Szerokosc, .Dlugosc = p.Pozycja.Dlugosc, .Etykieta = p.Etykieta, .Opis = p.Opis,
                        .Ikona = p.Ikona, .KolorArgb = p.KolorArgb})
                Next
            End If
            wynik.Add(n)
        Next
        Return wynik
    End Function

    ''' <summary>
    ''' Stan pliku z chwili wczytania nakładki. Okno rysuje obiekty z pamięci, a kolejka czyta plik ponownie, więc plik zmieniony
    ''' od wczytania dałby inną mapę niż eksport z okna. Ukryta warstwa nie wpływa na mapę i jej plik może być dowolny.
    ''' </summary>
    Private Shared Function StanPlikuNakladki(w As WarstwaWektorowa) As OdwolanieDoPlikuKolejki
        If Not w.Widoczna AndAlso w.StanPliku IsNot Nothing Then Return w.StanPliku.Kopia()
        Dim obecny = OdwolanieDoPlikuKolejki.ZPliku(w.SciezkaPliku)
        If w.StanPliku IsNot Nothing AndAlso (w.StanPliku.Rozmiar <> obecny.Rozmiar OrElse w.StanPliku.ZmienionoUtc <> obecny.ZmienionoUtc) Then
            Throw New IOException($"plik nakładki „{w.Nazwa}”” zmienił się po wczytaniu: {obecny.Sciezka}. Usuń nakładkę z listy i dodaj ją ponownie.")
        End If
        Return obecny
    End Function

    Private Shared Function OdtworzNakladki(nakladki As List(Of NakladkaWektorowaKolejki)) As ZestawNakladekWektorowych
        Dim zestaw As New ZestawNakladekWektorowych()
        If nakladki Is Nothing Then Return zestaw
        For Each n In nakladki
            If n Is Nothing Then Continue For
            Dim w As WarstwaWektorowa
            If n.Plik Is Nothing Then
                w = New WarstwaWektorowa()
                For Each p In If(n.Punkty, New List(Of PunktNakladkiKolejki))
                    w.Punkty.Add(New PunktWektorowy(New PunktGeo(p.Szerokosc, p.Dlugosc), p.Etykieta, p.Opis, p.Ikona, p.KolorArgb, Nothing))
                Next
                w.PrzeliczAabb()
            ElseIf n.Widoczna Then
                w = WczytajPlikNakladki(n)
            Else
                'pliku ukrytej warstwy nie czytamy, bo nie jest potrzebny do mapy i mogło go już nie być
                w = New WarstwaWektorowa With {.SciezkaPliku = n.Plik.Sciezka, .StanPliku = n.Plik.Kopia()}
            End If
            w.Nazwa = If(n.Nazwa, "")
            w.NazwaWarstwyGpkg = If(n.NazwaWarstwyGpkg, "")
            w.Widoczna = n.Widoczna
            w.JestNotatkami = n.JestNotatkami
            w.Styl = If(n.Styl IsNot Nothing, n.Styl.Kopia(), New StylWarstwyWektorowej())
            zestaw.Warstwy.Add(w)
        Next
        Return zestaw
    End Function

    Private Shared Function WczytajPlikNakladki(n As NakladkaWektorowaKolejki) As WarstwaWektorowa
        Dim plik = n.Plik.Sciezka
        If Not Path.GetExtension(plik).Equals(".gpkg", StringComparison.OrdinalIgnoreCase) Then Return CzytnikNakladekWektorowych.WczytajZPliku(plik)
        Dim warstwa = CzytnikGeoPackage.Warstwy(plik).FirstOrDefault(Function(x) x.Tabela = n.NazwaWarstwyGpkg)
        If warstwa Is Nothing Then Throw New InvalidOperationException($"W pliku {plik} nie ma warstwy „{n.NazwaWarstwyGpkg}””.")
        Return CzytnikGeoPackage.WczytajJakoNakladke(plik, warstwa)
    End Function

    ''' <summary>Opis mapy zapisany w zadaniu, a dla zadań bez niego (serie map, kreator, starsze zapisy) - opis z danych zadania.</summary>
    Private Shared Function UtworzMetadane(zadanie As DefinicjaZadaniaKolejki, nazwaMapy As String) As MetadaneMapy
        If zadanie.Eksport.Metadane IsNot Nothing Then Return zadanie.Eksport.Metadane.DoMetadanych()
        Dim meta As New MetadaneMapy With {
            .Tytul = nazwaMapy,
            .DataPobrania = zadanie.UtworzonoUtc.ToLocalTime().Date
        }
        If zadanie.Warstwy IsNot Nothing Then
            For Each w In zadanie.Warstwy
                If w IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(w.Nazwa) Then
                    meta.Warstwy.Add(w.Nazwa)
                End If
            Next
        End If
        Return meta
    End Function

    Private Shared Function UtworzGeoreferencje(eksport As ParametryEksportuKolejki) As OpcjeGeoreferencji
        Dim g = If(eksport.Georeferencja, New GeoreferencjaKolejki())
        Return New OpcjeGeoreferencji With {
            .WorldFile = g.WorldFile, .Map = g.Map, .Tab = g.Tab, .Kml = g.Kml, .Gmi = g.Gmi, .WldPoints = g.WldPoints}
    End Function

    ''' <summary>
    ''' Opis śladu lub nakładki (pliku albo folderu innej sesji), które zniknęły albo zmieniły się po dodaniu zadania;
    ''' pusty tekst - można eksportować. Mapa nie może powstać bez śladu lub widocznej nakładki ani z inną ich treścią
    ''' (decyzja autora 2026-12-22).
    ''' </summary>
    Public Shared Function ZmienioneMaterialy(zadanie As DefinicjaZadaniaKolejki) As String
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim zmiana = ZmienionyPlik(zadanie)
        Return If(zmiana <> "", zmiana, ZmienionaNakladkaSesji(zadanie))
    End Function

    Private Shared Function ZmienionyPlik(zadanie As DefinicjaZadaniaKolejki) As String
        If zadanie.Eksport Is Nothing Then Return ""
        Dim zmiana = If(zadanie.Eksport.SladArkusza?.OpisZmiany("Plik śladu"), "")
        If zmiana <> "" OrElse zadanie.Eksport.NakladkiWektorowe Is Nothing Then Return zmiana
        For Each n In zadanie.Eksport.NakladkiWektorowe
            If n Is Nothing OrElse Not n.Widoczna OrElse n.Plik Is Nothing Then Continue For
            zmiana = n.Plik.OpisZmiany($"Plik nakładki „{n.Nazwa}””")
            If zmiana <> "" Then Return zmiana
        Next
        Return ""
    End Function

    ''' <summary>
    ''' Istniejący plik, którego zadanie bez prawa nadpisywania nie może zastąpić: mapa, plik georeferencji arkusza albo tom KMZ.
    ''' Liczby tomów nie znamy przed eksportem, dlatego przeszkadza każdy tom o tej samej podstawie nazwy - tak samo jak
    ''' przy zatwierdzaniu wyniku. Plik .prj o tej samej treści nie przeszkadza. Pusty tekst - brak kolizji.
    ''' </summary>
    Public Shared Function IstniejacyPlikWyniku(zadanie As DefinicjaZadaniaKolejki) As String
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim cel = Path.GetFullPath(zadanie.Eksport.PlikDocelowy)
        If File.Exists(cel) OrElse Directory.Exists(cel) Then Return cel
        If zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad OrElse
           zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf OrElse
           zadanie.Eksport.TrybWykonania = RodzajWykonaniaEksportu.KompilacjaMbtiles Then Return ""
        Select Case zadanie.Eksport.Rodzaj
            Case RodzajEksportu.GeoTiff
                Dim folder = Path.GetDirectoryName(cel)
                Dim prj = ZapisGeoreferencji.TrescPrj(UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg))
                Return If(ZapisGeoreferencji.NazwyPlikow(Path.GetFileNameWithoutExtension(cel), ZapisRastra.Rozszerzenie(zadanie.Eksport.FormatArkusza),
                                                         UtworzGeoreferencje(zadanie.Eksport)).
                    Select(Function(n) Path.Combine(folder, n)).
                    FirstOrDefault(Function(p) (File.Exists(p) OrElse Directory.Exists(p)) AndAlso Not WymianaPlikowMapy.TakiSamPrj(p, prj)), "")
            Case RodzajEksportu.Kmz, RodzajEksportu.KmzGarmin
                Return If(EksportMapy.IstniejaceTomyKmz(cel).FirstOrDefault(), "")
        End Select
        Return ""
    End Function

    Public Shared Function UtworzZadanieEksportu(zadanie As DefinicjaZadaniaKolejki) As ZadanieEksportu
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Eksport Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów eksportu.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)

        Dim folderSesji = Path.GetFullPath(zadanie.FolderSesji)
        If Not folderSesji.EndsWith(Path.DirectorySeparatorChar) Then
            folderSesji &= Path.DirectorySeparatorChar
        End If

        Dim zrodlo As New ZrodloSegmentow(folderSesji, prefiks, styl, rozszerzenie, siatka)
        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        If planObszaru IsNot Nothing Then
            zrodlo.OgraniczDoPlanu(planObszaru)
        End If
        zrodlo.BialePrzezroczyste = zadanie.Eksport.BialePrzezroczyste
        Dim nazwaMapy = If(String.IsNullOrWhiteSpace(zadanie.Eksport.NazwaMapy),
                           Path.GetFileNameWithoutExtension(zadanie.Eksport.PlikDocelowy),
                           zadanie.Eksport.NazwaMapy)

        Dim wynikEksport As New ZadanieEksportu With {
            .Rodzaj = zadanie.Eksport.Rodzaj,
            .Zrodlo = zrodlo,
            .Uklad = uklad,
            .Plik = Path.GetFullPath(zadanie.Eksport.PlikDocelowy),
            .Nazwa = nazwaMapy,
            .PoziomMin = zadanie.Eksport.PoziomMin,
            .PoziomMax = zadanie.Eksport.PoziomMax,
            .KaflePng = zadanie.Eksport.KaflePng,
            .Nakladka = zadanie.Eksport.Nakladka,
            .JakoscJpeg = zadanie.Eksport.JakoscJpeg,
            .KorekcjaMip = If(zadanie.Eksport.Korekcja IsNot Nothing, zadanie.Eksport.Korekcja.Kopia(), New OpcjeKorekcjiMip()),
            .MaksKafli = zadanie.Eksport.MaksKafli,
            .PodzialNaTomy = zadanie.Eksport.PodzialNaTomy,
            .KolejnoscRysowania = zadanie.Eksport.KolejnoscRysowania,
            .FormatArkusza = zadanie.Eksport.FormatArkusza,
            .PiramidyGeoTiff = zadanie.Eksport.PiramidyGeoTiff,
            .Georeferencja = UtworzGeoreferencje(zadanie.Eksport),
            .PlikSladuWydruku = If(zadanie.Eksport.SladArkusza?.Sciezka, ""),
            .SiatkaKilometrowa = OdtworzSiatkeKilometrowa(zadanie.Eksport.SiatkaKilometrowa),
            .SiatkaHeksagonalna = OdtworzSiatkeHeksagonalna(zadanie.Eksport.SiatkaHeksagonalna, uklad),
            .Metadane = UtworzMetadane(zadanie, nazwaMapy),
            .NakladkiWektorowe = OdtworzNakladki(zadanie.Eksport.NakladkiWektorowe)
        }
        For Each n In If(zadanie.Eksport.NakladkiSesji, New List(Of NakladkaSesjiKolejki))
            If n IsNot Nothing Then wynikEksport.Nakladki.Add(OdtworzNakladkeSesji(n))
        Next

        If zadanie.Eksport.TrybWykonania = RodzajWykonaniaEksportu.WieloskalowyZeZrodelPoziomow AndAlso
           zadanie.StopnieSkali IsNot Nothing AndAlso zadanie.StopnieSkali.Count > 0 Then
            For Each st In zadanie.StopnieSkali
                If st Is Nothing Then Continue For
                Dim siatkaStopnia = New Siatka(New Zasieg(zadanie.Obszar.XDol, zadanie.Obszar.YLewy, zadanie.Obszar.XGora, zadanie.Obszar.YPrawy),
                                               st.PikselMetry, zadanie.Obszar.BokSegmentuPiksele)
                Dim folderStopnia = Path.GetFullPath(st.FolderSesji)
                If Not folderStopnia.EndsWith(Path.DirectorySeparatorChar) Then folderStopnia &= Path.DirectorySeparatorChar
                Dim zrStopnia As New ZrodloSegmentow(folderStopnia, prefiks, styl, rozszerzenie, siatkaStopnia)
                wynikEksport.ZrodlaPoziomow.Add(New ZrodloPoziomow With {
                    .PoziomMin = st.PoziomMin,
                    .PoziomMax = st.PoziomMax,
                    .Zrodlo = zrStopnia
                })
            Next
        End If

        Return wynikEksport
    End Function

    Public Shared Function UtworzKompilacjeMbtiles(zadanie As DefinicjaZadaniaKolejki) _
        As (Warstwy As List(Of WarstwaWielowarstwowa), Opcje As OpcjeKompilatoraMbtiles)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Eksport Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów eksportu.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)

        Dim warstwy As New List(Of WarstwaWielowarstwowa)
        Dim stopnie = If(zadanie.StopnieSkali, New List(Of StopienSkaliKolejki)())
        For i = 0 To stopnie.Count - 1
            Dim st = stopnie(i)
            If st Is Nothing Then Continue For
            Dim siatkaStopnia = New Siatka(New Zasieg(zadanie.Obszar.XDol, zadanie.Obszar.YLewy, zadanie.Obszar.XGora, zadanie.Obszar.YPrawy),
                                           st.PikselMetry, zadanie.Obszar.BokSegmentuPiksele)
            Dim folderStopnia = Path.GetFullPath(st.FolderSesji)
            If Not folderStopnia.EndsWith(Path.DirectorySeparatorChar) Then folderStopnia &= Path.DirectorySeparatorChar
            Dim zrStopnia As New ZrodloSegmentow(folderStopnia, prefiks, styl, rozszerzenie, siatkaStopnia)

            warstwy.Add(New WarstwaWielowarstwowa With {
                .Folder = folderStopnia,
                .Tytul = If(String.IsNullOrWhiteSpace(st.NazwaStopnia), $"Stopień {i + 1}", st.NazwaStopnia),
                .PoziomMin = st.PoziomMin,
                .PoziomMax = st.PoziomMax,
                .Krycie = 1.0,
                .Kolejnosc = i,
                .Wlaczona = True,
                .Siatka = siatkaStopnia,
                .Uklad = uklad,
                .Zrodlo = zrStopnia
            })
        Next

        Dim nazwaMapy = If(String.IsNullOrWhiteSpace(zadanie.Eksport.NazwaMapy),
                           Path.GetFileNameWithoutExtension(zadanie.Eksport.PlikDocelowy),
                           zadanie.Eksport.NazwaMapy)
        Dim opcje As New OpcjeKompilatoraMbtiles With {
            .PlikDocelowy = Path.GetFullPath(zadanie.Eksport.PlikDocelowy),
            .Format = zadanie.Eksport.Rodzaj,
            .NazwaMapy = nazwaMapy,
            .FormatKafli = If(zadanie.Eksport.KaflePng, FormatKafliMbtiles.TylkoPng, FormatKafliMbtiles.SmartHybrid),
            .JakoscJpeg = zadanie.Eksport.JakoscJpeg,
            .PoziomMin = zadanie.Eksport.PoziomMin,
            .PoziomMax = zadanie.Eksport.PoziomMax,
            .Korekta = If(zadanie.Eksport.Korekcja IsNot Nothing, zadanie.Eksport.Korekcja.Kopia(), New OpcjeKorekcjiMip())
        }
        Return (warstwy, opcje)
    End Function

End Class
