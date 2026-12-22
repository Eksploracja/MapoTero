'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Text
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Linq
Imports MapoTero.Core
Imports Xunit

Public Class DiagnostykaWarstwyTesty

    Private Shared Function UtworzPng(Optional jednolity As Boolean = False) As Byte()
        Using bmp As New Bitmap(16, 16, PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.White)
                If Not jednolity Then
                    Using p As New SolidBrush(Color.DarkGreen)
                        g.FillRectangle(p, 2, 2, 8, 8)
                    End Using
                End If
            End Using
            Using ms As New MemoryStream()
                bmp.Save(ms, ImageFormat.Png)
                Return ms.ToArray()
            End Using
        End Using
    End Function

    Private Shared Function ParametryWms(Optional ignorujSsl As Boolean = False) As ParametryDiagnostykiWarstwy
        Dim p As New PlikWarstw With {.Adres = "https://example.test/wms?", .Typ = TypUslugiMapowej.Wms, .IgnorujSsl = ignorujSsl}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "orto", .Tytul = "Ortofotomapa"})
        Return New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "orto",
            .NazwaWarstwy = "orto",
            .NazwaWyswietlana = "Ortofotomapa",
            .Plik = p,
            .Uklad = UkladWspolrzednych.PL1992,
            .PunktTestowy = New PunktXY(500000, 500000),
            .RozmiarPiksela = 1.0,
            .FormatObrazu = "png"
        }
    End Function

    <Fact>
    Public Async Function WmsPoprawnyObrazIGetCapabilities() As Task
        Dim capXml = "<WMS_Capabilities version=""1.3.0""><Capability><Layer><Layer><Name>orto</Name><CRS>EPSG:2180</CRS></Layer></Layer></Capability></WMS_Capabilities>"
        Dim png = UtworzPng(jednolity:=False)
        Dim wywolania As Integer = 0
        Dim odebraneSsl As Boolean? = Nothing

        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                Interlocked.Increment(wywolania)
                odebraneSsl = ssl
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                        .KodHttp = 200, .ContentType = "text/xml", .Bajty = Encoding.UTF8.GetBytes(capXml)})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                    .KodHttp = 200, .ContentType = "image/png", .Bajty = png})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(ignorujSsl:=True), CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.OtrzymanoObraz, wynik.Status)
        Assert.True(wynik.OpisUslugiPotwierdzony)
        Assert.Equal(2, wywolania)
        Assert.True(odebraneSsl)
        Assert.True(wynik.IgnorujSsl)
        Assert.NotNull(wynik.BajtyObrazu)
    End Function

    <Fact>
    Public Async Function WmsTimeoutCapabilitiesNieBlokujePoprawnejProbki() As Task
        Dim png = UtworzPng(jednolity:=False)
        Dim klient As KlientHttpDiagnostykiDelegate =
            Async Function(url, ssl, ct)
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Await Task.Delay(TimeSpan.FromSeconds(30), ct)
                End If
                Return New OdpowiedzHttpDiagnostyki With {.KodHttp = 200, .ContentType = "image/png", .Bajty = png}
            End Function

        Dim p = ParametryWms()
        p.LimitCapabilitiesSek = 1
        p.LimitProbkiSek = 5
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(p, CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.OtrzymanoObraz, wynik.Status)
        Assert.False(wynik.OpisUslugiPotwierdzony)
        Assert.Contains(wynik.Kroki, Function(k) k.Stan = StanKrokuDiagnostyki.Ostrzezenie)
    End Function

    <Fact>
    Public Async Function WmsJednolityObrazDajeBrakWidocznychDanych() As Task
        Dim png = UtworzPng(jednolity:=True)
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 404})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 200, .ContentType = "image/png", .Bajty = png})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.BrakWidocznychDanych, wynik.Status)
        Assert.True(wynik.CzyJednolityLubPusty)
    End Function

    <Fact>
    Public Async Function WmsWyjatekNieznanejWarstwyDajeProblemKonfiguracji() As Task
        Dim errXml = "<ServiceExceptionReport><ServiceException code=""LayerNotDefined"">Unknown layer orto</ServiceException></ServiceExceptionReport>"
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 404})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                    .KodHttp = 200, .ContentType = "text/xml", .Bajty = Encoding.UTF8.GetBytes(errXml)})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.ProblemKonfiguracji, wynik.Status)
    End Function

    <Fact>
    Public Async Function Xyz429KonczyBezPonowienIZwracaBladUslugi() As Task
        Dim p As New PlikWarstw With {.Adres = "https://tile.example/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Xyz, .ZMin = 0, .ZMax = 18}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "osm"})
        Dim par As New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "osm",
            .NazwaWarstwy = "osm",
            .Plik = p,
            .Uklad = UkladWspolrzednych.PL1992,
            .PunktTestowy = New PunktXY(500000, 500000),
            .RozmiarPiksela = 5.0
        }

        Dim wywolania As Integer = 0
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                Interlocked.Increment(wywolania)
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 429})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, klient)

        Assert.Equal(1, wywolania)
        Assert.Equal(StatusDiagnostykiWarstwy.BladUslugi, wynik.Status)
        Assert.Equal(429, wynik.KodHttp)
        Assert.False(String.IsNullOrWhiteSpace(wynik.PoziomKafla))
    End Function

    <Fact>
    Public Async Function AnulowaniePrzezTokenZwracaAnulowano() As Task
        Using cts As New CancellationTokenSource()
            Dim klient As KlientHttpDiagnostykiDelegate =
                Async Function(url, ssl, ct)
                    cts.Cancel()
                    Await Task.Delay(5000, ct)
                    Return New OdpowiedzHttpDiagnostyki()
                End Function

            Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), cts.Token, klient)
            Assert.Equal(StatusDiagnostykiWarstwy.Anulowano, wynik.Status)
        End Using
    End Function

    <Fact>
    Public Async Function TmsUzywaOdwroconejOsiYIZwracaObraz() As Task
        Dim pTms As New PlikWarstw With {.Adres = "https://tile.example/tms/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Tms, .ZMin = 0, .ZMax = 18}
        pTms.Warstwy.Add(New WarstwaMapy With {.Nazwa = "tms"})
        Dim pXyz As New PlikWarstw With {.Adres = "https://tile.example/xyz/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Xyz, .ZMin = 0, .ZMax = 18}
        pXyz.Warstwy.Add(New WarstwaMapy With {.Nazwa = "xyz"})

        Dim png = UtworzPng(jednolity:=False)
        Dim urlTms As String = ""
        Dim urlXyz As String = ""

        Dim klientTms As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                urlTms = url
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 200, .ContentType = "image/png", .Bajty = png})
            End Function
        Dim klientXyz As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                urlXyz = url
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 200, .ContentType = "image/png", .Bajty = png})
            End Function

        Dim parTms As New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "tms", .NazwaWarstwy = "tms", .Plik = pTms,
            .Uklad = UkladWspolrzednych.PL1992, .PunktTestowy = New PunktXY(500000, 500000), .RozmiarPiksela = 10.0
        }
        Dim parXyz As New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "xyz", .NazwaWarstwy = "xyz", .Plik = pXyz,
            .Uklad = UkladWspolrzednych.PL1992, .PunktTestowy = New PunktXY(500000, 500000), .RozmiarPiksela = 10.0
        }

        Dim wTms = Await DiagnostykaWarstwy.SprawdzAsync(parTms, CancellationToken.None, klientTms)
        Dim wXyz = Await DiagnostykaWarstwy.SprawdzAsync(parXyz, CancellationToken.None, klientXyz)

        Assert.Equal(StatusDiagnostykiWarstwy.OtrzymanoObraz, wTms.Status)
        Assert.Equal(TypUslugiMapowej.Tms, wTms.RodzajUslugi)
        Assert.NotEqual(urlXyz.Replace("/xyz/", "/"), urlTms.Replace("/tms/", "/"))
    End Function

    <Fact>
    Public Async Function Xyz404ZwracaBrakWidocznychDanych() As Task
        Dim p As New PlikWarstw With {.Adres = "https://tile.example/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Xyz, .ZMin = 0, .ZMax = 18}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "osm"})
        Dim par As New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "osm", .NazwaWarstwy = "osm", .Plik = p,
            .Uklad = UkladWspolrzednych.PL1992, .PunktTestowy = New PunktXY(500000, 500000), .RozmiarPiksela = 5.0
        }
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct) Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 404})

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.BrakWidocznychDanych, wynik.Status)
        Assert.Equal(404, wynik.KodHttp)
    End Function

    <Fact>
    Public Async Function WmsOdpowiedzHtmlZwracaBladUslugi() As Task
        Dim html = "<html><body><h1>502 Bad Gateway</h1></body></html>"
        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = 404})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                    .KodHttp = 200, .ContentType = "text/html", .Bajty = Encoding.UTF8.GetBytes(html)})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.ProblemKonfiguracji, wynik.Status)
    End Function

    <Fact>
    Public Async Function WmtsPoprawnyKafelZCapabilities() As Task
        Dim wmtsCap = "<?xml version=""1.0"" encoding=""UTF-8""?>" &
            "<Capabilities xmlns=""http://www.opengis.net/wmts/1.0"" xmlns:ows=""http://www.opengis.net/ows/1.1"">" &
            "<Contents>" &
            "<Layer><ows:Identifier>orto</ows:Identifier><Format>image/jpeg</Format>" &
            "<TileMatrixSetLink><TileMatrixSet>EPSG:2180</TileMatrixSet></TileMatrixSetLink>" &
            "<ResourceURL format=""image/jpeg"" resourceType=""tile"" template=""https://example.test/wmts/orto/{TileMatrixSet}/{TileMatrix}/{TileCol}/{TileRow}.jpg""/></Layer>" &
            "<TileMatrixSet><ows:Identifier>EPSG:2180</ows:Identifier><ows:SupportedCRS>EPSG:2180</ows:SupportedCRS>" &
            "<TileMatrix><ows:Identifier>0</ows:Identifier><ScaleDenominator>100000</ScaleDenominator><TopLeftCorner>850000 100000</TopLeftCorner><TileWidth>256</TileWidth><TileHeight>256</TileHeight><MatrixWidth>100</MatrixWidth><MatrixHeight>100</MatrixHeight></TileMatrix>" &
            "</TileMatrixSet></Contents></Capabilities>"
        Dim png = UtworzPng(jednolity:=False)
        Dim p As New PlikWarstw With {.Adres = "https://example.test/wmts?SERVICE=WMTS&REQUEST=GetCapabilities", .Typ = TypUslugiMapowej.Wmts}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "orto", .Tytul = "Orto WMTS"})
        Dim par As New ParametryDiagnostykiWarstwy With {
            .NazwaZbioru = "orto_wmts", .NazwaWarstwy = "orto", .Plik = p,
            .Uklad = UkladWspolrzednych.PL1992, .PunktTestowy = New PunktXY(500000, 500000), .RozmiarPiksela = 28.0
        }

        Dim klient As KlientHttpDiagnostykiDelegate =
            Function(url, ssl, ct)
                If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                    Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                        .KodHttp = 200, .ContentType = "application/xml", .Bajty = Encoding.UTF8.GetBytes(wmtsCap)})
                End If
                Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                    .KodHttp = 200, .ContentType = "image/jpeg", .Bajty = png})
            End Function

        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, klient)

        Assert.Equal(StatusDiagnostykiWarstwy.OtrzymanoObraz, wynik.Status)
        Assert.Equal(TypUslugiMapowej.Wmts, wynik.RodzajUslugi)
        Assert.True(wynik.OpisUslugiPotwierdzony)
        Assert.Equal("EPSG:2180", wynik.ZestawMacierzy)
    End Function

    Private Shared Function KlientStaly(kod As Integer, typ As String, bajty As Byte(), Optional opis As Byte() = Nothing) As KlientHttpDiagnostykiDelegate
        Return Function(url, ssl, ct)
                   If url.Contains("GetCapabilities", StringComparison.OrdinalIgnoreCase) Then
                       Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {
                           .KodHttp = If(opis Is Nothing, 503, 200), .ContentType = "text/xml", .Bajty = opis})
                   End If
                   Return Task.FromResult(New OdpowiedzHttpDiagnostyki With {.KodHttp = kod, .ContentType = typ, .Bajty = bajty})
               End Function
    End Function

    <Fact>
    Public Async Function RaportIKomunikatNieZawierajaKluczaAniSerwera() As Task
        Dim par = ParametryWms()
        par.Plik.Adres = "https://jan:tajneHaslo9@mapy.firma.test/wms?mapkey=Sekret%2B12345&layers="
        Dim xml = "<ServiceExceptionReport><ServiceException>Key Sekret+12345 rejected for user jan:tajneHaslo9 at mapy.firma.test</ServiceException></ServiceExceptionReport>"
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, KlientStaly(200, "text/xml", Encoding.UTF8.GetBytes(xml)))

        Assert.Contains("rejected", wynik.Komunikat)
        Assert.DoesNotContain("Sekret", wynik.Komunikat)
        Assert.DoesNotContain("tajneHaslo9", wynik.Komunikat)
        Dim raport = wynik.GenerujRaportBezpieczny()
        Assert.DoesNotContain("Sekret", raport)
        Assert.DoesNotContain("tajneHaslo9", raport)
        Assert.DoesNotContain("firma.test", raport)
    End Function

    <Fact>
    Public Sub RaportCzysciTakzePolaPodanePrzezSerwer()
        Dim wynik As New WynikDiagnostykiWarstwy With {
            .NazwaWarstwy = "orto",
            .ZestawMacierzy = "https://a.test/tms?token=abc123def",
            .PoziomKafla = "https://a.test/12?key=abc123def",
            .WersjaUslugi = "1.0 https://a.test/?key=abc123def",
            .FormatObrazu = "x https://a.test/?key=abc123def"}
        Dim raport = wynik.GenerujRaportBezpieczny()
        Assert.DoesNotContain("abc123def", raport)
        Assert.DoesNotContain("a.test", raport)
    End Sub

    <Theory>
    <InlineData("password")>
    <InlineData("haslo")>
    <InlineData("mapkey")>
    <InlineData("authtoken")>
    <InlineData("x-api-key")>
    Public Sub MaskowanieAdresuObejmujeInneNazwyKluczy(nazwa As String)
        Dim adres = MetadaneMapy.MaskujSekrety("https://a.test/wms?" & nazwa & "=abc123&layers=orto")
        Assert.DoesNotContain("abc123", adres)
        Assert.Contains("layers=orto", adres)
    End Sub

    <Theory>
    <InlineData(200)>
    <InlineData(400)>
    Public Async Function KodLayerNotDefinedWAtrybucieJestRozpoznany(kod As Integer) As Task
        Dim xml = "<ServiceExceptionReport><ServiceException code=""LayerNotDefined"">Could not find orto</ServiceException></ServiceExceptionReport>"
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, KlientStaly(kod, "text/xml", Encoding.UTF8.GetBytes(xml)))
        Assert.Equal(StatusDiagnostykiWarstwy.ProblemKonfiguracji, wynik.Status)
        Assert.Contains("nieznanej warstwy", wynik.Komunikat)
    End Function

    <Fact>
    Public Async Function Wms404NieJestBrakiemKafla() As Task
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, KlientStaly(404, "text/html", Encoding.UTF8.GetBytes("<html>Not found</html>")))
        Assert.Equal(StatusDiagnostykiWarstwy.ProblemKonfiguracji, wynik.Status)
        Assert.DoesNotContain("kafl", wynik.Komunikat)
        Assert.Contains("adres", wynik.Zalecenie)
    End Function

    <Fact>
    Public Async Function UszkodzonyObrazNieJestPoprawnaOdpowiedzia() As Task
        Dim uciety = UtworzPng().Take(40).ToArray()
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(ParametryWms(), CancellationToken.None, KlientStaly(200, "image/png", uciety))
        Assert.Equal(StatusDiagnostykiWarstwy.BladUslugi, wynik.Status)
        Assert.Null(wynik.BajtyObrazu)
    End Function

    <Fact>
    Public Async Function OpisUslugiWWindows1250IUkladUrnSaRozpoznane() As Task
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)
        Dim par = ParametryWms()
        par.NazwaWarstwy = "działki"
        Dim xml = "<?xml version=""1.0"" encoding=""windows-1250""?><WMS_Capabilities version=""1.3.0""><Capability><Layer>" &
                  "<Layer><Name>działki</Name><CRS>urn:ogc:def:crs:EPSG::2180</CRS></Layer></Layer></Capability></WMS_Capabilities>"
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, KlientStaly(200, "image/png", UtworzPng(), Encoding.GetEncoding(1250).GetBytes(xml)))
        Assert.Contains(wynik.Kroki, Function(k) k.Tytul = "Warstwa istnieje w katalogu usługi")
        Assert.Contains(wynik.Kroki, Function(k) k.Tytul = "Układ współrzędnych jest obsługiwany")
    End Function

    <Fact>
    Public Async Function NieoczekiwanyWyjatekDajeWynikBezKlucza() As Task
        Dim par = ParametryWms()
        par.Plik.Adres = "https://a.test/wms?token=Sekret12345&layers="
        Dim klient As KlientHttpDiagnostykiDelegate = Function(url, ssl, ct) Task.FromException(Of OdpowiedzHttpDiagnostyki)(New InvalidOperationException("zły adres " & url))
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, klient)
        Assert.Equal(StatusDiagnostykiWarstwy.NieRozstrzygnieto, wynik.Status)
        Assert.DoesNotContain("Sekret12345", wynik.Komunikat)
        Assert.Equal("orto", wynik.NazwaWarstwy)
    End Function

    ''' <summary>GeoWebCache odpowiada na kafel spoza zakresu kodem 400 i wyjątkiem TileOutOfRange - to brak kafla, a nie awaria.</summary>
    <Theory>
    <InlineData(400)>
    <InlineData(404)>
    Public Async Function WyjatekTileOutOfRangeOznaczaBrakKafla(kod As Integer) As Task
        Dim p As New PlikWarstw With {.Adres = "https://example.test/{z}/{x}/{y}.png", .Typ = TypUslugiMapowej.Xyz, .ZMin = 0, .ZMax = 18}
        p.Warstwy.Add(New WarstwaMapy With {.Nazwa = "osm"})
        Dim par = ParametryWms()
        par.Plik = p
        par.NazwaWarstwy = "osm"
        Dim xml = "<ExceptionReport><Exception exceptionCode=""TileOutOfRange""><ExceptionText>Column 5 is out of range</ExceptionText></Exception></ExceptionReport>"
        Dim wynik = Await DiagnostykaWarstwy.SprawdzAsync(par, CancellationToken.None, KlientStaly(kod, "text/xml", Encoding.UTF8.GetBytes(xml)))
        Assert.Equal(StatusDiagnostykiWarstwy.BrakWidocznychDanych, wynik.Status)
    End Function

End Class
