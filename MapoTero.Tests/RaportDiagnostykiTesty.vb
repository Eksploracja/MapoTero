'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports MapoTero.Core
Imports Xunit

Public Class RaportDiagnostykiTesty

    <Fact>
    Public Sub RaportNieZawieraAdresuTokenaAniWspolrzednych()
        Dim w As New WynikDiagnostykiWarstwy With {
            .WersjaProgramu = "3.16",
            .RodzajUslugi = TypUslugiMapowej.Wmts,
            .NazwaWarstwy = "Ortofotomapa",
            .NazwaWyswietlana = "Moja mapa https://sekret.example/wmts?api_key=TAJNY123",
            .Crs = "EPSG:3857",
            .ZestawMacierzy = "GoogleMapsCompatible",
            .PoziomKafla = "18",
            .SkalaOpis = "0,6 m/px",
            .SzerokoscPx = 256,
            .WysokoscPx = 256,
            .FormatObrazu = "image/jpeg",
            .OpisUslugiPotwierdzony = True,
            .KodHttp = 404,
            .CzasOdpowiedziMs = 317,
            .Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych,
            .Komunikat = "Brak kafla w punkcie 52.123456, 21.654321 pod https://sekret.example/tile?token=XYZ",
            .Zalecenie = "Sprawdź inną lokalizację."
        }

        Dim raport = w.GenerujRaportBezpieczny()

        Assert.DoesNotContain("TAJNY123", raport)
        Assert.DoesNotContain("XYZ", raport)
        Assert.DoesNotContain("sekret.example", raport)
        Assert.DoesNotContain("52.123456", raport)
        Assert.DoesNotContain("21.654321", raport)
        Assert.Contains("WMTS", raport)
        Assert.Contains("GoogleMapsCompatible", raport)
        Assert.Contains("Poziom kafla: 18", raport)
        Assert.Contains("Odpowiedź HTTP: 404", raport)
    End Sub

    <Fact>
    Public Sub RaportMaskujeWspolrzedneMetryczneIPrzecinkowe()
        Dim w As New WynikDiagnostykiWarstwy With {
            .WersjaProgramu = "3.20",
            .RodzajUslugi = TypUslugiMapowej.Wms,
            .NazwaWarstwy = "orto",
            .Status = StatusDiagnostykiWarstwy.BrakWidocznychDanych,
            .Komunikat = "Brak danych dla punktu 500123,45 450987.12 oraz 52,123456.",
            .Zalecenie = "Sprawdź inne miejsce."
        }

        Dim raport = w.GenerujRaportBezpieczny()

        Assert.DoesNotContain("500123", raport)
        Assert.DoesNotContain("450987", raport)
        Assert.DoesNotContain("52,123456", raport)
        Assert.Contains("3.20", raport)
    End Sub

End Class
