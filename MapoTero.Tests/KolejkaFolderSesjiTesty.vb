'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.IO
Imports System.Linq
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Folder sesji zapełniany przez kolejkę (conf.txt, geometria obszaru, ochrona przed segmentami innej mapy),
''' stopnie mapy wieloskalowej oraz obszary i style serii map.
''' </summary>
Public Class KolejkaFolderSesjiTesty

    Private Shared Function NowyFolder() As String
        Dim sciezka = Path.Combine(Path.GetTempPath(), "MapoTero_KolejkaFolder_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(sciezka)
        Return sciezka
    End Function

    Private Shared Sub UsunFolder(sciezka As String)
        SQLiteConnection.ClearAllPools()
        Try
            If Directory.Exists(sciezka) Then Directory.Delete(sciezka, recursive:=True)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
    End Sub

    Private Shared Function Zadanie(folderSesji As String) As DefinicjaZadaniaKolejki
        Dim z As New DefinicjaZadaniaKolejki With {
            .Nazwa = "Test", .RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty, .FolderSesji = folderSesji,
            .Obszar = New ParametryObszaruKolejki With {
                .KodEpsg = 2180, .XDol = 487000, .XGora = 488000, .YLewy = 637000, .YPrawy = 638000,
                .PikselMetry = 1.0, .BokSegmentuPiksele = 100, .NumeracjaTekst = "y_x"}
        }
        z.Pobieranie.FormatObrazu = "png"
        z.Pobieranie.Prefiks = "k_"
        z.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "orto", .Adres = "https://example.invalid/wms"})
        z.Warstwy.Add(New WarstwaZadaniaKolejki With {
            .Zbior = "Rzezba", .Nazwa = "cien", .Adres = "https://example.invalid/nmt", .Krycie = 40, .TrybMieszania = "Mnozenie"})
        Return z
    End Function

    Private Shared Function Geo(x As Double, y As Double) As PunktGeo
        Return UkladWspolrzednych.PL1992.DoWgs84(New PunktXY(x, y))
    End Function

    Private Shared Function ObszarKorytarza() As ObszarPobierania
        Dim k As New Korytarz With {.Nazwa = "Trasa", .SzerokoscMetry = 50}
        k.DodajLinie(New List(Of PunktGeo) From {Geo(487050, 637050), Geo(487050, 637950)})
        Return ObszarPobierania.ZKorytarza(k)
    End Function

    Private Shared Function Wczytaj(folder As String) As KonfiguracjaSesji
        Return KonfiguracjaSesji.Wczytaj(Path.Combine(folder, "conf.txt"), NarzedziaTekstu.KodowanieSystemowe())
    End Function

    <Fact>
    Public Sub PrzygotujFolderSesji_ZapisujeConfKtoryPozwalaWznowicTeSamaSesje()
        Dim folder = NowyFolder()
        Try
            Dim z = Zadanie(folder)
            Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(z))
            Dim conf = Wczytaj(folder)
            Assert.Equal({"orto", "cien"}, conf.WybraneWarstwy())
            Assert.Equal({100, 40}, conf.KryciaWarstw())
            Assert.Equal({TrybMieszania.Zwykly, TrybMieszania.Mnozenie}, conf.TrybyMieszaniaWarstwLista())
            Assert.Equal("https://example.invalid/wms", conf.AdresSerwera)
            Assert.Equal(100L, conf.SiatkaSesji().LiczbaSegmentow)

            File.WriteAllText(Path.Combine(folder, "k_01_01.png"), "x")
            Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(z))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub PrzygotujFolderSesji_InnaMapaWFolderze_ZwracaKonfliktINieZmieniaConf()
        Dim folder = NowyFolder()
        Try
            Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(Zadanie(folder)))
            Dim przed = File.ReadAllBytes(Path.Combine(folder, "conf.txt"))

            Dim inneWarstwy = Zadanie(folder)
            inneWarstwy.Warstwy.RemoveAt(1)
            Assert.Contains("innej mapy", PrzygotowanieZadania.PrzygotujFolderSesji(inneWarstwy))
            Dim innyObszar = Zadanie(folder)
            innyObszar.Obszar.XDol += 5000
            innyObszar.Obszar.XGora += 5000
            Assert.Contains("innej mapy", PrzygotowanieZadania.PrzygotujFolderSesji(innyObszar))

            Assert.Equal(przed, File.ReadAllBytes(Path.Combine(folder, "conf.txt")))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub PrzygotujFolderSesji_SegmentyBezConf_ZwracaKonflikt()
        Dim folder = NowyFolder()
        Try
            File.WriteAllText(Path.Combine(folder, "k_01_01.png"), "x")
            Assert.Contains("bez pliku conf.txt", PrzygotowanieZadania.PrzygotujFolderSesji(Zadanie(folder)))
            Assert.False(File.Exists(Path.Combine(folder, "conf.txt")))
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub Korytarz_WZadaniuKolejki_OgraniczaSegmentyITrafiaDoFolderuSesji()
        Dim folder = NowyFolder()
        Try
            Dim z = Zadanie(folder)
            z.Obszar.GeometriaObszaru = GeometriaSesji.DoJson(ObszarKorytarza())
            Dim pobieranie = PrzygotowanieZadania.UtworzZadaniePobierania(z)
            Assert.NotNull(pobieranie.PominSegment)
            Assert.InRange(pobieranie.PlanObszaru.LiczbaWybranychSegmentow, 9L, 30L)

            Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(z))
            Assert.True(File.Exists(Path.Combine(folder, Korytarz.NazwaPliku)))
            Dim conf = Wczytaj(folder)
            Assert.Equal(StatusWeryfikacjiObszaru.Zgodny,
                         GeometriaSesji.WeryfikujSesje(folder, conf, conf.SiatkaSesji(), UkladWspolrzednych.PL1992).Status)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub Kolo_WZadaniuKolejki_ZapisujeObszarJson()
        Dim folder = NowyFolder()
        Try
            Dim z = Zadanie(folder)
            z.Obszar.GeometriaObszaru = GeometriaSesji.DoJson(ObszarPobierania.ZKola(Geo(487500, 637500), 150))
            Assert.Equal("", PrzygotowanieZadania.PrzygotujFolderSesji(z))
            Dim conf = Wczytaj(folder)
            Assert.Equal(GeometriaSesji.NazwaPlikuObszaru, conf.WymaganaGeometria)
            Assert.Equal(StatusWeryfikacjiObszaru.Zgodny,
                         GeometriaSesji.WeryfikujSesje(folder, conf, conf.SiatkaSesji(), UkladWspolrzednych.PL1992).Status)
        Finally
            UsunFolder(folder)
        End Try
    End Sub

    <Fact>
    Public Sub UszkodzonyLubObcyObrys_ZglaszaBladZamiastPobieracProstokat()
        Dim z = Zadanie("D:\Sesje\X")
        z.Obszar.GeometriaObszaru = "{ uszkodzone"
        Assert.Throws(Of InvalidDataException)(Sub() PrzygotowanieZadania.UtworzZadaniePobierania(z))
        z.Obszar.GeometriaObszaru = GeometriaSesji.DoJson(ObszarPobierania.ZKola(Geo(600000, 500000), 100))
        Assert.Throws(Of InvalidDataException)(Sub() PrzygotowanieZadania.UtworzZadaniePobierania(z))
    End Sub

    <Fact>
    Public Async Function WykonawcaKolejki_MapaWieloskalowa_PobieraKazdyStopienDoJegoFolderu() As Task
        Dim folder = NowyFolder()
        Try
            Dim s1 = Path.Combine(folder, "s1"), s2 = Path.Combine(folder, "s2")
            Dim z = Zadanie(s1)
            z.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
            z.Eksport.TrybWykonania = RodzajWykonaniaEksportu.KompilacjaMbtiles
            z.Eksport.PlikDocelowy = Path.Combine(folder, "wynik", "mapa.mbtiles")
            z.StopnieSkali.Add(New StopienSkaliKolejki With {.NazwaStopnia = "A", .FolderSesji = s1, .PikselMetry = 1.0, .PoziomMin = 14, .PoziomMax = 15})
            Dim drugi As New StopienSkaliKolejki With {.NazwaStopnia = "B", .FolderSesji = s2, .PikselMetry = 5.0, .PoziomMin = 12, .PoziomMax = 13}
            drugi.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Topo", .Nazwa = "topo", .Adres = "https://example.invalid/topo"})
            z.StopnieSkali.Add(drugi)

            Dim magazyn As New MagazynKolejki(MagazynKolejki.DomyslnaSciezka(folder))
            magazyn.Dodaj(z)
            Dim pobrane As New List(Of DefinicjaZadaniaKolejki)
            Dim wykonawca As New WykonawcaKolejki(
                magazyn,
                wykonajEksport:=Function(def, postep, ct) Array.Empty(Of String)(),
                wykonajPobieranie:=Function(def, postep, ct)
                                       pobrane.Add(def)
                                       Dim s = PrzygotowanieZadania.UtworzSiatke(def.Obszar)
                                       For w = 1 To s.LiczbaWierszy
                                           For k = 1 To s.LiczbaKolumn
                                               Dim nazwa = s.NazwaSegmentu("k_", Siatka.StylZTekstu(def.Obszar.NumeracjaTekst), w, k)
                                               File.WriteAllText(Path.Combine(def.FolderSesji, nazwa & ".png"), "x")
                                           Next
                                       Next
                                       Return Task.FromResult(New WynikPobierania With {.Wszystkie = 1})
                                   End Function)
            Await wykonawca.UruchomAsync()

            Assert.Equal({s1, s2}, pobrane.Select(Function(p) p.FolderSesji))
            Assert.Equal({1.0, 5.0}, pobrane.Select(Function(p) p.Obszar.PikselMetry))
            Assert.Equal("topo", pobrane(1).Warstwy.Single().Nazwa)
            Assert.Equal({"topo"}, Wczytaj(s2).WybraneWarstwy())
            Assert.Equal(2, Wczytaj(s1).LiczbaWarstw)
        Finally
            UsunFolder(folder)
        End Try
    End Function

    <Fact>
    Public Sub ObszarZapisany_NieDziedziczyObrysuBiezacejMapy()
        Dim biezacy = Zadanie("D:\Sesje\X").Obszar
        biezacy.GeometriaObszaru = GeometriaSesji.DoJson(ObszarPobierania.ZKola(Geo(487500, 637500), 150))
        biezacy.IdentyfikatorPlanu = "abc"
        Dim wynik = PlanSeriiMap.ObszarZapisany(biezacy, New ZapisanyObszar With {
            .Nazwa = "Inne miejsce", .Epsg = 2180, .Zasieg = New Zasieg(500000, 400000, 501000, 401000)})
        Assert.Equal("", wynik.GeometriaObszaru)
        Assert.Equal("", wynik.IdentyfikatorPlanu)
        Assert.Equal(500000.0, wynik.XDol)
        Assert.Equal(401000.0, wynik.YPrawy)
        Assert.NotEqual("", biezacy.GeometriaObszaru)
    End Sub

    <Fact>
    Public Sub WarstwySzablonu_BioraAdresZeZbioruMapAlboPomijajaStyl()
        Dim szablon As New SzablonMapy With {.Nazwa = "Styl"}
        szablon.Warstwy.Add(New WarstwaSzablonu With {.Zbior = "Orto", .Warstwa = "orto", .Krycie = 70, .TrybMieszania = TrybMieszania.Mnozenie})
        Dim plik As New PlikWarstw With {.Adres = "https://example.invalid/wmts", .FormatObrazu = "jpeg", .ZMax = 18}

        Dim warstwy = PlanSeriiMap.WarstwySzablonu(szablon, Function(zbior) If(zbior = "Orto", plik, Nothing))
        Dim w = warstwy.Single()
        Assert.Equal("https://example.invalid/wmts", w.Adres)
        Assert.Equal(18, w.ZMax)
        Assert.Equal(70, w.Krycie)
        Assert.Equal("Mnozenie", w.TrybMieszania)

        Assert.Null(PlanSeriiMap.WarstwySzablonu(szablon, Function(zbior) Nothing))
    End Sub

    <Fact>
    Public Sub Walidacja_WarstwaBezAdresuSerwera_JestBledem()
        Dim z = Zadanie("D:\Sesje\X")
        Assert.True(WalidacjaZadaniaKolejki.Waliduj(z, tylkoWydaniePierwsze:=False).CzyPoprawne)
        z.Warstwy(0).Adres = ""
        Assert.Contains(WalidacjaZadaniaKolejki.Waliduj(z, tylkoWydaniePierwsze:=False).Bledy, Function(b) b.Contains("adresu serwera"))
    End Sub

End Class
