'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO

''' <summary>Polityka postępowania z plikami istniejącymi w folderze docelowym podczas zatwierdzania eksportu.</summary>
Public Enum PolitykaZapisuWyniku
    ZastapIstniejace = 0
    TylkoNowePliki = 1
End Enum

''' <summary>Wyjątek zgłaszany, gdy zatwierdzenie w trybie tylko nowych plików napotka istniejący plik lub folder docelowy.</summary>
Public NotInheritable Class WyjatekKonfliktuWyniku
    Inherits IOException

    Public ReadOnly Property SciezkaKonfliktu As String

    Public Sub New(sciezkaKonfliktu As String, Optional komunikat As String = Nothing)
        MyBase.New(If(String.IsNullOrWhiteSpace(komunikat), $"Plik docelowy już istnieje: {sciezkaKonfliktu}", komunikat))
        Me.SciezkaKonfliktu = If(sciezkaKonfliktu, "")
    End Sub
End Class

''' <summary>Podmienia gotowe pliki z katalogu roboczego na tym samym woluminie i cofa dokonane podmiany po błędzie.</summary>
Public NotInheritable Class WymianaPlikowMapy
    Private Sub New()
    End Sub

    ''' <summary>
    ''' Czy istniejący plik .prj ma dokładnie podaną treść. Zawiera ona tylko definicję układu, więc arkusze tej samej mapy w kilku
    ''' formatach (mapa.png, mapa.pdf) mają wspólny mapa.prj i nie jest on konfliktem w trybie tylko nowych plików.
    ''' </summary>
    Public Shared Function TakiSamPrj(cel As String, tresc As Byte()) As Boolean
        If Not String.Equals(Path.GetExtension(cel), ".prj", StringComparison.OrdinalIgnoreCase) OrElse tresc Is Nothing Then Return False
        Try
            Dim info As New FileInfo(cel)
            Return info.Exists AndAlso info.Length = tresc.Length AndAlso File.ReadAllBytes(cel).SequenceEqual(tresc)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            'pliku nie da się odczytać, więc traktujemy go jak obcy
            Return False
        End Try
    End Function

    Private Shared Function WspolnyPrj(plik As String, cel As String) As Boolean
        If Not String.Equals(Path.GetExtension(plik), ".prj", StringComparison.OrdinalIgnoreCase) OrElse Not File.Exists(plik) Then Return False
        Return TakiSamPrj(cel, File.ReadAllBytes(plik))
    End Function

    Public Shared Sub Zatwierdz(pliki As IEnumerable(Of String), folderDocelowy As String, kopie As String,
                                 Optional usuwane As IEnumerable(Of String) = Nothing,
                                 Optional polityka As PolitykaZapisuWyniku = PolitykaZapisuWyniku.ZastapIstniejace)
        Dim listaPlikow = If(pliki, Enumerable.Empty(Of String)()).ToList()
        Dim listaUsuwanych = If(usuwane, Enumerable.Empty(Of String)()).ToList()

        If polityka = PolitykaZapisuWyniku.TylkoNowePliki Then
            For Each plik In listaPlikow
                Dim cel = Path.Combine(folderDocelowy, Path.GetFileName(plik))
                If (File.Exists(cel) OrElse Directory.Exists(cel)) AndAlso Not WspolnyPrj(plik, cel) Then
                    Throw New WyjatekKonfliktuWyniku(cel)
                End If
            Next
            For Each cel In listaUsuwanych
                If File.Exists(cel) OrElse Directory.Exists(cel) Then
                    Throw New WyjatekKonfliktuWyniku(cel, $"W trybie bez nadpisywania nie można usunąć istniejącego pliku: {cel}")
                End If
            Next
        End If

        Directory.CreateDirectory(kopie)
        Dim zakonczone As New List(Of (Cel As String, Kopia As String, Dlugosc As Long, CzasUtc As DateTime))
        Try
            For Each plik In listaPlikow
                Dim nazwa = Path.GetFileName(plik)
                Dim cel = Path.Combine(folderDocelowy, nazwa)
                Dim kopia As String = Nothing
                Dim infoZrodla As New FileInfo(plik)
                Dim dlugosc = If(infoZrodla.Exists, infoZrodla.Length, -1L)
                Dim czasUtc = If(infoZrodla.Exists, infoZrodla.LastWriteTimeUtc, DateTime.MinValue)

                If polityka = PolitykaZapisuWyniku.TylkoNowePliki Then
                    'wspólny plik zostaje na miejscu i nie trafia do wycofania, bo należy też do wcześniejszego arkusza
                    If WspolnyPrj(plik, cel) Then Continue For
                    Try
                        File.Move(plik, cel)
                    Catch ex As IOException When File.Exists(cel) OrElse Directory.Exists(cel)
                        Throw New WyjatekKonfliktuWyniku(cel)
                    End Try
                ElseIf File.Exists(cel) Then
                    kopia = Path.Combine(kopie, nazwa)
                    File.Replace(plik, cel, kopia)
                Else
                    File.Move(plik, cel)
                End If
                zakonczone.Add((cel, kopia, dlugosc, czasUtc))
            Next
            For Each cel In listaUsuwanych
                If Not File.Exists(cel) Then Continue For
                Dim kopia = Path.Combine(kopie, Path.GetFileName(cel))
                File.Move(cel, kopia)
                zakonczone.Add((cel, kopia, -1L, DateTime.MinValue))
            Next
        Catch ex As Exception
            Dim bledyCofania As New List(Of Exception)
            For i = zakonczone.Count - 1 To 0 Step -1
                Dim p = zakonczone(i)
                Try
                    If p.Kopia Is Nothing Then
                        If polityka = PolitykaZapisuWyniku.TylkoNowePliki AndAlso File.Exists(p.Cel) Then
                            Dim aktualny As New FileInfo(p.Cel)
                            If p.Dlugosc >= 0 AndAlso (aktualny.Length <> p.Dlugosc OrElse aktualny.LastWriteTimeUtc <> p.CzasUtc) Then
                                bledyCofania.Add(New IOException($"Pominięto usunięcie zmodyfikowanego pliku podczas wycofywania: {p.Cel}"))
                                Continue For
                            End If
                        End If
                        File.Delete(p.Cel)
                    Else
                        File.Move(p.Kopia, p.Cel, overwrite:=True)
                    End If
                Catch bladCofania As Exception
                    bledyCofania.Add(bladCofania)
                End Try
            Next
            If bledyCofania.Count > 0 Then
                bledyCofania.Insert(0, ex)
                Throw New AggregateException($"Nie udało się przywrócić wszystkich plików. Zachowane kopie są w folderze {kopie}.", bledyCofania)
            End If
            Throw
        End Try
    End Sub
End Class
