Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Threading
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class CzytnikMbtilesTesty
    <Fact>
    Public Sub OdczytujeKafleNaWlasciwychPoziomachIRozrozniaBraki()
        Dim plik = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".mbtiles")
        Dim przeniesiony = Path.ChangeExtension(plik, ".przeniesiony")
        Dim ogolny As New KafelXYZ(0, 0, 1)
        Dim png As New KafelXYZ(1, 1, 3)
        Dim jpeg As New KafelXYZ(2, 1, 3)
        Dim brak As New KafelXYZ(1, 1, 2)
        Dim brakNaTymSamymPoziomie As New KafelXYZ(0, 1, 3)
        Dim uszkodzony As New KafelXYZ(3, 1, 3)
        Try
            Using magazyn As New MagazynMBTiles(plik, New OpisMbtiles With {
                .Nazwa = "Test", .Png = True, .PoziomMin = 0, .PoziomMax = 4,
                .Obszar = New ProstokatGeo(85, 0, 0, -180)
            })
                magazyn.Zapisz(ogolny, Zakoduj(Color.Blue, ImageFormat.Png))
                magazyn.Zapisz(png, Zakoduj(Color.FromArgb(120, 255, 0, 0), ImageFormat.Png))
                magazyn.Zapisz(jpeg, Zakoduj(Color.Green, ImageFormat.Jpeg))
                magazyn.Zapisz(uszkodzony, New Byte() {1, 2, 3})
            End Using

            Dim czytnik As New CzytnikMbtiles(plik)
            Assert.Equal(Of Integer)(New Integer() {1, 3}, czytnik.Poziomy)
            Assert.Equal(85.0, czytnik.Obszar.Polnoc)
            Dim wynik = czytnik.WczytajKafle({ogolny, png, jpeg, brak, brakNaTymSamymPoziomie, uszkodzony}, CancellationToken.None)
            Try
                Assert.Equal(Color.Blue.ToArgb(), DirectCast(wynik(ogolny).Obraz, Bitmap).GetPixel(0, 0).ToArgb())
                Assert.Equal(120, CInt(DirectCast(wynik(png).Obraz, Bitmap).GetPixel(0, 0).A))
                Assert.Equal(ImageFormat.Jpeg.Guid, wynik(jpeg).Obraz.RawFormat.Guid)
                Assert.Null(wynik(brak).Obraz)
                Assert.Null(wynik(brakNaTymSamymPoziomie).Obraz)
                Assert.False(wynik(brakNaTymSamymPoziomie).Nieczytelny)
                Assert.True(wynik(uszkodzony).Nieczytelny)
                File.Move(plik, przeniesiony)
            Finally
                For Each para In wynik.Values
                    para.Obraz?.Dispose()
                Next
            End Try
        Finally
            File.Delete(plik)
            File.Delete(przeniesiony)
        End Try
    End Sub

    <Fact>
    Public Sub WyznaczaZasiegZKafliGdyMetadaneZasieguSaNiepoprawne()
        Dim plik = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".mbtiles")
        Try
            Using magazyn As New MagazynMBTiles(plik, New OpisMbtiles With {.Nazwa = "Test", .Png = True})
                magazyn.Zapisz(New KafelXYZ(2, 1, 2), Zakoduj(Color.Blue, ImageFormat.Png))
            End Using

            Dim czytnik As New CzytnikMbtiles(plik)
            Assert.Equal(0.0, czytnik.Obszar.Zachod)
            Assert.Equal(90.0, czytnik.Obszar.Wschod)
            Assert.Equal(0.0, czytnik.Obszar.Poludnie)
            Assert.Equal(66.5132604, czytnik.Obszar.Polnoc, 6)
        Finally
            File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Sub OdrzucaMapeWektorowa()
        Dim plik = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".mbtiles")
        Try
            Using magazyn As New MagazynMBTiles(plik, New OpisMbtiles With {.Nazwa = "Test"})
                magazyn.Zapisz(New KafelXYZ(0, 0, 0), New Byte() {1, 2, 3})
            End Using
            Dim ustawienia As New SQLiteConnectionStringBuilder With {.DataSource = plik, .Pooling = False}
            Using p As New SQLiteConnection(ustawienia.ToString())
                p.Open()
                Using k As New SQLiteCommand("UPDATE metadata SET value = 'pbf' WHERE name = 'format'", p)
                    k.ExecuteNonQuery()
                End Using
            End Using
            Dim blad = Assert.Throws(Of InvalidDataException)(
                Sub()
                    Dim czytnik As New CzytnikMbtiles(plik)
                End Sub)
            Assert.Contains("wektorowe", blad.Message)
        Finally
            File.Delete(plik)
        End Try
    End Sub

    Private Shared Function Zakoduj(kolor As Color, format As ImageFormat) As Byte()
        Using bmp As New Bitmap(256, 256)
            Using g = Graphics.FromImage(bmp)
                g.Clear(kolor)
            End Using
            Using ms As New MemoryStream
                bmp.Save(ms, format)
                Return ms.ToArray()
            End Using
        End Using
    End Function
End Class
