Imports System.Drawing
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

''' <summary>
''' Kafle XYZ/TMS/WMTS w formacie WebP (np. SusuData TK25): odczyt rozmiaru z nagłówka w Core,
''' diagnoza odpowiedzi serwera i dekodowanie przez systemowy kodek WIC w Silniku.
''' </summary>
Public Class KafleWebpTesty

    'obrazy 1x1 w trzech odmianach formatu WebP
    Private Shared ReadOnly WebpBezstratny As Byte() = Convert.FromBase64String("UklGRhoAAABXRUJQVlA4TA0AAAAvAAAAEAcQERGIiP4HAA==")
    Private Shared ReadOnly WebpStratny As Byte() = Convert.FromBase64String("UklGRiIAAABXRUJQVlA4IBYAAAAwAQCdASoBAAEADsD+JaQAA3AAAAAA")
    Private Shared ReadOnly WebpRozszerzony As Byte() = Convert.FromBase64String(
        "UklGRkoAAABXRUJQVlA4WAoAAAAQAAAAAAAAAAAAQUxQSAwAAAARBxAR/Q9ERP8DAABWUDggGAAAABQBAJ0BKgEAAQAAAP4AAA3AAP7mtQAAAA==")

    <Fact>
    Public Sub RozmiarWebp_CzytaWymiaryZFragmentowVp8Vp8lIVp8x()
        For Each probka In {WebpBezstratny, WebpStratny, WebpRozszerzony}
            Dim w As Integer, h As Integer
            Assert.True(KafleXyz.RozmiarWebp(probka, w, h))
            Assert.Equal(1, w)
            Assert.Equal(1, h)
        Next
    End Sub

    <Fact>
    Public Sub RozmiarWebp_ZwracaFalseDlaUcietegoNaglowka()
        Dim w As Integer, h As Integer
        Dim uciety = WebpStratny.Take(20).ToArray()
        Assert.False(KafleXyz.RozmiarWebp(uciety, w, h))
        Assert.Equal(0, w)
    End Sub

    <Fact>
    Public Sub DiagnozujOdpowiedzKafla_PrzyjmujeWebpGdyProgramMaKodek()
        Dim poprzednia = KafleXyz.ObslugaWebp
        Try
            KafleXyz.ObslugaWebp = Function() True
            Dim w As Integer, h As Integer
            Assert.Equal("", KafleXyz.DiagnozujOdpowiedzKafla(WebpBezstratny, "image/webp", w, h))
            Assert.Equal(1, w)
            Assert.Equal(1, h)
            'serwer podaje image/webp, ale zwraca stronę błędu - nadal komunikat o HTML, nie o WebP
            Dim html = System.Text.Encoding.UTF8.GetBytes("<!DOCTYPE html><html><body>503</body></html>")
            Assert.Contains("HTML", KafleXyz.DiagnozujOdpowiedzKafla(html, "image/webp"))

            KafleXyz.ObslugaWebp = Function() False
            Assert.Contains("kodeka WebP", KafleXyz.DiagnozujOdpowiedzKafla(WebpBezstratny, "image/webp"))
        Finally
            KafleXyz.ObslugaWebp = poprzednia
        End Try
    End Sub

    <Fact>
    Public Sub CzyObraz_WebpTylkoDlaKafliIGdySystemMaKodek()
        'segment WMS zapisywany jest bez zmian i czytany przez GDI+, więc WebP nie jest tam obrazem
        Assert.False(PobieranieSegmentow.CzyObraz(WebpBezstratny))
        'na Windows Server (GitHub Actions) może brakować kodeka WebP - wtedy kafel nie przechodzi sprawdzenia
        Assert.Equal(DekoderWebp.KodekDostepny(), PobieranieSegmentow.CzyObraz(WebpBezstratny, dopuszczajWebp:=True))
        Assert.Equal(DekoderWebp.KodekDostepny(), PobieranieSegmentow.CzyObraz(WebpStratny, dopuszczajWebp:=True))
    End Sub

    <Fact>
    Public Sub OtworzObraz_DekodujeWebpAlboZglaszaBrakKodeka()
        If DekoderWebp.KodekDostepny() Then
            Using obraz = DekoderWebp.OtworzObraz(WebpRozszerzony)
                Assert.Equal(1, obraz.Width)
                Assert.Equal(1, obraz.Height)
            End Using
        Else
            Dim ex = Assert.Throws(Of IO.InvalidDataException)(Function() DekoderWebp.OtworzObraz(WebpRozszerzony))
            Assert.Contains("kodeka WebP", ex.Message)
        End If
        'PNG dalej przez GDI+
        Using bmp As New Bitmap(3, 2), ms As New IO.MemoryStream()
            bmp.Save(ms, Imaging.ImageFormat.Png)
            Using obraz = DekoderWebp.OtworzObraz(ms.ToArray())
                Assert.Equal(3, obraz.Width)
            End Using
        End Using
    End Sub
End Class
