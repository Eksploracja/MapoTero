Imports System.IO
Imports MapoTero.Core
Imports Xunit

Public Class MojeObszaryTesty
    <Fact>
    Public Sub ZachowujeNazweZasiegIUklad()
        Dim folder = Directory.CreateTempSubdirectory("mapotero-obszary-").FullName
        Try
            Dim plik = Path.Combine(folder, "moje_obszary.json")
            Assert.Empty(MojeObszary.Wczytaj(plik))
            Dim z As New Zasieg(400000.25, 500000.5, 404000, 506000)
            MojeObszary.Zapisz(plik, New List(Of ZapisanyObszar) From {
                New ZapisanyObszar With {.Nazwa = "Łąki nad Baryczą", .Zasieg = z, .Epsg = 2180}})
            Dim odczytany = Assert.Single(MojeObszary.Wczytaj(plik))
            Assert.Equal("Łąki nad Baryczą", odczytany.Nazwa)
            Assert.Equal(z, odczytany.WUkladzie(UkladWspolrzednych.PL1992))
            Dim lokalny = odczytany.WUkladzie(UkladWspolrzednych.ZKodu(4326))
            Assert.InRange(lokalny.XDol, 49, 54)
            Assert.InRange(lokalny.YLewy, 14, 24)
        Finally
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub
End Class
