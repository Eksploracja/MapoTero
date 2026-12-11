Option Strict On
Option Explicit On
Option Infer On

Imports MapoTero.Core
Imports Xunit

''' <summary>conf.txt starszych wersji bez adresu serwera (ręczne testy 2026-12-11: H5/B1).</summary>
Public Class StaryConfTesty

    Private Shared Function Zbiory() As List(Of KeyValuePair(Of String, PlikWarstw))
        Dim orto As New PlikWarstw With {.Adres = "https://orto.invalid/wms?layers="}
        orto.Warstwy.Add(New WarstwaMapy With {.Nazwa = "Raster"})
        Dim skany As New PlikWarstw With {.Adres = "https://skany.invalid/wms?layers="}
        skany.Warstwy.Add(New WarstwaMapy With {.Nazwa = "Raster_50_1965"})
        Return New List(Of KeyValuePair(Of String, PlikWarstw)) From {
            New KeyValuePair(Of String, PlikWarstw)("ortofotomapa", orto),
            New KeyValuePair(Of String, PlikWarstw)("skany_map_topograficznych", skany)}
    End Function

    <Fact>
    Public Sub BrakujacyAdresUzupelnianyZeZbioruWarstwy()
        Dim z = ZestawWarstw.ZNazw({"Raster_50_1965"}, "", {""}, {"skany_map_topograficznych"})
        Assert.Equal(1, z.UzupelnijBrakujaceAdresy(Zbiory()))
        Assert.Equal("https://skany.invalid/wms?layers=", z.Warstwy(0).Adres)
    End Sub

    <Fact>
    Public Sub BezZbioruSzukaWarstwyWeWszystkichZbiorach()
        Dim z = ZestawWarstw.ZNazw({"Raster_50_1965"}, "", {""}, {""})
        z.UzupelnijBrakujaceAdresy(Zbiory())
        Assert.Equal("https://skany.invalid/wms?layers=", z.Warstwy(0).Adres)
        Assert.Equal("skany_map_topograficznych", z.Warstwy(0).Zbior)
    End Sub

    <Fact>
    Public Sub IstniejacyAdresNieJestZmieniany()
        Dim z = ZestawWarstw.ZNazw({"Raster"}, "", {"https://inny.invalid/"}, {"ortofotomapa"})
        Assert.Equal(0, z.UzupelnijBrakujaceAdresy(Zbiory()))
        Assert.Equal("https://inny.invalid/", z.Warstwy(0).Adres)
    End Sub

    <Fact>
    Public Sub ZlyAdresOpisanyPoPolsku()
        Dim opis = OpisBledu.Z(New InvalidOperationException("An invalid request URI was provided. Either the request URI must be an absolute URI or BaseAddress must be set."))
        Assert.Contains("adres serwera", opis)
    End Sub

End Class
