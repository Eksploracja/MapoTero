Option Strict On
Option Explicit On

Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class NakladanieObrazowTesty

    <Fact>
    Public Sub ReprojektujPiksele_BrzegPrzezroczystosci_BezCiemnejObwodki()
        ' MT-039: lewa połowa przezroczysta (0,0,0,0), prawa nieprzezroczysta czerwona. Interpolacja bez alfy
        ' przemnożonej dawała na brzegu półprzezroczysty ciemnoczerwony kolor (ok. 128,0,0)
        Dim danePng As Byte()
        Using bmp As New Bitmap(8, 8, PixelFormat.Format32bppArgb)
            For y = 0 To 7
                For x = 0 To 7
                    bmp.SetPixel(x, y, If(x < 4, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(255, 255, 0, 0)))
                Next
            Next
            Using ms As New MemoryStream()
                bmp.Save(ms, ImageFormat.Png)
                danePng = ms.ToArray()
            End Using
        End Using
        Dim zasieg As New Zasieg(500000, 600000, 500080, 600080)
        Dim wynik = NakladanieObrazow.ReprojektujPiksele(danePng, UkladWspolrzednych.PL1992, zasieg, UkladWspolrzednych.PL1992, zasieg, 32, 32)
        Dim jestBrzeg = False
        For x = 0 To 31
            Dim c = wynik(16 * 32 + x)
            Dim a = (c >> 24) And &HFF
            If a > 0 AndAlso a < 255 Then
                jestBrzeg = True
                Assert.True(((c >> 16) And &HFF) >= 250, $"kolumna {x}: czerwień {(c >> 16) And &HFF} przy alfie {a}")
            End If
        Next
        Assert.True(jestBrzeg, "brak półprzezroczystego brzegu - test nie sprawdza interpolacji")
    End Sub

End Class
