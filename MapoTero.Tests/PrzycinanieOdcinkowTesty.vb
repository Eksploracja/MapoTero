Option Strict On
Option Explicit On

Imports System.Collections.Generic
Imports System.Drawing
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>Przycinanie odcinków śladu do obrazu (MT-041, MT-060).</summary>
Public Class PrzycinanieOdcinkowTesty

    <Fact>
    Public Sub Odcinek_PrzechodzacyPrzezProstokat_PrzycietyDoKrawedzi()
        Dim x1 = -100.0, y1 = 50.0, x2 = 300.0, y2 = 50.0
        Assert.True(PrzycinanieOdcinkow.Przytnij(x1, y1, x2, y2, 0, 0, 200, 100))
        Assert.Equal(0.0, x1, 9)
        Assert.Equal(200.0, x2, 9)
        Assert.Equal(50.0, y1, 9)
    End Sub

    <Fact>
    Public Sub Odcinek_PozaProstokatem_Odrzucony()
        Dim x1 = -100.0, y1 = 150.0, x2 = 300.0, y2 = 150.0
        Assert.False(PrzycinanieOdcinkow.Przytnij(x1, y1, x2, y2, 0, 0, 200, 100))
        Dim a = Double.NaN, b = 0.0, c = 10.0, d = 10.0
        Assert.False(PrzycinanieOdcinkow.Przytnij(a, b, c, d, 0, 0, 200, 100))
    End Sub

    <Fact>
    Public Sub Lamana_WychodzacaIWracajaca_DajeDwieCzesci()
        Dim punkty As New List(Of (X As Double, Y As Double)) From {(10, 10), (50, 10), (500, 10), (500, 90), (50, 90), (10, 90)}
        Dim czesci = PrzycinanieOdcinkow.PrzytnijLamana(punkty, 0, 0, 100, 100)
        Assert.Equal(2, czesci.Count)
        Assert.Equal((10.0, 10.0), czesci(0)(0))
        Assert.Equal(100.0, czesci(0)(czesci(0).Count - 1).X, 9)
        Assert.Equal(100.0, czesci(1)(0).X, 9)
        Assert.Equal((10.0, 90.0), czesci(1)(czesci(1).Count - 1))
    End Sub

    <Fact>
    Public Sub SladNaArkuszu_BardzoDlugiOdcinek_RysowanyWPoprzekObrazu()
        ' MT-041: odcinek od -200 000 do +200 000 px przechodzi przez środek obrazu; dawniej znikał
        Using bmp As New Bitmap(200, 200), g = Graphics.FromImage(bmp)
            g.Clear(Color.White)
            Dim slad As New List(Of List(Of (Lon As Double, Lat As Double))) From {
                New List(Of (Lon As Double, Lat As Double)) From {(-200000.0, 100.0), (200000.0, 100.0)}}
            Dim styl As New StylSladuWydruku With {.KolorWypelnienia = Color.Red, .KolorObwiedni = Color.Red, .RysujZnacznikiStartKoniec = False}
            RendererNakladekWydruku.RysujSladNaArkuszu(g, slad, Function(lon, lat) New PointF(CSng(lon), CSng(lat)), styl)
            Dim piksel = bmp.GetPixel(100, 100)
            Assert.True(piksel.R > 200 AndAlso piksel.G < 80, $"piksel śladu: {piksel}")
        End Using
    End Sub

End Class
