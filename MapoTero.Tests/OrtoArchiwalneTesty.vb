'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Linq
Imports System.Net
Imports System.Net.Http
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core
Imports Xunit

Public Class OrtoArchiwalneTesty

    <Fact>
    Public Sub ParsujWarstwyCapabilities_WyciagaISortujeRoczniki()
        Dim xml =
            "<?xml version='1.0' encoding='UTF-8'?>" &
            "<wfs:WFS_Capabilities version='2.0.0' xmlns:wfs='http://www.opengis.net/wfs/2.0'>" &
            "  <wfs:FeatureTypeList>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy2001</wfs:Name></wfs:FeatureType>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy2025</wfs:Name></wfs:FeatureType>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy1979</wfs:Name></wfs:FeatureType>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy2001</wfs:Name></wfs:FeatureType>" &
            "    <wfs:FeatureType><wfs:Name>gugik:InnaWarstwa</wfs:Name></wfs:FeatureType>" &
            "  </wfs:FeatureTypeList>" &
            "</wfs:WFS_Capabilities>"

        Dim warstwy = OrtoArchiwalne.ParsujWarstwyCapabilities(xml)
        Assert.Equal({"gugik:SkorowidzOrtofomapy2025", "gugik:SkorowidzOrtofomapy2001", "gugik:SkorowidzOrtofomapy1979"}, warstwy)
    End Sub

    <Theory>
    <InlineData("https://geoportal.gov.pl/plik.tif?nr=1", True)>
    <InlineData("http://geoportal.gov.pl/plik.tif", True)>
    <InlineData("file:///C:/plik.tif", False)>
    <InlineData("C:\plik.tif", False)>
    <InlineData("ftp://geoportal.gov.pl/plik.tif", False)>
    <InlineData("//geoportal.gov.pl/plik.tif", False)>
    <InlineData("https:///plik.tif", False)>
    <InlineData("", False)>
    Public Sub LinkDoGeotiff_WymagaPelnegoAdresuHttp(adres As String, poprawny As Boolean)
        Assert.Equal(poprawny, OrtoArchiwalne.CzyBezpiecznyUrlHttp(adres))
    End Sub

    <Fact>
    Public Sub BudujZapytanieWfs_UzywaPoprawnejKolejnosciOsiEpsg2180()
        Dim z As New Zasieg(486000, 636000, 487000, 637000)
        Dim url = OrtoArchiwalne.BudujZapytanieWfs({"gugik:SkorowidzOrtofomapy2020", "gugik:SkorowidzOrtofomapy2001"}, z)

        Assert.Contains("SERVICE=WFS&VERSION=2.0.0&REQUEST=GetFeature", url)
        Assert.Contains("TYPENAMES=gugik%3ASkorowidzOrtofomapy2020,gugik%3ASkorowidzOrtofomapy2001", url)
        Assert.Contains("BBOX=486000,636000,487000,637000,urn:ogc:def:crs:EPSG::2180", url)
    End Sub

    <Fact>
    Public Sub ParsujOdpowiedzWfs_ZagniezdzoneFeatureCollectionIPola()
        Dim xml =
            "<?xml version='1.0' encoding='UTF-8'?>" &
            "<wfs:FeatureCollection xmlns:wfs='http://www.opengis.net/wfs/2.0' xmlns:gml='http://www.opengis.net/gml/3.2' xmlns:gugik='http://www.gugik.gov.pl'>" &
            "  <wfs:member>" &
            "    <wfs:FeatureCollection>" &
            "      <wfs:member>" &
            "        <gugik:SkorowidzOrtofomapy2001 gml:id='SkorowidzOrtofomapy2001.1'>" &
            "          <gugik:msGeometry>" &
            "            <gml:Polygon><gml:exterior><gml:LinearRing><gml:posList>486000 636000 487000 636000 487000 637000 486000 637000 486000 636000</gml:posList></gml:LinearRing></gml:exterior></gml:Polygon>" &
            "          </gugik:msGeometry>" &
            "          <gugik:godlo>N-34-139-A-c-1</gugik:godlo>" &
            "          <gugik:akt_rok>2001</gugik:akt_rok>" &
            "          <gugik:piksel>0.75</gugik:piksel>" &
            "          <gugik:kolor>RGB</gugik:kolor>" &
            "          <gugik:zrodlo_danych>Zdj. analogowe</gugik:zrodlo_danych>" &
            "          <gugik:uklad_xy>PL-1992</gugik:uklad_xy>" &
            "          <gugik:czy_ark_wypelniony>TAK</gugik:czy_ark_wypelniony>" &
            "          <gugik:url_do_pobrania>https://opendata.geoportal.gov.pl/ortofotomapa/23/ark.tif</gugik:url_do_pobrania>" &
            "          <gugik:wlk_pliku_mb>134,5</gugik:wlk_pliku_mb>" &
            "        </gugik:SkorowidzOrtofomapy2001>" &
            "      </wfs:member>" &
            "    </wfs:FeatureCollection>" &
            "  </wfs:member>" &
            "  <wfs:member>" &
            "    <gugik:SkorowidzOrtofomapy1982 gml:id='SkorowidzOrtofomapy1982.2'>" &
            "      <gml:boundedBy><gml:Envelope><gml:lowerCorner>486000 636000</gml:lowerCorner><gml:upperCorner>486500 636500</gml:upperCorner></gml:Envelope></gml:boundedBy>" &
            "      <gugik:godlo>M-34-1-A</gugik:godlo>" &
            "      <gugik:akt_data>1982-06-15</gugik:akt_data>" &
            "      <gugik:piksel>1.0</gugik:piksel>" &
            "      <gugik:kolor>CZ-B</gugik:kolor>" &
            "    </gugik:SkorowidzOrtofomapy1982>" &
            "  </wfs:member>" &
            "</wfs:FeatureCollection>"

        Dim arkusze = OrtoArchiwalne.ParsujOdpowiedzWfs(xml)
        Assert.Equal(2, arkusze.Count)

        Assert.Equal(2001, arkusze(0).Rok)
        Assert.Equal("N-34-139-A-c-1", arkusze(0).Godlo)
        Assert.Equal(0.75, arkusze(0).PikselMetry, 3)
        Assert.Equal("RGB", arkusze(0).Kolor)
        Assert.Equal(134.5, arkusze(0).WielkoscPlikuMb, 1)
        Assert.Equal(5, arkusze(0).Obrys1992.Count)

        Assert.Equal(1982, arkusze(1).Rok)
        Assert.Equal("15.06.1982", arkusze(1).DataAktualnosci)
        Assert.Equal("B/W", arkusze(1).Kolor)
        Assert.Equal(486500, arkusze(1).Zasieg1992.XGora, 1)
    End Sub

    <Fact>
    Public Sub ObliczPokrycieProcent_PelneCzescioweBrakINakladajaceSieArkusze()
        Dim obszar As New Zasieg(486000, 636000, 487000, 637000)

        Dim pelny = UtworzArkusz(2020, 0.25, "RGB", 485500, 635500, 487500, 637500)
        Assert.Equal(100, OrtoArchiwalne.ObliczPokrycieProcent({pelny}, obszar))

        Dim lewaPolowa = UtworzArkusz(2020, 0.25, "RGB", 486000, 636000, 487000, 636500)
        Assert.Equal(50, OrtoArchiwalne.ObliczPokrycieProcent({lewaPolowa}, obszar))

        Dim nakladka = UtworzArkusz(2020, 0.25, "RGB", 486000, 636250, 487000, 636500)
        Assert.Equal(50, OrtoArchiwalne.ObliczPokrycieProcent({lewaPolowa, nakladka}, obszar))

        Dim obok = UtworzArkusz(2020, 0.25, "RGB", 488000, 638000, 489000, 639000)
        Assert.Equal(0, OrtoArchiwalne.ObliczPokrycieProcent({obok}, obszar))
    End Sub

    <Fact>
    Public Sub ParsujOdpowiedzWfs_OtworNieZakrywaInnejCzesciArkusza()
        Dim xml = "<FeatureCollection xmlns:gml='http://www.opengis.net/gml/3.2'><member><SkorowidzOrtofomapy2001>" &
            "<akt_rok>2001</akt_rok><piksel>0.75</piksel><gml:MultiSurface><gml:surfaceMember><gml:Polygon>" &
            "<gml:exterior><gml:LinearRing><gml:posList>486000 636000 487000 636000 487000 637000 486000 637000 486000 636000</gml:posList></gml:LinearRing></gml:exterior>" &
            "<gml:interior><gml:LinearRing><gml:posList>486200 636200 486800 636200 486800 636800 486200 636800 486200 636200</gml:posList></gml:LinearRing></gml:interior>" &
            "</gml:Polygon></gml:surfaceMember><gml:surfaceMember><gml:Polygon>" &
            "<gml:exterior><gml:LinearRing><gml:posList>486400 636400 486600 636400 486600 636600 486400 636600 486400 636400</gml:posList></gml:LinearRing></gml:exterior>" &
            "</gml:Polygon></gml:surfaceMember></gml:MultiSurface></SkorowidzOrtofomapy2001></member></FeatureCollection>"
        Dim arkusze = OrtoArchiwalne.ParsujOdpowiedzWfs(xml)
        Assert.Single(Assert.Single(arkusze).DodatkoweObrysy1992)
        Assert.Equal(0, OrtoArchiwalne.ObliczPokrycieProcent(arkusze, New Zasieg(486250, 636250, 486350, 636350)))
        Assert.Equal(100, OrtoArchiwalne.ObliczPokrycieProcent(arkusze, New Zasieg(486425, 636425, 486575, 636575)))
    End Sub

    <Fact>
    Public Sub GrupujWarianty_RozdzielaRozdzielczosciKoloryIDobieraUslugeWms()
        Dim obszar As New Zasieg(486000, 636000, 487000, 637000)
        Dim arkusze = New List(Of ArkuszOrtoArchiwalnej) From {
            UtworzArkusz(2022, 0.05, "RGB", 486000, 636000, 487000, 636500),
            UtworzArkusz(2022, 0.25, "RGB", 486000, 636000, 487000, 637000),
            UtworzArkusz(2022, 0.25, "CIR", 486000, 636000, 487000, 637000),
            UtworzArkusz(1987, 1.0, "B/W", 486000, 636000, 487000, 637000),
            UtworzArkusz(2012, 0.1, "RGB", 486000, 636000, 487000, 637000),
            UtworzArkusz(2007, 0.5, "RGB", 486000, 636000, 487000, 637000)
        }

        Dim warianty = OrtoArchiwalne.GrupujWarianty(arkusze, obszar)
        Assert.Equal(6, warianty.Count)

        Dim w2022Hr = warianty.Single(Function(v) v.Rok = 2022 AndAlso Math.Abs(v.PikselMetry - 0.05) < 0.001)
        Assert.True(w2022Hr.ObslugiwaneWms)
        Assert.True(w2022Hr.WysokaRozdzielczoscWms)
        Assert.Equal(50, w2022Hr.PokrycieProcent)

        Dim w2022Std = warianty.Single(Function(v) v.Rok = 2022 AndAlso v.Kolor = "RGB" AndAlso Math.Abs(v.PikselMetry - 0.25) < 0.001)
        Assert.True(w2022Std.ObslugiwaneWms)
        Assert.False(w2022Std.WysokaRozdzielczoscWms)
        Assert.Equal(100, w2022Std.PokrycieProcent)

        Dim w2022Cir = warianty.Single(Function(v) v.Rok = 2022 AndAlso v.Kolor = "CIR")
        Assert.False(w2022Cir.ObslugiwaneWms)

        Dim w1987 = warianty.Single(Function(v) v.Rok = 1987)
        Assert.False(w1987.ObslugiwaneWms)
        Assert.Equal("Tylko GeoTIFF (sprzed 1995)", w1987.OpisDostepnosci)
    End Sub

    <Fact>
    Public Sub UtworzWarstwe_BudujePoprawneZapytanieGetMapZParametremTime()
        Dim obszar As New Zasieg(486000, 636000, 487000, 637000)
        Dim w2007 = New WariantOrtoArchiwalnej With {
            .Rok = 2007, .PikselMetry = 0.5, .Kolor = "RGB", .ObslugiwaneWms = True,
            .WysokaRozdzielczoscWms = False, .ParametrTime = "2007-12-31"
        }
        Dim w2020 = New WariantOrtoArchiwalnej With {
            .Rok = 2020, .PikselMetry = 0.05, .Kolor = "RGB", .ObslugiwaneWms = True,
            .WysokaRozdzielczoscWms = True, .ParametrTime = "2020-12-31"
        }

        Dim warstwa2007 = OrtoArchiwalne.UtworzWarstwe(w2007)
        Dim warstwa2020 = OrtoArchiwalne.UtworzWarstwe(w2020)

        Assert.Equal(OrtoArchiwalne.DomyslnyMaksSegmentTime, warstwa2007.MaksRozmiarSegmentu)
        Assert.Equal("Raster", warstwa2007.Nazwa)
        Assert.Equal("Image", warstwa2020.Nazwa)

        Dim url2007 = Wms.ZapytanieGetMap(warstwa2007.Adres, {warstwa2007.Nazwa}, UkladWspolrzednych.PL1992, obszar, "jpeg", 512, 512, False, False)
        Dim url2020 = Wms.ZapytanieGetMap(warstwa2020.Adres, {warstwa2020.Nazwa}, UkladWspolrzednych.PL1992, obszar, "jpeg", 512, 512, False, False)

        Assert.Contains("TIME=2007-12-31", url2007)
        Assert.Contains("layers=Raster", url2007)
        Assert.Contains("TIME=2020-12-31", url2020)
        Assert.Contains("layers=Image", url2020)

        Dim zestaw As New ZestawWarstw()
        zestaw.Dodaj(warstwa2007.Nazwa, 100, warstwa2007.Adres, warstwa2007.Zbior, warstwa2007.ZalecanyPiksel, warstwa2007.TypZrodla, maksRozmiarSegmentu:=warstwa2007.MaksRozmiarSegmentu)
        zestaw.Dodaj(warstwa2020.Nazwa, 50, warstwa2020.Adres, warstwa2020.Zbior, warstwa2020.ZalecanyPiksel, warstwa2020.TypZrodla, maksRozmiarSegmentu:=warstwa2020.MaksRozmiarSegmentu)
        Dim grupy = zestaw.GrupyZapytan()
        Assert.Equal(2, grupy.Count)
    End Sub

    <Fact>
    Public Sub RozpoznawanieMetadanychZAdresuIZbioru_DzialaPoWczytaniuConf()
        Dim adrStd = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/StandardResolutionTime?request=GetMap&version=1.3.0&CRS=EPSG:2180&TIME=2007-12-31&layers="
        Dim adrHr = "https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolutionTime?request=GetMap&version=1.3.0&CRS=EPSG:2180&TIME=2020-12-31&layers="

        Assert.True(OrtoArchiwalne.CzyAdresArchiwalny(adrStd))
        Assert.True(OrtoArchiwalne.CzyAdresArchiwalny(adrHr))
        Assert.False(OrtoArchiwalne.CzyAdresArchiwalny("https://mapy.geoportal.gov.pl/wss/service/PZGIK/ORTO/WMS/HighResolution?layers="))

        Assert.Equal("Ortofotomapa archiwalna 2007 (0,5 m)", OrtoArchiwalne.NazwaWyswietlana(adrStd, "Raster", "Orto_Hist_2007_0.5m"))
        Assert.Equal("Geoportal – archiwum", OrtoArchiwalne.ZrodloWyswietlane(adrStd))
        Assert.Equal("Orto_2007", OrtoArchiwalne.Identyfikator(adrStd, "Orto_Hist_2007_0.5m"))
        Assert.Equal("Orto_HR_2020", OrtoArchiwalne.Identyfikator(adrHr, "Orto_Hist_HR_2020_0.05m"))
        Assert.Equal(0.5, OrtoArchiwalne.ZalecanyPikselZMetadanych(adrStd, "Orto_Hist_2007_0.5m"), 3)
        Assert.Equal(0.05, OrtoArchiwalne.ZalecanyPikselZMetadanych(adrHr, "Orto_Hist_HR_2020_0.05m"), 3)

        Assert.True(OrtoArchiwalne.ObslugujeUklad(adrHr, UkladWspolrzednych.PL1992))
        Assert.True(OrtoArchiwalne.ObslugujeUklad(adrHr, UkladWspolrzednych.Wgs84))
        Assert.False(OrtoArchiwalne.ObslugujeUklad(adrHr, UkladWspolrzednych.PL2000Strefa7))
        Assert.False(OrtoArchiwalne.ObslugujeUklad(adrHr, UkladWspolrzednych.Utm34N))

        Assert.True(OrtoArchiwalne.ObslugujeUklad(adrStd, UkladWspolrzednych.PL2000Strefa7))
        Assert.False(OrtoArchiwalne.ObslugujeUklad(adrStd, UkladWspolrzednych.Utm34N))
    End Sub

    <Fact>
    Public Sub ParsujDateZGetFeatureInfo_OdczytujeAktualnosc()
        Dim odp = "@Raster objectid;name;minps;maxps;lowps;highps;category;centerx;centery;zorder;shape;RASTER;idorto;aktualnosc;rozdz;projekt;kolor; 1012369;N-34-138-B-d-2-4;0;65;0,25;2;1;635515;485487;200724004;Polygon;Null;944399;24.07.2020;0,25;LPIS2020;RGB;"
        Assert.Equal("24.07.2020", OrtoArchiwalne.ParsujDateZGetFeatureInfo(odp))
        Assert.Equal("", OrtoArchiwalne.ParsujDateZGetFeatureInfo("@Image Red;Green;Blue; 181;181;183;"))
    End Sub

    <Fact>
    Public Sub OgraniczZasiegDoBadania_PrzycinaZbytDuzyObszar()
        Dim maly = New Zasieg(486000, 636000, 487000, 637000)
        Dim w1 = OrtoArchiwalne.OgraniczZasiegDoBadania(maly)
        Assert.False(w1.CzyPrzyciety)
        Assert.Equal(1000.0, w1.Zasieg.Szerokosc, 1)

        Dim duzy = New Zasieg(450000, 600000, 500000, 650000)
        Dim w2 = OrtoArchiwalne.OgraniczZasiegDoBadania(duzy)
        Assert.True(w2.CzyPrzyciety)
        Assert.Equal(OrtoArchiwalne.MaksBokBadaniaMetry, w2.Zasieg.Szerokosc, 1)
        Assert.Equal(OrtoArchiwalne.MaksBokBadaniaMetry, w2.Zasieg.Wysokosc, 1)
        Assert.Equal(duzy.Srodek.X, w2.Zasieg.Srodek.X, 1)
        Assert.Equal(duzy.Srodek.Y, w2.Zasieg.Srodek.Y, 1)
    End Sub

    <Fact>
    Public Sub OgraniczZasiegWidokuBezZaznaczenia_PrzycinaDo3KmWokolSrodka()
        Dim maly = New Zasieg(486000, 636000, 487500, 637500)
        Dim w1 = OrtoArchiwalne.OgraniczZasiegWidokuBezZaznaczenia(maly)
        Assert.False(w1.CzyPrzyciety)
        Assert.Equal(1500.0, w1.Zasieg.Szerokosc, 1)

        Dim duzy = New Zasieg(480000, 630000, 492000, 642000)
        Dim w2 = OrtoArchiwalne.OgraniczZasiegWidokuBezZaznaczenia(duzy)
        Assert.True(w2.CzyPrzyciety)
        Assert.Equal(OrtoArchiwalne.MaksBokWidokuBezZaznaczeniaMetry, w2.Zasieg.Szerokosc, 1)
        Assert.Equal(OrtoArchiwalne.MaksBokWidokuBezZaznaczeniaMetry, w2.Zasieg.Wysokosc, 1)
        Assert.Equal(duzy.Srodek.X, w2.Zasieg.Srodek.X, 1)
        Assert.Equal(duzy.Srodek.Y, w2.Zasieg.Srodek.Y, 1)
    End Sub

    <Fact>
    Public Sub ObliczPikselPodgladu_StaleSkaleNiezalezneOdWariantuICalyObszarZMarginesem()
        Dim obszar = New Zasieg(486000, 636000, 487000, 636800)
        Assert.Equal(1.0, OrtoArchiwalne.ObliczPikselPodgladu(TrybZakresuPodgladu.Metry300, obszar, 0.05, 300), 4)
        Assert.Equal(0.5, OrtoArchiwalne.ObliczPikselPodgladu(TrybZakresuPodgladu.Metry150, obszar, 0.75, 300), 4)
        Assert.Equal(0.25, OrtoArchiwalne.ObliczPikselPodgladu(TrybZakresuPodgladu.Metry75, obszar, 0.05, 300), 4)
        Assert.Equal(0.05, OrtoArchiwalne.ObliczPikselPodgladu(TrybZakresuPodgladu.Natywny, obszar, 0.05, 300), 4)
        ' Cały obszar: max(1000, 800) * 1.05 / 300 = 3.5 m/px
        Assert.Equal(3.5, OrtoArchiwalne.ObliczPikselPodgladu(TrybZakresuPodgladu.CalyObszar, obszar, 0.25, 300), 4)
    End Sub

    <Fact>
    Public Sub PrzesunPunktPodgladu_ZachowujeKierunkiOsiIZoom()
        Dim start = New PunktXY(486500, 636500)
        ' Przeciągnięcie w prawo (+40 px) i w dół (+20 px) przy 0.5 m/px i zoom 2.0 (0.25 m/px ekranu)
        ' odsłania zachód (Y mniejsze o 10 m) i północ (X większe o 5 m)
        Dim przesuniety = OrtoArchiwalne.PrzesunPunktPodgladu(start, 40, 20, 0.5, 2.0)
        Assert.Equal(486505.0, przesuniety.X, 3)
        Assert.Equal(636490.0, przesuniety.Y, 3)
    End Sub

    <Fact>
    Public Sub DomyslnyTrybPodgladu_CalyObszarDlaMalegoObszaruIMetry150DlaWiekszego()
        Assert.Equal(TrybZakresuPodgladu.CalyObszar, OrtoArchiwalne.DomyslnyTrybPodgladu(New Zasieg(486000, 636000, 486300, 636400)))
        Assert.Equal(TrybZakresuPodgladu.Metry150, OrtoArchiwalne.DomyslnyTrybPodgladu(New Zasieg(486000, 636000, 487500, 637500)))
    End Sub

    <Fact>
    Public Async Function KlientOrtoArchiwalnych_PobierzWariantyAsync_ZMockiemHttp() As Task
        Dim capsXml =
            "<wfs:WFS_Capabilities version='2.0.0' xmlns:wfs='http://www.opengis.net/wfs/2.0'>" &
            "  <wfs:FeatureTypeList>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy2019</wfs:Name></wfs:FeatureType>" &
            "    <wfs:FeatureType><wfs:Name>gugik:SkorowidzOrtofomapy2005</wfs:Name></wfs:FeatureType>" &
            "  </wfs:FeatureTypeList>" &
            "</wfs:WFS_Capabilities>"
        Dim featureXml =
            "<wfs:FeatureCollection xmlns:wfs='http://www.opengis.net/wfs/2.0' xmlns:gml='http://www.opengis.net/gml/3.2' xmlns:gugik='http://www.gugik.gov.pl'>" &
            "  <wfs:member>" &
            "    <gugik:SkorowidzOrtofomapy2019 gml:id='S19.1'>" &
            "      <gml:boundedBy><gml:Envelope><gml:lowerCorner>486000 636000</gml:lowerCorner><gml:upperCorner>487000 637000</gml:upperCorner></gml:Envelope></gml:boundedBy>" &
            "      <gugik:godlo>N-34-1</gugik:godlo><gugik:akt_rok>2019</gugik:akt_rok><gugik:piksel>0.1</gugik:piksel><gugik:kolor>RGB</gugik:kolor>" &
            "    </gugik:SkorowidzOrtofomapy2019>" &
            "  </wfs:member>" &
            "</wfs:FeatureCollection>"

        Dim licznikCaps As Integer = 0
        KlientOrtoArchiwalnych.WyczyscBuforCapabilities()
        Try
            Dim handler = New MockHandler(
                Function(req)
                    Dim u = req.RequestUri.ToString()
                    If u.Contains("GetCapabilities") Then
                        Interlocked.Increment(licznikCaps)
                        Return New HttpResponseMessage(HttpStatusCode.OK) With {.Content = New StringContent(capsXml, Encoding.UTF8, "application/xml")}
                    End If
                    Return New HttpResponseMessage(HttpStatusCode.OK) With {.Content = New StringContent(featureXml, Encoding.UTF8, "application/xml")}
                End Function)

            Dim z As New Zasieg(486000, 636000, 487000, 637000)
            Dim w1 = Await KlientOrtoArchiwalnych.PobierzWariantyAsync(z, CancellationToken.None, handler:=handler)
            Dim w2 = Await KlientOrtoArchiwalnych.PobierzWariantyAsync(z, CancellationToken.None, handler:=handler)

            Assert.Single(w1.Warianty)
            Assert.Equal(2019, w1.Warianty(0).Rok)
            Assert.True(w1.Warianty(0).WysokaRozdzielczoscWms)
            Assert.Equal(1, licznikCaps)
            Assert.Single(w2.Warianty)
        Finally
            KlientOrtoArchiwalnych.WyczyscBuforCapabilities()
        End Try
    End Function

    <Theory>
    <InlineData("", "pustą odpowiedź")>
    <InlineData("<html><body>Błąd serwera</body></html>", "nieoczekiwanym formacie")>
    Public Sub ParsujOdpowiedzWfs_OdrzucaOdpowiedzBezKolekcji(xml As String, fragmentKomunikatu As String)
        Dim blad = Assert.Throws(Of InvalidOperationException)(Sub() OrtoArchiwalne.ParsujOdpowiedzWfs(xml))
        Assert.Contains(fragmentKomunikatu, blad.Message)
    End Sub

    <Fact>
    Public Sub ParsujOdpowiedzWfs_AkceptujePustaKolekcje()
        Assert.Empty(OrtoArchiwalne.ParsujOdpowiedzWfs("<wfs:FeatureCollection xmlns:wfs='http://www.opengis.net/wfs/2.0' numberReturned='0'/>"))
    End Sub

    <Fact>
    Public Async Function KlientOrtoArchiwalnych_ZglaszaBladWfsZwroconyZHttp200() As Task
        Const capsXml As String = "<WFS_Capabilities><FeatureTypeList><FeatureType>" &
            "<Name>gugik:SkorowidzOrtofomapy2019</Name></FeatureType></FeatureTypeList></WFS_Capabilities>"
        Const bladXml As String = "<ows:ExceptionReport xmlns:ows='http://www.opengis.net/ows/1.1'>" &
            "<ows:Exception exceptionCode='NoApplicableCode'><ows:ExceptionText>Błąd odczytu skorowidza</ows:ExceptionText>" &
            "</ows:Exception></ows:ExceptionReport>"
        KlientOrtoArchiwalnych.WyczyscBuforCapabilities()
        Try
            Using handler As New MockHandler(Function(req) New HttpResponseMessage(HttpStatusCode.OK) With {
                .Content = New StringContent(If(req.RequestUri.Query.Contains("GetCapabilities"), capsXml, bladXml), Encoding.UTF8, "application/xml")})
                Dim z As New Zasieg(486000, 636000, 487000, 637000)
                Dim blad = Await Assert.ThrowsAsync(Of HttpRequestException)(
                    Function() KlientOrtoArchiwalnych.PobierzWariantyAsync(z, CancellationToken.None, handler:=handler))
                Assert.Contains("Błąd odczytu skorowidza", blad.Message)
            End Using
        Finally
            KlientOrtoArchiwalnych.WyczyscBuforCapabilities()
        End Try
    End Function

    <Fact>
    <Trait("Kategoria", "Siec")>
    Public Async Function Siec_GeoportalWfs_ZwracaRocznikiDlaWarszawy() As Task
        KlientOrtoArchiwalnych.WyczyscBuforCapabilities()
        Dim z As New Zasieg(486000, 636000, 487000, 637000)
        Dim wynik = Await KlientOrtoArchiwalnych.PobierzWariantyAsync(z, CancellationToken.None, limitCzasuSekundy:=30)
        Assert.NotEmpty(wynik.Warianty)
        Assert.Contains(wynik.Warianty, Function(v) v.ObslugiwaneWms AndAlso v.Rok >= 2001)
    End Function

    Private Shared Function UtworzArkusz(rok As Integer, piksel As Double, kolor As String,
                                        xDol As Double, yLewy As Double, xGora As Double, yPrawy As Double) As ArkuszOrtoArchiwalnej
        Dim ark As New ArkuszOrtoArchiwalnej With {
            .Rok = rok,
            .PikselMetry = piksel,
            .Kolor = kolor,
            .Godlo = "TEST-" & rok,
            .Zasieg1992 = New Zasieg(xDol, yLewy, xGora, yPrawy),
            .UrlDoPobrania = "https://opendata.geoportal.gov.pl/ortofotomapa/test.tif"
        }
        ark.Obrys1992.Add(New PunktXY(xDol, yLewy))
        ark.Obrys1992.Add(New PunktXY(xGora, yLewy))
        ark.Obrys1992.Add(New PunktXY(xGora, yPrawy))
        ark.Obrys1992.Add(New PunktXY(xDol, yPrawy))
        ark.Obrys1992.Add(New PunktXY(xDol, yLewy))
        Return ark
    End Function

    Private NotInheritable Class MockHandler
        Inherits HttpMessageHandler
        Private ReadOnly _odpowiedz As Func(Of HttpRequestMessage, HttpResponseMessage)

        Public Sub New(odpowiedz As Func(Of HttpRequestMessage, HttpResponseMessage))
            _odpowiedz = odpowiedz
        End Sub

        Protected Overrides Function SendAsync(request As HttpRequestMessage, cancellationToken As CancellationToken) As Task(Of HttpResponseMessage)
            Return Task.FromResult(_odpowiedz(request))
        End Function
    End Class

End Class
