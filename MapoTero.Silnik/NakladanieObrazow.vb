'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.Drawing.Imaging
Imports System.IO
Imports System.Runtime.InteropServices
Imports MapoTero.Core

''' <summary>
''' Zamiana obrazów na tablice pikseli ARGB i z powrotem - do nakładania warstw z kryciem
''' (obliczenia w <see cref="MapoTero.Core.NakladanieWarstw"/>).
''' </summary>
Public NotInheritable Class NakladanieObrazow

    Private Sub New()
    End Sub

    ''' <summary>Piksele ARGB (wierszami) obrazu zapisanego w danych, przeskalowanego do podanego rozmiaru.</summary>
    Public Shared Function Piksele(dane() As Byte, szerokosc As Integer, wysokosc As Integer) As Integer()
        Using ms As New MemoryStream(dane)
            Using obraz As Image = Image.FromStream(ms)
                Return Piksele(obraz, szerokosc, wysokosc)
            End Using
        End Using
    End Function

    Public Shared Function Piksele(obraz As Image, szerokosc As Integer, wysokosc As Integer) As Integer()
        Using bmp As New Bitmap(szerokosc, wysokosc, PixelFormat.Format32bppArgb)
            Using g = Graphics.FromImage(bmp)
                g.Clear(Color.Transparent)
                g.CompositingMode = Drawing2D.CompositingMode.SourceCopy
                g.InterpolationMode = If(obraz.Width = szerokosc AndAlso obraz.Height = wysokosc,
                                         Drawing2D.InterpolationMode.NearestNeighbor, Drawing2D.InterpolationMode.HighQualityBicubic)
                g.PixelOffsetMode = Drawing2D.PixelOffsetMode.Half
                g.DrawImage(obraz, New Rectangle(0, 0, szerokosc, wysokosc), 0, 0, obraz.Width, obraz.Height, GraphicsUnit.Pixel)
            End Using
            Dim wynik(szerokosc * wysokosc - 1) As Integer
            Dim d = bmp.LockBits(New Rectangle(0, 0, szerokosc, wysokosc), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
            Try
                For y = 0 To wysokosc - 1
                    Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), wynik, y * szerokosc, szerokosc)
                Next
            Finally
                bmp.UnlockBits(d)
            End Try
            Return wynik
        End Using
    End Function

    ''' <summary>Bitmapa 32-bitowa z pikseli ARGB (wierszami).</summary>
    Public Shared Function DoBitmapy(piksele() As Integer, szerokosc As Integer, wysokosc As Integer) As Bitmap
        Dim bmp As New Bitmap(szerokosc, wysokosc, PixelFormat.Format32bppArgb)
        Dim d = bmp.LockBits(New Rectangle(0, 0, szerokosc, wysokosc), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb)
        Try
            For y = 0 To wysokosc - 1
                Marshal.Copy(piksele, y * szerokosc, IntPtr.Add(d.Scan0, y * d.Stride), szerokosc)
            Next
        Finally
            bmp.UnlockBits(d)
        End Try
        Return bmp
    End Function

    ''' <summary>Piksele ARGB bitmapy (wierszami) odczytane bez przerysowania.</summary>
    Public Shared Function PikseleBitmapy(bmp As Bitmap) As Integer()
        Dim szer = bmp.Width, wys = bmp.Height
        Dim piksele(szer * wys - 1) As Integer
        Dim d = bmp.LockBits(New Rectangle(0, 0, szer, wys), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb)
        Try
            For y = 0 To wys - 1
                Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), piksele, y * szer, szer)
            Next
        Finally
            bmp.UnlockBits(d)
        End Try
        Return piksele
    End Function

    ''' <summary>Stosuje optymalizację czytelności obrazu pod kątem ekranów MIP / pełnego słońca.</summary>
    Public Shared Sub ZastosujKorekcjeMip(bmp As Bitmap, opcje As OpcjeKorekcjiMip)
        If bmp Is Nothing OrElse opcje Is Nothing OrElse Not opcje.Wlaczona Then Exit Sub
        Dim szer = bmp.Width, wys = bmp.Height
        Dim d = bmp.LockBits(New Rectangle(0, 0, szer, wys), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb)
        Try
            Dim piksele(szer * wys - 1) As Integer
            For y = 0 To wys - 1
                Marshal.Copy(IntPtr.Add(d.Scan0, y * d.Stride), piksele, y * szer, szer)
            Next
            KorekcjaMip.Zastosuj(piksele, szer, wys, opcje)
            For y = 0 To wys - 1
                Marshal.Copy(piksele, y * szer, IntPtr.Add(d.Scan0, y * d.Stride), szer)
            Next
        Finally
            bmp.UnlockBits(d)
        End Try
    End Sub

    ''' <summary>
    ''' Przelicza i próbkuje dwuliniowo obraz pobrany w układzie źródłowym (<paramref name="ukladZrodla"/>) do siatki
    ''' segmentu w układzie docelowym (<paramref name="ukladCelu"/>). Używane m.in. gdy serwer WMS (np. TrueOrtho lub
    ''' HighResolution GUGiK) nie obsługuje PL-2000 i zwraca obraz w PL-1992 / WGS84.
    ''' </summary>
    Public Shared Function ReprojektujPiksele(dane() As Byte, ukladZrodla As UkladWspolrzednych, zasiegZrodla As Zasieg,
                                              ukladCelu As UkladWspolrzednych, zasiegCelu As Zasieg,
                                              szerCelu As Integer, wysCelu As Integer) As Integer()
        If dane Is Nothing OrElse dane.Length = 0 OrElse szerCelu <= 0 OrElse wysCelu <= 0 Then Return Nothing
        Using ms As New MemoryStream(dane)
            Using bmp As New Bitmap(ms)
                Dim srcW = bmp.Width, srcH = bmp.Height
                If srcW <= 0 OrElse srcH <= 0 Then Return Nothing
                Dim srcPx = PikseleBitmapy(bmp)
                Dim wynik(szerCelu * wysCelu - 1) As Integer
                Dim krokYCel = zasiegCelu.Wysokosc / wysCelu
                Dim krokXCel = zasiegCelu.Szerokosc / szerCelu
                Dim siatka As New SiatkaPrzeliczen(
                    szerCelu, wysCelu, 16,
                    Function(px, py) ukladCelu.PrzeliczDo(ukladZrodla, New PunktXY(zasiegCelu.XGora - py * krokYCel, zasiegCelu.YLewy + px * krokXCel)))
                Dim srcSzer = zasiegZrodla.Szerokosc
                Dim srcWys = zasiegZrodla.Wysokosc
                If srcSzer <= 0 OrElse srcWys <= 0 Then Return wynik

                For py = 0 To wysCelu - 1
                    Dim rowBase = py * szerCelu
                    For px = 0 To szerCelu - 1
                        Dim p = siatka.Punkt(px + 0.5, py + 0.5)
                        Dim fx = (p.Y - zasiegZrodla.YLewy) / srcSzer * srcW - 0.5
                        Dim fy = (zasiegZrodla.XGora - p.X) / srcWys * srcH - 0.5
                        If fx < -1.0 OrElse fx > srcW OrElse fy < -1.0 OrElse fy > srcH Then Continue For
                        If fx < 0 Then fx = 0 Else If fx > srcW - 1 Then fx = srcW - 1
                        If fy < 0 Then fy = 0 Else If fy > srcH - 1 Then fy = srcH - 1

                        Dim x0 = CInt(Math.Floor(fx))
                        Dim y0 = CInt(Math.Floor(fy))
                        Dim x1 = Math.Min(srcW - 1, x0 + 1)
                        Dim y1 = Math.Min(srcH - 1, y0 + 1)
                        Dim tx = fx - x0
                        Dim ty = fy - y0

                        Dim c00 = srcPx(y0 * srcW + x0)
                        Dim c10 = srcPx(y0 * srcW + x1)
                        Dim c01 = srcPx(y1 * srcW + x0)
                        Dim c11 = srcPx(y1 * srcW + x1)

                        Dim w00 = (1.0 - tx) * (1.0 - ty)
                        Dim w10 = tx * (1.0 - ty)
                        Dim w01 = (1.0 - tx) * ty
                        Dim w11 = tx * ty

                        ' kolory ważone kryciem (alfa przemnożona): przezroczyste piksele (zwykle czarne 0,0,0,0) nie
                        ' przyciemniają brzegów nakładek PNG po reprojekcji (MT-039)
                        Dim a00 = ((c00 >> 24) And &HFF) * w00, a10 = ((c10 >> 24) And &HFF) * w10
                        Dim a01 = ((c01 >> 24) And &HFF) * w01, a11 = ((c11 >> 24) And &HFF) * w11
                        Dim sumaA = a00 + a10 + a01 + a11
                        Dim a = CInt(Math.Round(sumaA))
                        Dim r As Integer = 0, g As Integer = 0, b As Integer = 0
                        If sumaA > 0 Then
                            r = CInt(Math.Round((((c00 >> 16) And &HFF) * a00 + ((c10 >> 16) And &HFF) * a10 + ((c01 >> 16) And &HFF) * a01 + ((c11 >> 16) And &HFF) * a11) / sumaA))
                            g = CInt(Math.Round((((c00 >> 8) And &HFF) * a00 + ((c10 >> 8) And &HFF) * a10 + ((c01 >> 8) And &HFF) * a01 + ((c11 >> 8) And &HFF) * a11) / sumaA))
                            b = CInt(Math.Round(((c00 And &HFF) * a00 + (c10 And &HFF) * a10 + (c01 And &HFF) * a01 + (c11 And &HFF) * a11) / sumaA))
                        End If
                        wynik(rowBase + px) = (Math.Clamp(a, 0, 255) << 24) Or (Math.Clamp(r, 0, 255) << 16) Or (Math.Clamp(g, 0, 255) << 8) Or Math.Clamp(b, 0, 255)
                    Next
                Next
                Return wynik
            End Using
        End Using
    End Function

End Class
