'Copyright (C) <2015>  pajakt
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Text
Imports MapoTero.Core
Imports Xunit

Public Class PlikiSesjiTesty

    'conf.txt zapisany przez dotychczasowe wersje programu (WriteLine), z polem warstwy jako #ERROR 448#
    Private Shared ReadOnly StaryConf As String = String.Join(vbCrLf, {
        """C:\MapoTero\download\""", """skany_map_topograficznych""", """500000""", """600000""", """501000""", """601500""",
        """250""", """2""", """Raster_25_1965""", "#ERROR 448#", """""", """""", """""", """""", """""", """""", """""", """""", """""", """""",
        "1", """jpeg""", """_""", "#FALSE#", """52,3""", """19,2""", """10""", """NrWiersza_NrKolumny""", ""})

    <Fact>
    Public Sub OdczytStaregoConf()
        Dim c = New CzytnikPlikuVbTest(StaryConf).Konfiguracja()
        Assert.Equal("C:\MapoTero\download\", c.Folder)
        Assert.Equal("skany_map_topograficznych", c.RodzajMapy)
        Assert.Equal("500000", c.XDol)
        Assert.Equal("601500", c.YPrawy)
        Assert.Equal("250", c.BokSegmentuPx)
        Assert.Equal("2", c.RozmiarPiksela)
        Assert.Equal("Raster_25_1965", c.Warstwy(0))
        Assert.Equal("", c.Warstwy(1))
        Assert.Equal(1, c.LiczbaWarstw)
        Assert.Equal("jpeg", c.Format)
        Assert.False(c.PobierajPowyzejOstatniego)
        Assert.Equal("52,3", c.SrodekMapySzerokosc)
        Assert.Equal("NrWiersza_NrKolumny", c.Numeracja)
        'brak pola układu w starym pliku - PL-1992
        Assert.Equal(2180, c.UkladEpsg)
    End Sub

    <Fact>
    Public Sub OdczytConfBezNumeracji()
        'pliki z wersji sprzed dodania stylu numeracji kończą się na skali mapy
        Dim tekst As String = StaryConf.Substring(0, StaryConf.IndexOf("""NrWiersza"))
        Dim c = New CzytnikPlikuVbTest(tekst).Konfiguracja()
        Assert.Equal("10", c.SkalaMapy)
        Assert.Equal("", c.Numeracja)
    End Sub

    <Fact>
    Public Sub ZapisIOdczytConf()
        Dim c As New KonfiguracjaSesji With {.Folder = "D:\mapy\", .RodzajMapy = "ortofotomapa", .XDol = "1", .YLewy = "2", .XGora = "3",
            .YPrawy = "4", .BokSegmentuPx = "2048", .RozmiarPiksela = "0.25", .LiczbaWarstw = 2, .Format = "png", .Prefiks = "_",
            .PobierajPowyzejOstatniego = True, .SrodekMapySzerokosc = "52.1", .SrodekMapyDlugosc = "21", .SkalaMapy = "12",
            .Numeracja = "1_2_3", .UkladEpsg = 2178}
        c.Warstwy(0) = "Raster"
        c.Warstwy(1) = "Inna warstwa"
        Dim tekst = c.DoTekstu()
        Assert.StartsWith("""D:\mapy\""" & vbCrLf & """ortofotomapa""", tekst)
        Assert.Contains(vbCrLf & "2" & vbCrLf & """png""", tekst)
        Assert.Contains("#TRUE#", tekst)

        Dim d = New CzytnikPlikuVbTest(tekst).Konfiguracja()
        Assert.Equal("Inna warstwa", d.Warstwy(1))
        Assert.Equal(2, d.LiczbaWarstw)
        Assert.True(d.PobierajPowyzejOstatniego)
        Assert.Equal("1_2_3", d.Numeracja)
        Assert.Equal(2178, d.UkladEpsg)
        Assert.False(d.TrekBuddy)
    End Sub

    ''' <summary>
    ''' Tryb TrekBuddy zapisywany na końcu conf.txt (dawniej niezapisywany - wznowione po ponownym uruchomieniu pobieranie
    ''' sesji TrekBuddy zapisywało w niej zwykłe segmenty); plik bez tego pola (starsze wersje) - tryb wyłączony.
    ''' </summary>
    <Fact>
    Public Sub ConfZapamietujeTrybTrekBuddy()
        Dim c As New KonfiguracjaSesji With {.Folder = "D:\mapy\", .BokSegmentuPx = "512", .Format = "jpeg", .TrekBuddy = True,
            .TrybyMieszaniaWarstw = "0"}
        Dim tekst = c.DoTekstu()
        Assert.EndsWith("""0""" & vbCrLf & "#TRUE#" & vbCrLf, tekst)
        Assert.True(New CzytnikPlikuVbTest(tekst).Konfiguracja().TrekBuddy)
        'plik ze starszej wersji kończy się na trybach mieszania warstw
        Dim stary = tekst.Substring(0, tekst.LastIndexOf("#TRUE#", StringComparison.Ordinal))
        Assert.False(New CzytnikPlikuVbTest(stary).Konfiguracja().TrekBuddy)
    End Sub

    Private Shared Function Sesja() As KonfiguracjaSesji
        Dim c As New KonfiguracjaSesji With {.RodzajMapy = "ortofotomapa", .XDol = "486371", .YLewy = "505201", .XGora = "498547",
            .YPrawy = "519275", .BokSegmentuPx = "2000", .RozmiarPiksela = "1", .LiczbaWarstw = 1, .Format = "jpeg", .Prefiks = "_",
            .Numeracja = "NrWiersza_NrKolumny", .UkladEpsg = 2180, .AdresSerwera = "https://serwer/wms?layers="}
        c.Warstwy(0) = "Raster"
        Return c
    End Function

    <Fact>
    Public Sub TaSamaSiatkaWznowienieSesji()
        Dim a = Sesja()
        'inny zasięg zaznaczenia w obrębie tych samych pełnych segmentów, inny środek mapy i data - ta sama siatka
        Dim b = Sesja()
        b.XGora = "500000" : b.YPrawy = "521201" : b.SkalaMapy = "15" : b.DataPobrania = "2026-01-01" : b.Format = "jpg"
        Assert.True(a.TaSamaSiatka(b))
        Assert.True(b.TaSamaSiatka(a))
    End Sub

    <Fact>
    Public Sub TaSamaSiatkaInnaSesja()
        Dim zmiany As New List(Of Action(Of KonfiguracjaSesji)) From {
            Sub(c) c.XDol = "484371",
            Sub(c) c.YLewy = "505200",
            Sub(c) c.XGora = "500372",
            Sub(c) c.BokSegmentuPx = "1000",
            Sub(c) c.RozmiarPiksela = "0.5",
            Sub(c) c.UkladEpsg = 2178,
            Sub(c) c.Warstwy(0) = "Inna",
            Sub(c) c.AdresSerwera = "https://inny/wms?layers=",
            Sub(c) c.Format = "png",
            Sub(c) c.Prefiks = "a",
            Sub(c) c.Numeracja = "1_2_3",
            Sub(c) c.Przezroczystosc = True,
            Sub(c) c.KrycieWarstw = "50"}
        For Each zmiana In zmiany
            Dim b = Sesja()
            zmiana(b)
            Assert.False(Sesja().TaSamaSiatka(b))
        Next
        Assert.False(Sesja().TaSamaSiatka(Nothing))
    End Sub

    <Fact>
    Public Sub TaSamaSiatkaBezAdresuSerwera()
        'conf.txt starszych wersji nie ma adresu serwera - porównywana jest nazwa zbioru map
        Dim a = Sesja(), b = Sesja()
        b.AdresSerwera = ""
        Assert.True(a.TaSamaSiatka(b))
        b.RodzajMapy = "skany_map_topograficznych"
        Assert.False(a.TaSamaSiatka(b))
    End Sub

    <Fact>
    Public Sub LiczbaPlikowSegmentowWFolderze()
        Dim folder = Path.Combine(Path.GetTempPath(), "mapotero_test_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            For Each nazwa In {"_01_01.jpg", "_01_02.jpg", "_scalone.tif", "conf.txt", "a_01_01.jpg"}
                File.WriteAllText(Path.Combine(folder, nazwa), "x")
            Next
            Assert.Equal(2, Sesja().LiczbaPlikowSegmentow(folder))
            Assert.Equal(0, Sesja().LiczbaPlikowSegmentow(Path.Combine(folder, "brak")))
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Theory>
    <InlineData("_", True)>
    <InlineData("", True)>
    <InlineData("mapa_2026-", True)>
    <InlineData("a:b", False)>
    <InlineData("C:\x", False)>
    <InlineData("..\x", False)>
    <InlineData("a/b", False)>
    <InlineData("a?", False)>
    <InlineData("a*b", False)>
    <InlineData("a|b", False)>
    Public Sub WalidacjaPrzedrostka(prefiks As String, poprawny As Boolean)
        Assert.Equal(poprawny, KonfiguracjaSesji.BladPrzedrostka(prefiks) = "")
    End Sub

    <Fact>
    Public Sub CzytnikPolWJednymWierszu()
        Dim r As New CzytnikPlikuVb("""a,b"",12,#TRUE#" & vbCrLf & """x""")
        Assert.Equal("a,b", r.Nastepne())
        Assert.Equal(12, r.NastepnaLiczbaCalkowita())
        Assert.True(r.NastepnyLogiczny())
        Assert.Equal("x", r.Nastepne())
        Assert.True(r.KoniecPliku)
        Assert.Throws(Of EndOfStreamException)(Function() r.Nastepne())
    End Sub

    <Fact>
    Public Sub UstawieniaWStarymFormacie()
        'dawny plik domyślny: bez chkkml/chktab, z kluczem "numeracja" zamiast "numeracja_" i dodatkowym chkTB
        Dim sciezka = Path.GetTempFileName()
        File.WriteAllText(sciezka, String.Join(vbCrLf, {"folder segmentow", "C:\d\", "chkgmi", "True", "chkTB", "False",
                                                         "numeracja", "1_2_3", "iloscProbPobrania", "4", "x_start", "52.3"}))
        Dim u = PlikUstawien.Wczytaj(sciezka, Encoding.UTF8)
        File.Delete(sciezka)
        Assert.True(u.Logiczna("chkgmi", False))
        Assert.False(u.Logiczna("chkkml", False))
        Assert.Equal("1_2_3", u.Tekst("numeracja", "?"))
        Assert.Equal(4, u.Calkowita("iloscProbPobrania", 3))
        Assert.Equal(5, u.Calkowita("przerwaMiedzyProbami", 5))
        Assert.Equal("52.3", u.Tekst("x_start", ""))
    End Sub

    <Fact>
    Public Sub ZapisUstawien()
        Dim u As New PlikUstawien()
        u.Ustaw("chkgmi", True)
        u.Ustaw("iloscProbPobrania", 3)
        u.Ustaw("x_start", "52.3")
        Assert.Equal("chkgmi" & vbCrLf & "True" & vbCrLf & "iloscProbPobrania" & vbCrLf & "3" & vbCrLf & "x_start" & vbCrLf & "52.3" & vbCrLf, u.DoTekstu())
    End Sub

    <Fact>
    Public Sub SzerokoscPaneluWLastsettings()
        Dim plik = Path.GetTempFileName()
        Try
            Dim u As New MapoTero.UstawieniaProgramu With {.SzerokoscPanelu = 340}
            u.Zapisz(plik)
            Dim w As New MapoTero.UstawieniaProgramu()
            w.Wczytaj(plik)
            Assert.Equal(340, w.SzerokoscPanelu)

            'plik ze starszej wersji (bez tego ustawienia) albo z błędną wartością - szerokość domyślna (0)
            File.WriteAllText(plik, "watki" & vbCrLf & "4" & vbCrLf)
            Dim w2 As New MapoTero.UstawieniaProgramu()
            w2.Wczytaj(plik)
            Assert.Equal(0, w2.SzerokoscPanelu)
            File.WriteAllText(plik, "szerokosc_panelu" & vbCrLf & "-50" & vbCrLf)
            Dim w3 As New MapoTero.UstawieniaProgramu()
            w3.Wczytaj(plik)
            Assert.Equal(0, w3.SzerokoscPanelu)
        Finally
            File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub DawnaEdycjaXYNieBlokujeZaznaczania()
        'lastsettings.txt z wersji, w której pole edycji XY było widoczne - zapamiętane True blokowało zaznaczanie (ER-02)
        Dim plik = Path.GetTempFileName()
        Try
            File.WriteAllText(plik, "edycja_xy" & vbCrLf & "True" & vbCrLf)
            Dim w As New MapoTero.UstawieniaProgramu()
            w.Wczytaj(plik)
            Assert.False(w.EdycjaXY)
        Finally
            File.Delete(plik)
        End Try
    End Sub

    ''' <summary>Pomocnik: odczyt konfiguracji z tekstu przez plik tymczasowy.</summary>
    Private Class CzytnikPlikuVbTest
        Private ReadOnly _tekst As String
        Public Sub New(tekst As String)
            _tekst = tekst
        End Sub
        Public Function Konfiguracja() As KonfiguracjaSesji
            Dim sciezka = Path.GetTempFileName()
            Try
                File.WriteAllText(sciezka, _tekst, Encoding.UTF8)
                Return KonfiguracjaSesji.Wczytaj(sciezka, Encoding.UTF8)
            Finally
                File.Delete(sciezka)
            End Try
        End Function
    End Class

    <Fact>
    Public Sub ProponowanaNazwaFolderuSesji_GenerujeBezpiecznaNazwe()
        Dim d As New DateTime(2026, 11, 16, 22, 15, 30)
        Assert.Equal("sesja_ortofotomapa_2026-11-16_221530", KonfiguracjaSesji.ProponowanaNazwaFolderuSesji("ortofotomapa", d))
        Assert.Equal("sesja_2026-11-16_221530", KonfiguracjaSesji.ProponowanaNazwaFolderuSesji("", d))
        Assert.Equal("sesja_2026-11-16_221530", KonfiguracjaSesji.ProponowanaNazwaFolderuSesji(Nothing, d))
        Assert.Equal("sesja_geologiczna_50_SMGP_2026-11-16_221530", KonfiguracjaSesji.ProponowanaNazwaFolderuSesji("geologiczna_50_SMGP", d))
        'znaki specjalne i polskie
        Assert.Equal("sesja_mapa_terenowa_1_2026-11-16_221530", KonfiguracjaSesji.ProponowanaNazwaFolderuSesji("mapa/terenowa:1", d))
    End Sub

    <Fact>
    Public Sub NajnowszyFolderSesji_WyszukujePodfolderLubFallback()
        Dim tempDir = Path.Combine(Path.GetTempPath(), "MapoTero_TestSesji_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(tempDir)
        Try
            ' Początkowo brak jakichkolwiek sesji
            Assert.Equal("", KonfiguracjaSesji.NajnowszyFolderSesji(tempDir))

            ' Stary plik conf.txt w samym folderze głównym (fallback)
            Dim staryConf = Path.Combine(tempDir, "conf.txt")
            File.WriteAllText(staryConf, "test")
            File.SetLastWriteTimeUtc(staryConf, DateTime.UtcNow.AddMinutes(-5))
            Assert.Equal(tempDir.TrimEnd("\"c) & "\", KonfiguracjaSesji.NajnowszyFolderSesji(tempDir))

            ' Podkatalog ze starszą sesją
            Dim pod1 = Path.Combine(tempDir, "sesja_1")
            Directory.CreateDirectory(pod1)
            Dim conf1 = Path.Combine(pod1, "conf.txt")
            File.WriteAllText(conf1, "sesja 1")
            File.SetLastWriteTimeUtc(conf1, DateTime.UtcNow.AddMinutes(-10))

            ' Podkatalog z nowszą sesją
            Dim pod2 = Path.Combine(tempDir, "sesja_2")
            Directory.CreateDirectory(pod2)
            Dim conf2 = Path.Combine(pod2, "conf.txt")
            File.WriteAllText(conf2, "sesja 2")
            File.SetLastWriteTimeUtc(conf2, DateTime.UtcNow)

            ' Powinien wybrać pod2 jako najnowszy podfolder sesji
            Dim najnowszy = KonfiguracjaSesji.NajnowszyFolderSesji(tempDir)
            Assert.Equal(pod2.TrimEnd("\"c) & "\", najnowszy)

            ' Sesja w folderze głównym nowsza od podfolderów - wygrywa mimo istnienia podfolderów
            File.SetLastWriteTimeUtc(staryConf, DateTime.UtcNow.AddMinutes(5))
            Assert.Equal(tempDir.TrimEnd("\"c) & "\", KonfiguracjaSesji.NajnowszyFolderSesji(tempDir))
        Finally
            If Directory.Exists(tempDir) Then Directory.Delete(tempDir, True)
        End Try
    End Sub

    <Fact>
    Public Sub OstatnieFolderySesji_OdNajnowszejZLimitem()
        Dim tempDir = Path.Combine(Path.GetTempPath(), "MapoTero_TestOstatnich_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(tempDir)
        Try
            Assert.Empty(KonfiguracjaSesji.OstatnieFolderySesji(tempDir, 5))
            For i = 1 To 4
                Dim pod = Path.Combine(tempDir, "sesja_" & i)
                Directory.CreateDirectory(pod)
                Dim conf = Path.Combine(pod, "conf.txt")
                File.WriteAllText(conf, "sesja " & i)
                File.SetLastWriteTimeUtc(conf, DateTime.UtcNow.AddMinutes(i))
            Next
            'folder bez conf.txt nie jest sesją
            Directory.CreateDirectory(Path.Combine(tempDir, "inny"))
            Dim lista = KonfiguracjaSesji.OstatnieFolderySesji(tempDir, 3)
            Assert.Equal({"sesja_4", "sesja_3", "sesja_2"}, lista.Select(Function(f) Path.GetFileName(f.TrimEnd("\"c))).ToArray())
            Assert.All(lista, Sub(f) Assert.EndsWith("\", f))
        Finally
            If Directory.Exists(tempDir) Then Directory.Delete(tempDir, True)
        End Try
    End Sub

    <Fact>
    Public Sub FolderSesjiDoWczytania_PoNowejSesjiNieWracaDoPoprzedniej()
        Dim download = Path.Combine(Path.GetTempPath(), "MapoTero_TestStartu_" & Guid.NewGuid().ToString("N"))
        Dim sesja = Path.Combine(download, "sesja_1")
        Directory.CreateDirectory(sesja)
        File.WriteAllText(Path.Combine(sesja, "conf.txt"), "sesja 1")
        Try
            Dim oczekiwana = sesja & "\"
            'zapamiętana sesja z conf.txt
            Assert.Equal(oczekiwana, KonfiguracjaSesji.FolderSesjiDoWczytania(sesja, download))
            'Nowa sesja zapamiętuje sam download (z ukośnikiem lub bez) - start bez sesji, a nie poprzednia sesja
            Assert.Equal("", KonfiguracjaSesji.FolderSesjiDoWczytania(download & "\", download))
            Assert.Equal("", KonfiguracjaSesji.FolderSesjiDoWczytania(download, download & "\"))
            'brak zapisu albo usunięty folder - najnowsza sesja z download
            Assert.Equal(oczekiwana, KonfiguracjaSesji.FolderSesjiDoWczytania("", download))
            Assert.Equal(oczekiwana, KonfiguracjaSesji.FolderSesjiDoWczytania(Path.Combine(download, "usunieta"), download))
            'sesja starszej wersji w samym download - wczytywana
            File.WriteAllText(Path.Combine(download, "conf.txt"), "stara")
            Assert.Equal(download & "\", KonfiguracjaSesji.FolderSesjiDoWczytania(download, download))
        Finally
            If Directory.Exists(download) Then Directory.Delete(download, True)
        End Try
    End Sub

    <Fact>
    Public Sub MapOzi_PolkulaZachodniaIPoludniowa_LiteryWS()
        Dim o As New ObrazGeoreferencyjny With {.Uklad = UkladWspolrzednych.Wgs84, .Zasieg = New Zasieg(-34.5, -58.5, -34.0, -58.0),
                                               .SzerokoscPx = 100, .WysokoscPx = 100, .NazwaPliku = "a.jpg", .SciezkaPliku = "C:\a.jpg"}
        Dim tresc = Georeferencja.MapOzi(o)
        Assert.Contains("Point01,xy,    0,    0,in, deg,  34, 0,S,  58, 30,W, grid,   ,           ,           ,S", tresc)
    End Sub


    <Fact>
    Public Sub PlikUstawien_ZnakKoncaWierszaWWartosciNiePrzesuwaPar()
        Dim u As New PlikUstawien()
        u.Ustaw("przedrostek", "ab" & vbCrLf & "cd")
        u.Ustaw("format", "png")
        Dim sciezka = Path.Combine(Path.GetTempPath(), "mt_ustawienia_" & Guid.NewGuid().ToString("N") & ".txt")
        Try
            u.Zapisz(sciezka, Encoding.UTF8)
            Dim w = PlikUstawien.Wczytaj(sciezka, Encoding.UTF8)
            Assert.Equal("ab  cd", w.Tekst("przedrostek", ""))
            Assert.Equal("png", w.Tekst("format", ""))
        Finally
            File.Delete(sciezka)
        End Try
    End Sub

    <Fact>
    Public Sub ZapisAtomowy_ZastepujePlikINieZostawiaPlikowTymczasowych()
        Dim folder = Path.Combine(Path.GetTempPath(), "mt_zapis_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Try
            Dim sciezka = Path.Combine(folder, "conf.txt")
            File.WriteAllText(sciezka, "stara treść, dłuższa niż nowa")
            Dim kodowanie = Encoding.GetEncoding(1250)
            ZapisAtomowy.Tekst(sciezka, "Łódź", kodowanie)
            Assert.Equal("Łódź", File.ReadAllText(sciezka, kodowanie))
            Assert.Equal(4, File.ReadAllBytes(sciezka).Length)
            Assert.Single(Directory.GetFiles(folder))
            'kodowanie z preambułą zachowuje znacznik BOM, jak dawniej File.WriteAllText
            ZapisAtomowy.Tekst(sciezka, "a", New UTF8Encoding(True))
            Assert.Equal(New Byte() {&HEF, &HBB, &HBF, AscW("a"c)}, File.ReadAllBytes(sciezka))
        Finally
            Directory.Delete(folder, True)
        End Try
    End Sub

    <Fact>
    Public Sub ZapisAtomowy_BlokadaPlikuZachowujeDaneIUsuwaPlikTymczasowy()
        Dim folder = Directory.CreateTempSubdirectory("MapoTero-zapis-").FullName
        Try
            Dim sciezka = Path.Combine(folder, "segment.png")
            File.WriteAllBytes(sciezka, {CByte(42)})
            Using blokada = File.Open(sciezka, FileMode.Open, FileAccess.Read, FileShare.None)
                Dim blad = Record.Exception(Sub() ZapisAtomowy.Bajty(sciezka, {CByte(11)}, zezwalajNaZapisBezposredni:=False))
                Assert.True(TypeOf blad Is IOException OrElse TypeOf blad Is UnauthorizedAccessException)
            End Using
            Assert.Equal({CByte(42)}, File.ReadAllBytes(sciezka))
            Assert.Equal(sciezka, Assert.Single(Directory.GetFiles(folder)))
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

    <Theory>
    <InlineData(-5, -10, 1, 0)>
    <InlineData(21, 10000000, 20, 300)>
    <InlineData(3, 5, 3, 5)>
    Public Sub WczytajUstawienia_OgraniczaLiczbeProbIPrzerwe(proby As Integer, przerwa As Integer, oczekiwaneProby As Integer, oczekiwanaPrzerwa As Integer)
        Dim plik = Path.GetTempFileName()
        Try
            Dim zapis As New PlikUstawien()
            zapis.Ustaw("iloscProbPobrania", proby)
            zapis.Ustaw("przerwaMiedzyProbami", przerwa)
            zapis.Zapisz(plik, Encoding.ASCII)
            Dim wczytane As New MapoTero.UstawieniaProgramu()
            wczytane.Wczytaj(plik)
            Assert.Equal(oczekiwaneProby, wczytane.IloscProbPobrania)
            Assert.Equal(oczekiwanaPrzerwa, wczytane.PrzerwaMiedzyProbami)
        Finally
            File.Delete(plik)
        End Try
    End Sub
End Class

Public Class GeoreferencjaTesty

    Private Shared Function Segment() As ObrazGeoreferencyjny
        Return New ObrazGeoreferencyjny With {
            .Uklad = UkladWspolrzednych.PL1992,
            .Zasieg = New Zasieg(500204.8, 600000, 500409.6, 600204.8),
            .SzerokoscPx = 2048, .WysokoscPx = 2048,
            .NazwaPliku = "_01_01.jpg", .SciezkaPliku = "C:\d\_01_01.jpg"}
    End Function

    <Fact>
    Public Sub WorldFileSrodekPiksela()
        Dim linie = Georeferencja.WorldFile(Segment()).Split({vbCrLf}, StringSplitOptions.None)
        Assert.Equal("0.1|0|0|-0.1|600000.05|500409.55", String.Join("|", linie))
    End Sub

    <Fact>
    Public Sub RozszerzeniaWorldFile()
        Assert.Equal("jpgw", Georeferencja.RozszerzenieWorldFile("jpg"))
        Assert.Equal("pngw", Georeferencja.RozszerzenieWorldFile(".png"))
        Assert.Equal("tifw", Georeferencja.RozszerzenieWorldFile("tiff"))
    End Sub

    <Fact>
    Public Sub PlikTab()
        Dim t = Georeferencja.Tab(Segment())
        Assert.Equal("!table" & vbCrLf & "!version 300" & vbCrLf & "!charset WindowsLatin2" & vbCrLf & "Definition Table" & vbCrLf &
                     "  File ""_01_01.jpg""" & vbCrLf & "  Type ""RASTER""" & vbCrLf &
                     "  (600000,500409.6) (0,0) Label ""Punkt 1""," & vbCrLf &
                     "  (600204.8,500409.6) (2048,0) Label ""Punkt 2""," & vbCrLf &
                     "  (600204.8,500204.8) (2048,2048) Label ""Punkt 3""," & vbCrLf &
                     "  (600000,500204.8) (0,2048) Label ""Punkt 4""" & vbCrLf &
                     "  CoordSys Earth Projection 8, 33, 7, 19, 0, 0.9993, 500000, -5300000" & vbCrLf, t)
    End Sub

    <Fact>
    Public Sub PlikMapOzi()
        Dim m = Georeferencja.MapOzi(Segment())
        Dim linie = m.Split({vbCrLf}, StringSplitOptions.None)
        Assert.Equal("OziExplorer Map Data File Version 2.2", linie(0))
        Assert.Equal("_01_01.jpg", linie(1))
        Assert.Equal("C:\d\_01_01.jpg", linie(2))
        Assert.Equal("Map Projection,Transverse Mercator,PolyCal,No,AutoCalOnly,No,BSBUseWPX,No", linie(8))
        Assert.StartsWith("Point01,xy,    0,    0,in, deg,  52, ", linie(9))
        Assert.StartsWith("Point03,xy, 2048, 2048,in, deg,  52, ", linie(11))
        'wiersz identyczny z zapisywanym przez dotychczasowe wersje programu
        Assert.Contains("Projection Setup,     0.000000000,    19.000000000,     0.999300000,       500000.00,     -5300000.00,,,,,", m)
        Assert.Contains("MM1B,     0.1" & vbCrLf, m)
        Assert.EndsWith("IWH,Map Image Width/Height,2048,2048", m)
    End Sub

    <Fact>
    Public Sub StopnieIMinuty()
        Assert.Equal("52, 30", Georeferencja.StopnieMinuty(52.5))
        Assert.Equal("21, 7.5", Georeferencja.StopnieMinuty(21.125))
        'półkula zachodnia / południowa - wartość bezwzględna (litera W/S w osobnym polu pliku .map)
        Assert.Equal("0, 30", Georeferencja.StopnieMinuty(-0.5))
        Assert.Equal("3, 7.5", Georeferencja.StopnieMinuty(-3.125))
    End Sub

    <Fact>
    Public Sub PlikGmiIPoints()
        Dim g = Georeferencja.Gmi(Segment()).Split({vbCrLf}, StringSplitOptions.None)
        Assert.Equal("Map Calibration data file v3.0", g(0))
        Assert.Equal("2048", g(2))
        Assert.StartsWith("0;0;20.", g(4))
        Assert.StartsWith("2048;2048;20.", g(6))
        Dim p = Georeferencja.Points(Segment()).Split({vbCrLf}, StringSplitOptions.None)
        Assert.Equal("mapX mapY pixelX pixelY", p(0))
        Assert.EndsWith(vbTab & "2048.000000000000000" & vbTab & "-2048.000000000000000", p(3))
    End Sub

    <Fact>
    Public Sub WldWStopniachZNaroznikow()
        'world file .wld w WGS84: niezerowy piksel, odtwarza narożniki obrazu (dawniej rozmiar piksela był zerowy)
        Dim o = Segment()
        Dim l = Georeferencja.Wld(o).Split({vbCrLf}, StringSplitOptions.None).
                Select(Function(t) Double.Parse(t, Globalization.CultureInfo.InvariantCulture)).ToArray()
        Assert.Equal(6, l.Length)
        Assert.True(l(0) > 0 AndAlso l(3) < 0)
        Dim n = o.NaroznikiWgs84()    'LG, PG, PD, LD
        Dim w As Double = o.SzerokoscPx, h As Double = o.WysokoscPx
        'prawy dolny narożnik obrazu z przekształcenia (środek piksela przesunięty o pół piksela)
        Dim lng As Double = l(4) + l(0) * (w - 0.5) + l(2) * (h - 0.5)
        Dim lat As Double = l(5) + l(1) * (w - 0.5) + l(3) * (h - 0.5)
        Assert.Equal(n(2).Dlugosc, lng, 6)
        Assert.Equal(n(2).Szerokosc, lat, 6)
    End Sub

    <Fact>
    Public Sub KmlDokladneNarozniki()
        'segment przy zachodniej granicy (14,45°E) - obrót ok. +3,6°
        Dim o As New ObrazGeoreferencyjny With {.Uklad = UkladWspolrzednych.PL1992, .Zasieg = New Zasieg(500000, 190000, 501000, 191000),
                                                .SzerokoscPx = 1000, .WysokoscPx = 1000, .NazwaPliku = "a & b.jpg"}
        Dim k = Georeferencja.Kml(o, "żółw")
        Dim x = XDocument.Parse(k)
        Dim kml As XNamespace = "http://www.opengis.net/kml/2.2"
        Dim gx As XNamespace = "http://www.google.com/kml/ext/2.2"
        Assert.Equal("a & b.jpg", x.Descendants(kml + "href").Single().Value)
        Dim wsp = x.Descendants(gx + "LatLonQuad").Single().Element(kml + "coordinates").Value.Split(" "c)
        'wzorzec: PROJ 9.8 - kolejność: lewy dolny, prawy dolny, prawy górny, lewy górny
        Dim wzorzec = {"14.4535742687,52.2783758241", "14.4681903515,52.2789387945", "14.4672737377,52.2879038691", "14.4526547234,52.2873407178"}
        For i = 0 To 3
            Dim a = wsp(i).Split(","c), b = wzorzec(i).Split(","c)
            Assert.InRange(Double.Parse(a(0), Globalization.CultureInfo.InvariantCulture) - Double.Parse(b(0), Globalization.CultureInfo.InvariantCulture), -0.00000002, 0.00000002)
            Assert.InRange(Double.Parse(a(1), Globalization.CultureInfo.InvariantCulture) - Double.Parse(b(1), Globalization.CultureInfo.InvariantCulture), -0.00000002, 0.00000002)
        Next
        Dim obrot = Double.Parse(x.Descendants(kml + "rotation").Single().Value, Globalization.CultureInfo.InvariantCulture)
        Assert.InRange(obrot, 3.5, 3.7)
    End Sub

    <Fact>
    Public Sub KmlObrotNaWschodzie()
        Dim o As New ObrazGeoreferencyjny With {.Uklad = UkladWspolrzednych.PL1992, .Zasieg = New Zasieg(500000, 800000, 501000, 801000),
                                                .SzerokoscPx = 1000, .WysokoscPx = 1000, .NazwaPliku = "a.jpg"}
        Dim x = XDocument.Parse(Georeferencja.Kml(o, "a"))
        Dim kml As XNamespace = "http://www.opengis.net/kml/2.2"
        Dim obrot = Double.Parse(x.Descendants(kml + "rotation").Single().Value, Globalization.CultureInfo.InvariantCulture)
        Assert.InRange(obrot, -3.6, -3.4)
    End Sub

End Class

Public Class PlikWarstwTesty

    <Fact>
    Public Sub OdczytPlikuWarstw()
        'format plików z katalogu "warstwy": adres (czasem w cudzysłowie), potem pary: nazwa warstwy, rozmiar piksela
        Dim p = PlikWarstw.ZTekstu("""http://s/wms?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers=""" & vbCrLf &
                                   "Raster_10_1942" & vbCrLf & "1" & vbCrLf & "Wydajność potencjalna >70" & vbCrLf & "2" & vbCrLf & "Bez piksela")
        Assert.Equal("http://s/wms?request=GetMap&version=1.3.0&CRS=EPSG:2180&layers=", p.Adres)
        Assert.Equal(3, p.Warstwy.Count)
        Assert.Equal("1", p.Warstwy(0).RozmiarPiksela)
        Assert.Equal("Wydajność potencjalna >70", p.Warstwy(1).Nazwa)
        Assert.Equal("", p.Warstwy(2).RozmiarPiksela)
        Assert.Same(p.Warstwy(1), p.Znajdz("Wydajność potencjalna >70"))
        Assert.Null(p.Znajdz("brak"))
    End Sub

    <Fact>
    Public Sub WszystkiePlikiWarstwProgramuSaCzytelne()
        'pliki z repozytorium: każdy ma adres http(s) i co najmniej jedną warstwę
        Text.Encoding.RegisterProvider(Text.CodePagesEncodingProvider.Instance)
        Dim folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "warstwy")
        Dim lista = File.ReadAllLines(Path.Combine(folder, "warstwy.txt"))
        Assert.NotEmpty(lista)
        For Each nazwa In lista
            If nazwa.Trim() = "" Then Continue For
            Dim p = PlikWarstw.Wczytaj(Path.Combine(folder, nazwa.Trim() & ".txt"))
            Assert.StartsWith("http", p.Adres)
            Assert.NotEmpty(p.Warstwy)
        Next
    End Sub

    <Fact>
    Public Sub FormatJson_ZapisIOdczytXyzBezBom()
        Dim p As New PlikWarstw With {
            .Typ = TypUslugiMapowej.Tms,
            .Adres = "https://{s}.tiles.example/{layer}/{z}/{x}/{-y}.png",
            .ZMin = 2,
            .ZMax = 17,
            .RozmiarKafla = 512,
            .Nakladka = True,
            .OdstepMs = 150,
            .MaksWatkow = 2,
            .Referer = "https://example.org/",
            .Atrybucja = "© Zażółć gęślą jaźń",
            .ZasiegGeo = New ProstokatGeo(55.0, 49.0, 24.5, 13.8)
        }
        p.Subdomeny.AddRange({"a", "b"})
        p.FormatObrazu = "image/jpeg"
        p.IgnorujSsl = True
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "hiking", .RozmiarPiksela = "1", .ZMax = 16, .Nakladka = True})
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "podklad", .RozmiarPiksela = "2", .Nakladka = False})

        Dim plik = Path.GetTempFileName()
        Try
            p.Zapisz(plik)
            'UTF-8 bez BOM (pierwszy bajt to '{')
            Dim bajty = File.ReadAllBytes(plik)
            Assert.Equal(AscW("{"c), CInt(bajty(0)))

            Dim odczytany = PlikWarstw.Wczytaj(plik)
            Assert.Equal(TypUslugiMapowej.Tms, odczytany.EfektywnyTyp)
            Assert.Equal({"a", "b"}, odczytany.Subdomeny)
            Assert.Equal(2, odczytany.ZMin)
            Assert.Equal(17, odczytany.ZMax)
            Assert.Equal(512, odczytany.RozmiarKafla)
            Assert.True(odczytany.Nakladka)
            Assert.Equal(150, odczytany.OdstepMs)
            Assert.Equal(2, odczytany.MaksWatkow)
            Assert.Equal("https://example.org/", odczytany.Referer)
            Assert.Equal("© Zażółć gęślą jaźń", odczytany.Atrybucja)
            Assert.Equal("image/jpeg", odczytany.FormatObrazu)
            Assert.True(odczytany.IgnorujSsl)
            Assert.True(odczytany.OpcjeKafli("hiking").IgnorujSsl)
            Assert.True(odczytany.ZasiegGeo.HasValue)
            Assert.Equal(16, odczytany.OpcjeKafli("hiking").ZMax)
            Assert.False(odczytany.OpcjeKafli("podklad").Nakladka)
        Finally
            If File.Exists(plik) Then File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub Lastsettings_WygladaNaUszkodzony()
        'format sprzed 3.12 (FileOpen/Write) - bez wpisu „format”
        Assert.False(PlikUstawien.WygladaNaUszkodzony("""folder segmentow""" & vbCrLf & """C:\Mapy\""" & vbCrLf & """chkgmi""" & vbCrLf & "#FALSE#" & vbCrLf))
        Assert.False(PlikUstawien.WygladaNaUszkodzony("folder segmentow" & vbCrLf & "C:\Mapy\" & vbCrLf & "format" & vbCrLf & "png" & vbCrLf))
        Assert.True(PlikUstawien.WygladaNaUszkodzony(""))
        Assert.True(PlikUstawien.WygladaNaUszkodzony("format" & vbCrLf & "png"))
        Assert.True(PlikUstawien.WygladaNaUszkodzony("folder segmentow" & ChrW(0) & ChrW(1) & "xyz"))
    End Sub

End Class
