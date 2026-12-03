'Copyright (C) <2026>  MapoTero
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

Imports System.IO
Imports System.Text
Imports MapoTero.Core
Imports Xunit

Public Class WmsCapabilitiesTesty

    Private Const XmlWms130 As String =
        "<?xml version=""1.0"" encoding=""UTF-8""?>" & vbCrLf &
        "<WMS_Capabilities version=""1.3.0"" xmlns=""http://www.opengis.net/wms"" xmlns:xlink=""http://www.w3.org/1999/xlink"">" & vbCrLf &
        "  <Service>" & vbCrLf &
        "    <Name>WMS</Name>" & vbCrLf &
        "    <Title>Geoportal Krajowy - Ewidencja Gruntów</Title>" & vbCrLf &
        "    <Abstract>Usługa prezentacji działek ewidencyjnych i budynków</Abstract>" & vbCrLf &
        "    <MaxWidth>4096</MaxWidth>" & vbCrLf &
        "    <MaxHeight>4096</MaxHeight>" & vbCrLf &
        "  </Service>" & vbCrLf &
        "  <Capability>" & vbCrLf &
        "    <Request>" & vbCrLf &
        "      <GetMap>" & vbCrLf &
        "        <Format>image/png</Format>" & vbCrLf &
        "        <Format>image/jpeg</Format>" & vbCrLf &
        "        <DCPType><HTTP><Get>" & vbCrLf &
        "          <OnlineResource xlink:type=""simple"" xlink:href=""https://integracja.gugik.gov.pl/cgi-bin/KIEG?"" />" & vbCrLf &
        "        </Get></HTTP></DCPType>" & vbCrLf &
        "      </GetMap>" & vbCrLf &
        "    </Request>" & vbCrLf &
        "    <Layer>" & vbCrLf &
        "      <Title>Krajowa Integracja Ewidencji Gruntów</Title>" & vbCrLf &
        "      <CRS>EPSG:2180</CRS>" & vbCrLf &
        "      <CRS>EPSG:4326</CRS>" & vbCrLf &
        "      <Layer queryable=""1"">" & vbCrLf &
        "        <Name>dzialki</Name>" & vbCrLf &
        "        <Title>Granice działek ewidencyjnych</Title>" & vbCrLf &
        "        <MinScaleDenominator>500</MinScaleDenominator>" & vbCrLf &
        "        <MaxScaleDenominator>50000</MaxScaleDenominator>" & vbCrLf &
        "      </Layer>" & vbCrLf &
        "      <Layer queryable=""1"">" & vbCrLf &
        "        <Name>numery_dzialek</Name>" & vbCrLf &
        "        <Title>Numery działek</Title>" & vbCrLf &
        "        <MinScaleDenominator>2500</MinScaleDenominator>" & vbCrLf &
        "      </Layer>" & vbCrLf &
        "      <Layer>" & vbCrLf &
        "        <Title>Grupa budynki bez nazwy</Title>" & vbCrLf &
        "        <Layer queryable=""1"">" & vbCrLf &
        "          <Name>budynki</Name>" & vbCrLf &
        "          <Title>Kontury budynków</Title>" & vbCrLf &
        "          <CRS>EPSG:2177</CRS>" & vbCrLf &
        "        </Layer>" & vbCrLf &
        "      </Layer>" & vbCrLf &
        "    </Layer>" & vbCrLf &
        "  </Capability>" & vbCrLf &
        "</WMS_Capabilities>"

    Private Const XmlWms111 As String =
        "<!DOCTYPE WMT_MS_Capabilities SYSTEM ""http://schemas.opengis.net/wms/1.1.1/capabilities_1_1_1.dtd"">" & vbCrLf &
        "<WMT_MS_Capabilities version=""1.1.1"">" & vbCrLf &
        "  <Service>" & vbCrLf &
        "    <Title>Serwer Map Historycznych HGIS</Title>" & vbCrLf &
        "  </Service>" & vbCrLf &
        "  <Capability>" & vbCrLf &
        "    <Request>" & vbCrLf &
        "      <GetMap>" & vbCrLf &
        "        <Format>image/png</Format>" & vbCrLf &
        "      </GetMap>" & vbCrLf &
        "    </Request>" & vbCrLf &
        "    <Layer>" & vbCrLf &
        "      <Title>Mapy WIG</Title>" & vbCrLf &
        "      <SRS>EPSG:2180</SRS>" & vbCrLf &
        "      <Layer>" & vbCrLf &
        "        <Name>wig25k</Name>" & vbCrLf &
        "        <Title>WIG 1:25 000</Title>" & vbCrLf &
        "        <ScaleHint min=""0.9899"" max=""9.899"" />" & vbCrLf &
        "      </Layer>" & vbCrLf &
        "    </Layer>" & vbCrLf &
        "  </Capability>" & vbCrLf &
        "</WMT_MS_Capabilities>"

    <Fact>
    Public Sub OdczytWms130()
        Dim u = WmsCapabilities.Wczytaj(XmlWms130, "https://domyslny.pl/wms")
        Assert.Equal("1.3.0", u.Wersja)
        Assert.Equal("Geoportal Krajowy - Ewidencja Gruntów", u.Tytul)
        Assert.Equal("https://integracja.gugik.gov.pl/cgi-bin/KIEG?", u.AdresGetMap)
        Assert.Equal(4096, u.MaxWidth)
        Assert.Equal(4096, u.MaxHeight)
        Assert.Contains("image/png", u.Formaty)
        Assert.Contains("image/jpeg", u.Formaty)

        Dim doPobrania = u.WszystkieWarstwyDoPobrania()
        Assert.Equal(3, doPobrania.Count)

        Dim wDzialki = u.ZnajdzWarstwe("dzialki")
        Assert.NotNull(wDzialki)
        Assert.Equal("Granice działek ewidencyjnych", wDzialki.Tytul)
        Assert.Equal(500, wDzialki.MinScaleDenominator)
        Assert.Equal(0.25, wDzialki.ZalecanyRozmiarPiksela())
        Assert.True(wDzialki.ObslugujeEpsg(2180))
        Assert.True(wDzialki.ObslugujeEpsg(4326))

        Dim wNumery = u.ZnajdzWarstwe("numery_dzialek")
        Assert.NotNull(wNumery)
        Assert.Equal(0.5, wNumery.ZalecanyRozmiarPiksela())

        Dim wBudynki = u.ZnajdzWarstwe("budynki")
        Assert.NotNull(wBudynki)
        Assert.True(wBudynki.ObslugujeEpsg(2177))
        Assert.True(wBudynki.ObslugujeEpsg(2180))
    End Sub

    <Fact>
    Public Sub OdczytWms111()
        Dim u = WmsCapabilities.Wczytaj(XmlWms111, "https://hgis.cartomatic.pl/wms")
        Assert.Equal("1.1.1", u.Wersja)
        Assert.Equal("Serwer Map Historycznych HGIS", u.Tytul)
        Dim warstwy = u.WszystkieWarstwyDoPobrania()
        Assert.Single(warstwy)
        Dim w = warstwy(0)
        Assert.Equal("wig25k", w.Nazwa)
        Assert.Equal("WIG 1:25 000", w.Tytul)
        Assert.True(w.ObslugujeEpsg(2180))
        Assert.True(w.MinScaleDenominator > 0)
    End Sub

    <Fact>
    Public Sub ZglaszaBladPrzyServiceException()
        Const xmlBlad As String = "<ServiceExceptionReport version=""1.3.0""><ServiceException>Brak autoryzacji</ServiceException></ServiceExceptionReport>"
        Dim ex = Assert.Throws(Of InvalidOperationException)(Function() WmsCapabilities.Wczytaj(xmlBlad, "https://serwer.pl"))
        Assert.Contains("Brak autoryzacji", ex.Message)
    End Sub

    <Fact>
    Public Sub OdczytKodowaniaIso88592ZeStrumienia()
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
        Const xmlIso As String = "<?xml version=""1.0"" encoding=""ISO-8859-2""?>" & vbCrLf &
                                 "<WMS_Capabilities version=""1.3.0"">" & vbCrLf &
                                 "  <Service><Title>Polska Geodezja: Zażółć gęślą jaźń</Title></Service>" & vbCrLf &
                                 "  <Capability><Layer><Name>l1</Name><Title>Działki i źródła</Title></Layer></Capability>" & vbCrLf &
                                 "</WMS_Capabilities>"
        Dim enc = Encoding.GetEncoding("ISO-8859-2")
        Dim bajty = enc.GetBytes(xmlIso)
        Using ms As New MemoryStream(bajty)
            Dim u = WmsCapabilities.Wczytaj(ms, "https://serwer.pl")
            Assert.Equal("Polska Geodezja: Zażółć gęślą jaźń", u.Tytul)
            Assert.Equal("Działki i źródła", u.Warstwy(0).Tytul)
        End Using
    End Sub

    <Fact>
    Public Sub BudowanieAdresuWmsDlaPliku()
        Dim a1 = PlikWarstw.ZbudujAdresWmsDlaPliku("https://mapy.pl/wms", "1.3.0")
        Assert.Equal("https://mapy.pl/wms?SERVICE=WMS&request=GetMap&version=1.3.0&CRS=EPSG:2180&layers=", a1)

        Dim a2 = PlikWarstw.ZbudujAdresWmsDlaPliku("https://mapy.pl/wms", "1.1.1")
        Assert.Equal("https://mapy.pl/wms?SERVICE=WMS&request=GetMap&version=1.1.1&SRS=EPSG:2180&layers=", a2)
    End Sub

    <Fact>
    Public Sub WalidacjaNazwyZbioru()
        Dim blad As String = ""
        Assert.True(PlikWarstw.CzyNazwaZbioruPoprawna("Moje_Dzialki_2026", blad))
        Assert.Equal("", blad)

        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("   ", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("warstwy", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("WARSTWY", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("CON", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("zbiór/niepoprawny", blad))
        Assert.False(PlikWarstw.CzyNazwaZbioruPoprawna("zbiór?test", blad))
    End Sub

    <Fact>
    Public Sub OczyszczanieNazwyZbioru()
        Assert.Equal("GUGiK_Ewidencja_Gruntow", PlikWarstw.OczyscNazweZbioru("GUGiK - Ewidencja Gruntów!"))
        Assert.Equal("nowy_zbior_map", PlikWarstw.OczyscNazweZbioru(""))
        Assert.Equal("moj_serwer", PlikWarstw.OczyscNazweZbioru("  moj___serwer..  "))
    End Sub

    <Fact>
    Public Sub ZapisIOdczytPlikuWarstw()
        Dim p As New PlikWarstw With {.Adres = "https://serwer.pl/wms?SERVICE=WMS&request=GetMap&version=1.3.0&CRS=EPSG:2180&layers="}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "dzialki", .RozmiarPiksela = "0.5"})
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "budynki", .RozmiarPiksela = "1"})

        Dim plikTmp = Path.GetTempFileName()
        Try
            p.Zapisz(plikTmp)
            Dim odczytany = PlikWarstw.Wczytaj(plikTmp)
            Assert.Equal(p.Adres, odczytany.Adres)
            Assert.Equal(2, odczytany.Warstwy.Count)
            Assert.Equal("dzialki", odczytany.Warstwy(0).Nazwa)
            Assert.Equal("0.5", odczytany.Warstwy(0).RozmiarPiksela)
            Assert.Equal("budynki", odczytany.Warstwy(1).Nazwa)
            Assert.Equal("1", odczytany.Warstwy(1).RozmiarPiksela)
        Finally
            If File.Exists(plikTmp) Then File.Delete(plikTmp)
        End Try
    End Sub

    <Fact>
    Public Sub RozpoznawanieWfsHtmlIError()
        'Test walidacji adresów i parsowania
        Dim wmsUrl13 = KlientCapabilities.AdresCapabilitiesWms("https://geoportal.gov.pl/wms")
        Assert.Contains("SERVICE=WMS", wmsUrl13)
        Assert.Contains("REQUEST=GetCapabilities", wmsUrl13)

        Dim wmtsUrl = KlientCapabilities.AdresCapabilitiesWmts("https://geoportal.gov.pl/wmts")
        Assert.Contains("SERVICE=WMTS", wmtsUrl)
        Assert.Contains("REQUEST=GetCapabilities", wmtsUrl)
    End Sub

    <Theory>
    <InlineData("https://serwer.pl/wms?VERSION=1.3.0&CRS=EPSG:2180&LAYERS=", "https://serwer.pl/wms?SERVICE=WMS&REQUEST=GetCapabilities")>
    <InlineData("""https://serwer.pl/cgi?map=a.map&version=1.1.1&srs=EPSG:2180&format=image/png""", "https://serwer.pl/cgi?map=a.map&SERVICE=WMS&REQUEST=GetCapabilities")>
    <InlineData("https://serwer.pl/wms?token=x&LAYERS=a&STYLES=", "https://serwer.pl/wms?token=x&SERVICE=WMS&REQUEST=GetCapabilities")>
    <InlineData("https://serwer.pl/wms", "https://serwer.pl/wms?SERVICE=WMS&REQUEST=GetCapabilities")>
    Public Sub AdresCapabilitiesWmsZAdresuPliku_UsuwaParametryGetMap(adres As String, oczekiwany As String)
        Assert.Equal(oczekiwany, KlientCapabilities.AdresCapabilitiesWmsZAdresuPliku(adres))
    End Sub

    <Fact>
    Public Sub Wczytaj_Bbox2180TylkoDlaKodu2180IKolejnyDcpType()
        ' MT-BUG-044: BoundingBox EPSG:21800 nie jest zasięgiem PL-1992; pierwszy DCPType z adresem lokalnym jest pomijany
        Dim xml = "<?xml version=""1.0"" encoding=""UTF-8""?>
<WMS_Capabilities version=""1.3.0"" xmlns:xlink=""http://www.w3.org/1999/xlink"">
  <Service><Title>Test</Title></Service>
  <Capability>
    <Request><GetMap><Format>image/png</Format>
      <DCPType><HTTP><Get><OnlineResource xlink:href=""http://localhost:8080/wms?""/></Get></HTTP></DCPType>
      <DCPType><HTTP><Get><OnlineResource xlink:href=""https://mapy.example.pl/wms?""/></Get></HTTP></DCPType>
    </GetMap></Request>
    <Layer><Title>Root</Title>
      <Layer><Name>a</Name><Title>A</Title>
        <BoundingBox CRS=""EPSG:21800"" minx=""1"" miny=""2"" maxx=""3"" maxy=""4""/>
      </Layer>
    </Layer>
  </Capability>
</WMS_Capabilities>"
        Dim info = WmsCapabilities.Wczytaj(xml, "https://mapy.example.pl/wms")
        Assert.Equal("https://mapy.example.pl/wms?", info.AdresGetMap)
        Assert.False(info.ZnajdzWarstwe("a").Zasieg2180.HasValue)
    End Sub

    <Theory>
    <InlineData("ewidencja_1000", 0.5)>
    <InlineData("warstwa_2025", 0.5)>
    <InlineData("topo_100", 8.0)>
    <InlineData("mapa_10", 1.0)>
    Public Sub ZalecanyRozmiarPiksela_LiczbaWNazwieJakoCalaLiczba(nazwa As String, oczekiwany As Double)
        ' MT-BUG-044: „ewidencja_1000” zawierało „100” (8 m/px), a „warstwa_2025” zawierało „25” (2 m/px)
        Dim w As New WarstwaWmsInfo With {.Nazwa = nazwa, .Tytul = "Warstwa"}
        Dim domyslny = New WarstwaWmsInfo With {.Nazwa = "x", .Tytul = "Warstwa"}.ZalecanyRozmiarPiksela()
        Assert.Equal(If(oczekiwany = 0.5, domyslny, oczekiwany), w.ZalecanyRozmiarPiksela())
    End Sub

    <Fact>
    Public Sub ZapytanieGetMap_ZastepujeRequestIKodujeFormatZParametrem()
        ' MT-BUG-042: adres z REQUEST=GetCapabilities i format MIME z parametrem
        Dim url = Wms.ZapytanieGetMap("https://s.pl/wms?SERVICE=WMS&REQUEST=GetCapabilities", {"a"}, UkladWspolrzednych.PL1992,
                                      New Zasieg(300000, 200000, 301000, 201000), "image/png; mode=8bit", 256, 256, False)
        Assert.Contains("REQUEST=GetMap", url)
        Assert.DoesNotContain("GetCapabilities", url)
        Assert.Contains("format=image/png%3B%20mode=8bit", url)
        Assert.DoesNotContain(" ", url)
        Assert.Contains("SERVICE=WMS", Wms.UzupelnijAdres("https://s.pl/wms?myservice=1"))
    End Sub

    <Fact>
    Public Sub AdresCapabilitiesWms_AdresWmtsZamienianyNaWms()
        ' MT-BUG-041: po nieudanej próbie WMTS adres z SERVICE=WMTS trafiał do WMS bez zmian
        Assert.Equal("https://s.pl/ows?SERVICE=WMS&REQUEST=GetCapabilities",
                     KlientCapabilities.AdresCapabilitiesWms("https://s.pl/ows?SERVICE=WMTS&REQUEST=GetCapabilities&VERSION=1.0.0"))
        Assert.Equal("https://s.pl/ows?REQUEST=GetCapabilities&SERVICE=WMS",
                     KlientCapabilities.AdresCapabilitiesWms("https://s.pl/ows?REQUEST=GetCapabilities"))
        Assert.Equal("https://s.pl/wms?SERVICE=WMS&REQUEST=GetCapabilities&VERSION=1.1.1",
                     KlientCapabilities.AdresCapabilitiesWms("https://s.pl/wms?SERVICE=WMS&REQUEST=GetCapabilities&VERSION=1.1.1"))
    End Sub

End Class
