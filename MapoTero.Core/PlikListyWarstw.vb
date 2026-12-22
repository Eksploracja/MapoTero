'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading

''' <summary>
''' Wspólny odczyt i zapis plików ulubionych i historii warstw. Antywirus, kopia zapasowa albo druga kopia programu
''' potrafią trzymać plik otwarty przez ułamek sekundy, dlatego odczyt i podmiana pliku są krótko ponawiane.
''' </summary>
Friend NotInheritable Class PlikListyWarstw

    Private Const LiczbaProb As Integer = 6
    Private Const PrzerwaMs As Integer = 50

    Private Sub New()
    End Sub

    Public Shared Function Czytaj(sciezka As String) As String
        Return Ponawiaj(
            Function()
                Using fs As New FileStream(sciezka, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                    Using czytnik As New StreamReader(fs, Encoding.UTF8)
                        Return czytnik.ReadToEnd()
                    End Using
                End Using
            End Function)
    End Function

    Public Shared Sub Zapisz(sciezka As String, tresc As String)
        Dim folder = Path.GetDirectoryName(Path.GetFullPath(sciezka))
        If Not String.IsNullOrEmpty(folder) Then Directory.CreateDirectory(folder)

        Dim tmp = sciezka & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Dim dane = New UTF8Encoding(False).GetBytes(tresc)
            Using fs As New FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                fs.Write(dane, 0, dane.Length)
                'bez zrzutu na dysk zanik zasilania tuż po podmianie mógł zostawić plik wypełniony zerami
                fs.Flush(flushToDisk:=True)
            End Using
            Ponawiaj(Function()
                         File.Move(tmp, sciezka, overwrite:=True)
                         Return True
                     End Function)
        Finally
            If File.Exists(tmp) Then
                Try
                    File.Delete(tmp)
                Catch
                End Try
            End If
        End Try
    End Sub

    ''' <summary>Czy wyjątek oznacza brak dostępu do pliku (blokada, uprawnienia, dysk), a nie uszkodzoną treść.</summary>
    Public Shared Function CzyBrakDostepu(ex As Exception) As Boolean
        Return TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
    End Function

    ''' <summary>
    ''' Wykonuje operację pod blokadą międzyprocesową pliku. Zwraca pusty tekst albo opis błędu.
    ''' </summary>
    Public Shared Function PodBlokada(sciezka As String, przedrostek As String, opisPliku As String, operacja As Func(Of String)) As String
        Try
            Using mtx As New Mutex(False, NazwaMuteksu(sciezka, przedrostek))
                Dim przejeto As Boolean = False
                Try
                    Try
                        przejeto = mtx.WaitOne(TimeSpan.FromSeconds(2))
                    Catch ex As AbandonedMutexException
                        przejeto = True
                    End Try
                    If Not przejeto Then Return "Plik " & opisPliku & " jest chwilowo zajęty przez inną instancję programu."
                    Return operacja()
                Finally
                    If przejeto Then mtx.ReleaseMutex()
                End Try
            End Using
        Catch ex As Exception
            Return OpisBledu.Z(ex)
        End Try
    End Function

    Private Shared Function NazwaMuteksu(sciezka As String, przedrostek As String) As String
        Dim pelna = Path.GetFullPath(sciezka).ToLowerInvariant()
        Return przedrostek & Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pelna))).Substring(0, 16)
    End Function

    Private Shared Function Ponawiaj(Of T)(operacja As Func(Of T)) As T
        For proba As Integer = 1 To LiczbaProb - 1
            Try
                Return operacja()
            Catch ex As Exception When CzyBrakDostepu(ex) AndAlso Not TypeOf ex Is FileNotFoundException AndAlso
                                       Not TypeOf ex Is DirectoryNotFoundException
                Thread.Sleep(PrzerwaMs)
            End Try
        Next
        Return operacja()
    End Function

End Class
