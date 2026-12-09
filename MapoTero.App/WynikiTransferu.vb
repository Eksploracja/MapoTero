Option Strict On
Option Explicit On

Imports System.IO

''' <summary>Ostatni wynik odpowiedni dla każdego sposobu transferu w bieżącym uruchomieniu programu.</summary>
Friend NotInheritable Class WynikiTransferu
    Private Const WzorceTelefon As String = "*.mbtiles;*.gpkg;*.tif;*.kmz;*.sqlitedb;*.tar"
    Private Const WzorceGarmin As String = "*.kmz;*.jnx"
    Friend Const FiltrTelefon As String = "Mapy mobilne (" & WzorceTelefon & ")|" & WzorceTelefon & "|Wszystkie pliki (*.*)|*.*"
    Friend Const FiltrGarmin As String = "Mapy Garmin (" & WzorceGarmin & ")|" & WzorceGarmin & "|Wszystkie pliki (*.*)|*.*"

    Private _telefon As String() = {}
    Private _garmin As String() = {}

    Friend Sub Zapamietaj(pliki As IEnumerable(Of String), Optional dopuszczajKmzGarmin As Boolean = True)
        Dim dostepne = pliki.Where(AddressOf File.Exists).ToArray()
        Dim telefon = dostepne.Where(Function(plik) PasujeDoFiltra(plik, WzorceTelefon)).ToArray()
        Dim garmin = dostepne.Where(Function(plik) PasujeDoFiltra(plik, WzorceGarmin) AndAlso
                                        (dopuszczajKmzGarmin OrElse Not Path.GetExtension(plik).Equals(".kmz", StringComparison.OrdinalIgnoreCase))).ToArray()
        If telefon.Length > 0 Then _telefon = telefon
        If garmin.Length > 0 Then _garmin = garmin
    End Sub

    Friend Function OstatniPlik(czyGarmin As Boolean) As String
        Return If(If(czyGarmin, _garmin, _telefon).FirstOrDefault(AddressOf File.Exists), "")
    End Function

    Private Shared Function PasujeDoFiltra(plik As String, wzorce As String) As Boolean
        Return wzorce.Split(";"c).Contains("*" & Path.GetExtension(plik), StringComparer.OrdinalIgnoreCase)
    End Function
End Class
