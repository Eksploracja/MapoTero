Imports System.Data.SQLite
Imports System.IO
Imports System.Net
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero
Imports MapoTero.Core
Imports Xunit

Public Class SilnikAudytRegresjeTesty
    <Fact>
    Public Sub GeoPackageNieUznajeLokalnegoIdUkladuZaEpsg()
        Dim plik = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") & ".gpkg")
        Try
            Dim parametry As New SQLiteConnectionStringBuilder With {.DataSource = plik, .Pooling = False}
            Using polaczenie As New SQLiteConnection(parametry.ConnectionString)
                polaczenie.Open()
                Using polecenie = polaczenie.CreateCommand()
                    polecenie.CommandText =
                        "CREATE TABLE gpkg_spatial_ref_sys (srs_id INTEGER PRIMARY KEY, organization TEXT, organization_coordsys_id INTEGER);" &
                        "INSERT INTO gpkg_spatial_ref_sys VALUES (2180, 'NONE', 2180);" &
                        "CREATE TABLE gpkg_contents (table_name TEXT PRIMARY KEY, identifier TEXT);" &
                        "INSERT INTO gpkg_contents VALUES ('trasa', 'Trasa w układzie lokalnym');" &
                        "CREATE TABLE gpkg_geometry_columns (table_name TEXT, column_name TEXT, geometry_type_name TEXT, srs_id INTEGER);" &
                        "INSERT INTO gpkg_geometry_columns VALUES ('trasa', 'geom', 'LINESTRING', 2180);" &
                        "CREATE TABLE trasa (geom BLOB);"
                    polecenie.ExecuteNonQuery()
                End Using
            End Using

            Dim warstwa = Assert.Single(CzytnikGeoPackage.Warstwy(plik))
            Assert.Equal(0, warstwa.Epsg)
            Assert.False(GeometriaWektorowa.ObslugiwanyUklad(warstwa.Epsg))
        Finally
            File.Delete(plik)
        End Try
    End Sub

    <Fact>
    Public Async Function RegulatorPoPrzeciazeniuOdbieraTakzeWolnePrzepustki() As Task
        Const adres = "https://mapy.example.org/"
        Dim regulator As New RegulatorZapytan With {.PrzerwaPoczatkowa = TimeSpan.Zero}
        regulator.Rozpocznij(4)

        Using odpowiedz = Await regulator.WejdzAsync(adres, CancellationToken.None)
            odpowiedz.Odpowiedz(HttpStatusCode.ServiceUnavailable)
        End Using

        Using pierwsze = Await regulator.WejdzAsync(adres, CancellationToken.None),
              drugie = Await regulator.WejdzAsync(adres, CancellationToken.None),
              anulowanie As New CancellationTokenSource()
            Assert.Equal(2, regulator.Limit(adres))
            Dim trzecie = regulator.WejdzAsync(adres, anulowanie.Token)
            If trzecie.IsCompletedSuccessfully Then
                trzecie.Result.Dispose()
                Assert.Fail("Trzeci wątek dostał przepustkę przy limicie dwóch zapytań.")
            End If
            anulowanie.Cancel()
            Await Assert.ThrowsAnyAsync(Of OperationCanceledException)(Async Function() As Task
                                                                          Using wynik = Await trzecie
                                                                          End Using
                                                                      End Function)
        End Using
    End Function
End Class
