Option Strict On
Option Explicit On

Imports System.IO
Imports MapoTero
Imports Xunit

Public Class WynikiTransferuTesty
    <Fact>
    Public Sub PamietaFormatyDlaKazdegoUrzadzeniaISiegaPoDostepnyTom()
        Dim folder = Directory.CreateTempSubdirectory("MapoTero-transfer-")
        Try
            Dim tom1 = Path.Combine(folder.FullName, "mapa_01.kmz")
            Dim tom2 = Path.Combine(folder.FullName, "mapa_02.KMZ")
            Dim mapaMobilna = Path.Combine(folder.FullName, "telefon.mbtiles")
            Dim googleEarth = Path.Combine(folder.FullName, "google_earth.kmz")
            For Each plik In {tom1, tom2, mapaMobilna, googleEarth}
                File.WriteAllText(plik, "")
            Next

            Dim wyniki As New WynikiTransferu()
            wyniki.Zapamietaj({tom1, tom2})
            wyniki.Zapamietaj({mapaMobilna})
            Assert.Equal(tom1, wyniki.OstatniPlik(czyGarmin:=True))
            Assert.Equal(mapaMobilna, wyniki.OstatniPlik(czyGarmin:=False))

            wyniki.Zapamietaj({googleEarth}, dopuszczajKmzGarmin:=False)
            File.Delete(tom1)
            Assert.Equal(tom2, wyniki.OstatniPlik(czyGarmin:=True))
            Assert.Equal(googleEarth, wyniki.OstatniPlik(czyGarmin:=False))

            File.Delete(tom2)
            Assert.Empty(wyniki.OstatniPlik(czyGarmin:=True))
        Finally
            folder.Delete(recursive:=True)
        End Try
    End Sub
End Class
