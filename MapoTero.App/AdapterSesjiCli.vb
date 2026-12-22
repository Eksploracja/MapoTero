Option Strict On
Option Explicit On

Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>
''' Rzeczywisty adapter sesji dla trybu wiersza poleceń (CLI).
''' Realizuje bezokienkowe pobieranie segmentów i eksport map na podstawie pliku sesji (conf.txt).
''' </summary>
Friend NotInheritable Class AdapterSesjiCli
    Implements IWykonawcaSesjiCli

    Private NotInheritable Class BezposredniPostep(Of T)
        Implements IProgress(Of T)

        Private ReadOnly _akcja As Action(Of T)

        Public Sub New(akcja As Action(Of T))
            _akcja = akcja
        End Sub

        Public Sub Report(value As T) Implements IProgress(Of T).Report
            _akcja?(value)
        End Sub
    End Class

    Private Shared Function WyznaczFolderSesji(sciezka As String) As String
        Dim f = Path.GetFullPath(sciezka.Trim())
        If File.Exists(f) Then
            f = Path.GetDirectoryName(f)
        End If
        If Not f.EndsWith(Path.DirectorySeparatorChar) AndAlso Not f.EndsWith(Path.AltDirectorySeparatorChar) Then
            f &= Path.DirectorySeparatorChar
        End If
        Return f
    End Function

    Private Shared Function WczytajSesje(folderSesji As String) As (Conf As KonfiguracjaSesji, Siatka As Siatka, Uklad As UkladWspolrzednych)
        Dim plikConf = Path.Combine(folderSesji, "conf.txt")
        If Not File.Exists(plikConf) Then
            Throw New FileNotFoundException("W folderze sesji nie znaleziono pliku conf.txt.", plikConf)
        End If

        Dim conf = KonfiguracjaSesji.Wczytaj(plikConf, NarzedziaTekstu.KodowanieSystemowe())
        Dim uklad = UkladWspolrzednych.ZKodu(conf.UkladEpsg)
        Dim zasieg As New Zasieg(NarzedziaTekstu.Wartosc(conf.XDol), NarzedziaTekstu.Wartosc(conf.YLewy),
                                 NarzedziaTekstu.Wartosc(conf.XGora), NarzedziaTekstu.Wartosc(conf.YPrawy))
        Dim siatka As New Siatka(zasieg, NarzedziaTekstu.Wartosc(conf.RozmiarPiksela), NarzedziaTekstu.WartoscCalkowita(conf.BokSegmentuPx))
        If Not siatka.Poprawna Then
            Throw New InvalidDataException("Plik conf.txt zawiera niepoprawne parametry siatki.")
        End If
        Return (conf, siatka, uklad)
    End Function

    Friend Shared Function PrzygotujZrodloMap(conf As KonfiguracjaSesji) As Dictionary(Of String, PlikWarstw)
        Dim zrodla As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)
        If String.IsNullOrEmpty(Program.FolderDanych) Then Program.UstalFolderyProgramu()

        Dim zbioryList = conf.WybranyZestaw().Zbiory()
        For Each zb In zbioryList
            If String.IsNullOrWhiteSpace(zb) OrElse zrodla.ContainsKey(zb) Then Continue For
            For Each folder In {Program.FolderWarstwDanych, Program.FolderWarstwProgramu}
                Dim plik = Path.Combine(folder, zb & ".txt")
                If Not File.Exists(plik) Then Continue For
                Try
                    zrodla(zb) = PlikWarstw.Wczytaj(plik)
                    Exit For
                Catch
                    'Dawne sesje mogą korzystać z adresu w conf.txt także przy nieczytelnym pliku zbioru.
                End Try
            Next
        Next

        If zrodla.Count = 0 AndAlso Not String.IsNullOrEmpty(conf.AdresSerwera) Then
            Dim pw As New PlikWarstw With {
                .Adres = conf.AdresSerwera,
                .FormatObrazu = conf.Format
            }
            For Each w In conf.WybraneWarstwy()
                pw.Warstwy.Add(New WarstwaMapy With {.Nazwa = w})
            Next
            Dim nazwaZbioru = If(String.IsNullOrEmpty(conf.RodzajMapy), "sesja", conf.RodzajMapy)
            zrodla(nazwaZbioru) = pw
        End If

        Return zrodla
    End Function

    Friend Shared Function ZestawDoPobrania(conf As KonfiguracjaSesji, zrodla As Dictionary(Of String, PlikWarstw)) As ZestawWarstw
        Dim zestaw = conf.WybranyZestaw()
        For Each warstwa In zestaw.Warstwy
            Dim zrodlo As PlikWarstw = Nothing
            If String.IsNullOrWhiteSpace(warstwa.Adres) AndAlso zrodla.TryGetValue(warstwa.Zbior, zrodlo) Then
                warstwa.Adres = zrodlo.Adres
            End If
        Next
        Return zestaw
    End Function

    Public Async Function PobierzSesjeAsync(opcje As OpcjeCli, postep As IProgress(Of PostepCli), ct As CancellationToken) As Task _
        Implements IWykonawcaSesjiCli.PobierzSesjeAsync

        Dim folder = WyznaczFolderSesji(opcje.SciezkaSesji)
        Dim sesja = WczytajSesje(folder)
        Dim weryfikacja = GeometriaSesji.WeryfikujSesje(folder, sesja.Conf, sesja.Siatka, sesja.Uklad)
        If Not weryfikacja.Poprawny Then
            Throw New InvalidOperationException(weryfikacja.Komunikat)
        End If
        Dim zrodla = PrzygotujZrodloMap(sesja.Conf)
        Dim zestaw = ZestawDoPobrania(sesja.Conf, zrodla)

        Dim zadanie As New ZadaniePobierania With {
            .Folder = folder,
            .Uklad = sesja.Uklad,
            .Siatka = sesja.Siatka,
            .Zbiory = zestaw.Zbiory(),
            .Adresy = zestaw.Adresy(),
            .Warstwy = sesja.Conf.WybraneWarstwy(),
            .Krycia = sesja.Conf.KryciaWarstw(),
            .TrybyMieszania = sesja.Conf.TrybyMieszaniaWarstw,
            .Przezroczystosc = sesja.Conf.Przezroczystosc,
            .Korytarz = Korytarz.ZFolderu(folder),
            .PlanObszaru = weryfikacja.Plan,
            .ZrodlaMap = zrodla,
            .AdresSerwera = sesja.Conf.AdresSerwera,
            .Format = sesja.Conf.Format,
            .Prefiks = sesja.Conf.Prefiks,
            .TrekBuddy = sesja.Conf.TrekBuddy,
            .Numeracja = Siatka.StylZTekstu(If(String.IsNullOrEmpty(sesja.Conf.Numeracja), "y_x", sesja.Conf.Numeracja)),
            .LiczbaWatkow = Math.Max(1, Ustawienia.LiczbaWatkow),
            .LimitCzasuSekundy = Math.Max(30, Ustawienia.LimitCzasuSekundy),
            .IloscProb = Math.Max(1, Ustawienia.IloscProbPobrania),
            .PrzerwaSekundy = 1,
            .PrzerwyPonowienPustych = PustaWarstwa.PrzerwyZTekstu(Ustawienia.PrzerwyPonowienPustychWarstw)
        }

        Dim postepPobierania As New BezposredniPostep(Of PostepPobierania)(
            Sub(p)
                postep?.Report(New PostepCli With {
                    .Etap = "Pobieranie",
                    .Wykonano = p.Pobrane,
                    .Razem = p.Wszystkie,
                    .Komunikat = p.Komunikat
                })
            End Sub)

        Dim wynik = Await PobieranieSegmentow.PobierzAsync(zadanie, postepPobierania, ct).ConfigureAwait(False)
        If wynik.Przerwano Then Throw New OperationCanceledException(ct)
        If wynik.Nieudane > 0 Then
            Throw New IOException($"Nie pobrano wszystkich segmentów ({wynik.Nieudane} błędów z {wynik.Wszystkie}).")
        End If
    End Function

    Public Async Function EksportujSesjeAsync(opcje As OpcjeCli, postep As IProgress(Of PostepCli), ct As CancellationToken) As Task(Of String) _
        Implements IWykonawcaSesjiCli.EksportujSesjeAsync

        Dim folder = WyznaczFolderSesji(opcje.SciezkaSesji)
        Dim sesja = WczytajSesje(folder)

        Dim rodzaj As RodzajEksportu = RodzajEksportu.MBTiles
        Dim rozszerzenie As String = ".mbtiles"
        Dim fmt = If(String.IsNullOrEmpty(opcje.FormatEksportu), "mbtiles", opcje.FormatEksportu.ToLowerInvariant())

        Select Case fmt
            Case "kmz"
                rodzaj = RodzajEksportu.Kmz
                rozszerzenie = ".kmz"
            Case "jnx"
                rodzaj = RodzajEksportu.Jnx
                rozszerzenie = ".jnx"
            Case "gpkg", "geopackage"
                rodzaj = RodzajEksportu.GeoPackage
                rozszerzenie = ".gpkg"
            Case "sqlitedb"
                rodzaj = RodzajEksportu.SQLiteDB
                rozszerzenie = ".sqlitedb"
            Case "orux", "oruxmaps"
                rodzaj = RodzajEksportu.OruxMaps
                rozszerzenie = "_oruxmaps"
            Case "geotiff", "tif", "tiff", "arkusz"
                rodzaj = RodzajEksportu.GeoTiff
                rozszerzenie = ".tif"
            Case "trekbuddy", "tar"
                rodzaj = RodzajEksportu.TrekBuddy
                rozszerzenie = ".tar"
            Case Else
                rodzaj = RodzajEksportu.MBTiles
                rozszerzenie = ".mbtiles"
        End Select

        Dim plikWyjsciowy = opcje.SciezkaWyjsciowa
        If String.IsNullOrEmpty(plikWyjsciowy) Then
            Dim nazwa = "_eksport_" & sesja.Siatka.LiczbaKolumn & "x" & sesja.Siatka.LiczbaWierszy & rozszerzenie
            plikWyjsciowy = Path.Combine(folder, nazwa)
        End If

        If Not opcje.NadpiszIstniejacy Then
            Dim istnieje As Boolean = If(rodzaj = RodzajEksportu.OruxMaps, Directory.Exists(plikWyjsciowy), File.Exists(plikWyjsciowy))
            If istnieje Then
                Throw New IOException($"Plik wynikowy już istnieje: {plikWyjsciowy}. Użyj --nadpisz, aby nadpisać.")
            End If
        End If

        Dim przytnij As Boolean = False
        Dim maska As Func(Of Double, Double, Boolean) = Nothing
        Dim planObszaru As PlanSegmentowObszaru = Nothing
        If Not String.IsNullOrWhiteSpace(opcje.SciezkaPoligonu) Then
            Dim poli = ParserPoligonu.WczytajZPliku(opcje.SciezkaPoligonu)
            Dim poliWUkladzie = poli.PrzeliczWspolrzedne(
                Function(p)
                    Dim wgs = ZestawPoligonow.PunktDoWgs84(poli.WykrytyUklad, p)
                    Dim xy = sesja.Uklad.ZWgs84(wgs.Polnoc, wgs.Wschod)
                    Return New Punkt2D(xy.Y, xy.X)
                End Function)
            przytnij = True
            maska = Function(x, y) poliWUkladzie.ZawieraPunkt(New Punkt2D(y, x))
            'plan sam przelicza poligon z jego układu - wcześniejsze przeliczenie na WGS84 zostawiało oznaczenie układu pliku,
            'więc stopnie były traktowane jak metry i plan wychodził pusty (PD-02)
            Dim obszarPoli = ObszarPobierania.ZPoligonu(poli)
            planObszaru = PlanSegmentowObszaru.Utworz(obszarPoli, sesja.Siatka, sesja.Uklad)
        Else
            Dim weryfikacja = GeometriaSesji.WeryfikujSesje(folder, sesja.Conf, sesja.Siatka, sesja.Uklad)
            If Not weryfikacja.Poprawny Then
                Throw New InvalidOperationException(weryfikacja.Komunikat)
            End If
            planObszaru = weryfikacja.Plan
            If weryfikacja.Obszar.Rodzaj = RodzajObszaruPobierania.Korytarz AndAlso weryfikacja.Obszar.Korytarz IsNot Nothing Then
                przytnij = True
                maska = weryfikacja.Obszar.Korytarz.UtworzMaske(sesja.Siatka.ZasiegSiatki, sesja.Uklad)
            ElseIf weryfikacja.Obszar.Rodzaj = RodzajObszaruPobierania.Poligon AndAlso weryfikacja.Obszar.Poligon IsNot Nothing Then
                Dim ukladPoli = weryfikacja.Obszar.Poligon.WykrytyUklad
                Dim poliWUkladzie = weryfikacja.Obszar.Poligon.PrzeliczWspolrzedne(
                    Function(p)
                        Dim wgs = ZestawPoligonow.PunktDoWgs84(ukladPoli, p)
                        Dim xy = sesja.Uklad.ZWgs84(wgs.Polnoc, wgs.Wschod)
                        Return New Punkt2D(xy.Y, xy.X)
                    End Function)
                przytnij = True
                maska = Function(x, y) poliWUkladzie.ZawieraPunkt(New Punkt2D(y, x))
            End If
        End If

        Dim numeracja = Siatka.StylZTekstu(If(String.IsNullOrEmpty(sesja.Conf.Numeracja), "y_x", sesja.Conf.Numeracja))
        Dim raportKompletnosci = KontrolaKompletnosciSesji.Sprawdz(folder, sesja.Siatka, sesja.Uklad, sesja.Conf.Format,
                                                                   sesja.Conf.Prefiks, numeracja, sesja.Conf.TrekBuddy, planObszaru)
        If raportKompletnosci.Brakujace > 0 Then
            Throw New IOException($"Brakuje {raportKompletnosci.Brakujace} segmentów w planie sesji.")
        End If

        Dim zrodlo = ZrodloSegmentow.ZSesji(folder, sesja.Conf, numeracja, sesja.Siatka, przytnij, maska)
        zrodlo.OgraniczDoPlanu(planObszaru)

        Dim zadanie As New ZadanieEksportu With {
            .Rodzaj = rodzaj,
            .Zrodlo = zrodlo,
            .Uklad = sesja.Uklad,
            .Plik = plikWyjsciowy,
            .PlanObszaru = planObszaru,
            .JakoscJpeg = 75,
            .FormatArkusza = FormatArkusza.GeoTiff,
            .PiramidyGeoTiff = True,
            .Nazwa = Path.GetFileNameWithoutExtension(plikWyjsciowy)
        }

        If OpcjeEksportuUi.CzyObslugujeSiatki(rodzaj) Then
            If opcje.SiatkaKilometrowa Then
                Dim km = If(FormSiatkaKilometrowa.OdczytajZSesji(folder, sesja.Uklad), FormSiatkaKilometrowa.Domyslna(sesja.Uklad))
                If Not OpcjeEksportuUi.CzyObslugujeRamkeArkusza(rodzaj) Then
                    km = km.Kopia()
                    km.TylkoRamka = False
                    km.BialyMarginesMm = 0
                    km.StopkaRedakcyjna = False
                    km.Opisy = OpisySiatkiArkusza.Brak
                End If
                zadanie.SiatkaKilometrowa = km
            End If
            If opcje.SiatkaHeksagonalna Then
                zadanie.SiatkaHeksagonalna = PanelSiatkiHeksagonalnej.OdczytajZSesji(folder, sesja.Uklad, sesja.Siatka.ZasiegSiatki)
            End If
        End If

        If zadanie.Piramida Then
            Dim srodek = sesja.Uklad.DoWgs84(sesja.Siatka.ZasiegSiatki.Srodek)
            Dim poziomBazowy = WebMercator.PoziomDlaRozdzielczosci(EksportMapy.PikselWMetrach(zrodlo, sesja.Uklad), srodek.Szerokosc)
            zadanie.PoziomMax = Math.Max(0, poziomBazowy)
            zadanie.PoziomMin = Math.Max(0, poziomBazowy - 4)
        End If

        Dim postepEksportu As New BezposredniPostep(Of Integer)(
            Sub(procent)
                postep?.Report(New PostepCli With {
                    .Etap = "Eksport",
                    .Wykonano = procent,
                    .Razem = 100,
                    .Komunikat = $"{procent}%"
                })
            End Sub)

        Await Task.Run(Function() EksportMapy.EksportujBezpiecznie(zadanie, postepEksportu, ct), ct).ConfigureAwait(False)
        RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(plikWyjsciowy, rodzaj.ToString(), folder)
        Return plikWyjsciowy
    End Function

End Class
