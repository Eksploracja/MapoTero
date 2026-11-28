Imports System.IO
Imports System.Text.Json

Public NotInheritable Class ZapisanyObszar
    Public Property Nazwa As String
    Public Property Epsg As Integer
    Public Property Zasieg As Zasieg

    Public Function WUkladzie(uklad As UkladWspolrzednych) As Zasieg
        If uklad.Epsg = Epsg Then Return Zasieg
        Return UkladWspolrzednych.ZKodu(Epsg).PrzeliczZasieg(uklad, Zasieg)
    End Function
End Class

Public Module MojeObszary
    Private ReadOnly Opcje As New JsonSerializerOptions With {.IncludeFields = True, .WriteIndented = True, .IgnoreReadOnlyProperties = True}

    Public Function Wczytaj(plik As String) As List(Of ZapisanyObszar)
        If Not File.Exists(plik) Then Return New List(Of ZapisanyObszar)
        Return If(JsonSerializer.Deserialize(Of List(Of ZapisanyObszar))(File.ReadAllText(plik), Opcje),
                  New List(Of ZapisanyObszar)).Where(Function(o) o IsNot Nothing AndAlso
                      Not String.IsNullOrWhiteSpace(o.Nazwa) AndAlso o.Zasieg.Poprawny).ToList()
    End Function

    Public Sub Zapisz(plik As String, obszary As List(Of ZapisanyObszar))
        Dim tymczasowy = plik & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            File.WriteAllText(tymczasowy, JsonSerializer.Serialize(obszary, Opcje))
            File.Move(tymczasowy, plik, overwrite:=True)
        Finally
            File.Delete(tymczasowy)
        End Try
    End Sub
End Module
