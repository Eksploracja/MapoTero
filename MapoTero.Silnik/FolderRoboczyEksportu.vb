'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Text.RegularExpressions

''' <summary>
''' Folder roboczy eksportu obok pliku docelowego. Otwarty na wyłączność plik blokady oznacza, że folderu używa działający
''' program. Po nagłym zakończeniu programu system zwalnia blokadę, więc następny eksport do tego samego miejsca
''' rozpoznaje folder jako porzucony i go usuwa.
''' </summary>
Friend NotInheritable Class FolderRoboczyEksportu
    Implements IDisposable

    Public Const PrzedrostekMapy As String = ".mapotero-"
    Public Const PrzedrostekCad As String = ".mapotero-cad-"
    Public Const PrzedrostekAtlasu As String = ".mapotero-atlas-"
    Public Const PrzedrostekSiatki As String = ".siatka-"

    Friend Const NazwaFolderuKopii As String = "kopie"
    'Blokada jest w podfolderze, bo wszystkie pliki leżące wprost w folderze roboczym trafiają do wyniku eksportu.
    Friend Const NazwaFolderuBlokady As String = ".blokada"
    Friend Const NazwaPlikuBlokady As String = "uzywany.lock"

    ''' <summary>
    ''' Wersje programu bez pliku blokady nie oznaczały używanego folderu, więc ich foldery usuwamy dopiero wtedy,
    ''' gdy przez tyle dni nic się w nich nie zmieniło.
    ''' </summary>
    Friend Const DniBezZmianBezBlokady As Integer = 7

    Private Shared ReadOnly WzorzecFolderu As New Regex("^\.(mapotero|mapotero-cad|mapotero-atlas|siatka)-[0-9a-f]{32}$", RegexOptions.CultureInvariant)
    Private Shared ReadOnly WzorzecBuforaJnx As New Regex("^\.mapotero-jnx-[0-9a-f]{32}\.tmp$", RegexOptions.CultureInvariant)

    Private ReadOnly _blokada As FileStream
    Private _zatwierdzony As Boolean
    Private _zamkniety As Boolean

    Public ReadOnly Property Sciezka As String

    ''' <summary>Folder na poprzednie wersje podmienianych plików.</summary>
    Public ReadOnly Property Kopie As String

    Public Sub New(folderDocelowy As String, Optional przedrostek As String = PrzedrostekMapy)
        UsunPorzucone(folderDocelowy)
        Sciezka = Path.Combine(folderDocelowy, przedrostek & Guid.NewGuid().ToString("N"))
        Kopie = Path.Combine(Sciezka, NazwaFolderuKopii)
        Dim folderBlokady = Path.Combine(Sciezka, NazwaFolderuBlokady)
        Directory.CreateDirectory(folderBlokady)
        Try
            _blokada = New FileStream(Path.Combine(folderBlokady, NazwaPlikuBlokady), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None)
        Catch
            SprobujUsunac(Sciezka)
            Throw
        End Try
    End Sub

    ''' <summary>Gotowe pliki są w folderze docelowym, więc kopie poprzednich nie są już potrzebne.</summary>
    Public Sub OznaczJakoZatwierdzony()
        _zatwierdzony = True
    End Sub

    ''' <summary>
    ''' Usuwa folder roboczy. Zostawia go tylko wtedy, gdy podmiana się nie udała, a w <see cref="Kopie"/> nadal są
    ''' poprzednie pliki użytkownika, których nie dało się przywrócić.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        If _zamkniety Then Return
        _zamkniety = True
        _blokada.Dispose()
        If Not _zatwierdzony AndAlso ZawieraKopie(Sciezka) Then Return
        SprobujUsunac(Sciezka)
    End Sub

    ''' <summary>Usuwa z folderu docelowego foldery robocze i bufory JNX, których nie używa żaden działający program.</summary>
    Friend Shared Sub UsunPorzucone(folderDocelowy As String)
        Try
            For Each folder In Directory.GetDirectories(folderDocelowy, ".*")
                If WzorzecFolderu.IsMatch(Path.GetFileName(folder)) Then UsunJesliPorzucony(folder)
            Next
            For Each plik In Directory.GetFiles(folderDocelowy, ".mapotero-jnx-*")
                'Używany bufor jest otwarty na wyłączność, więc jego usunięcie się nie powiedzie.
                If WzorzecBuforaJnx.IsMatch(Path.GetFileName(plik)) Then SprobujUsunacPlik(plik)
            Next
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub

    Private Shared Sub UsunJesliPorzucony(folder As String)
        Try
            If (File.GetAttributes(folder) And FileAttributes.ReparsePoint) <> 0 Then Return
            If Not CzyPorzucony(folder) Then Return
            'Program zakończony w trakcie podmiany mógł zostawić tu jedyny egzemplarz poprzedniej mapy.
            If ZawieraKopie(folder) Then Return
            'Windows nie zmieni nazwy folderu, w którym jakiś plik jest otwarty. Zmiana nazwy jest więc dodatkowym
            'sprawdzeniem, a z dwóch programów sprzątających jednocześnie powiedzie się tylko jednemu.
            Dim doUsuniecia = Path.Combine(Path.GetDirectoryName(folder), PrzedrostekMapy & Guid.NewGuid().ToString("N"))
            Directory.Move(folder, doUsuniecia)
            SprobujUsunac(doUsuniecia)
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub

    Private Shared Function CzyPorzucony(folder As String) As Boolean
        Dim plikBlokady = Path.Combine(folder, NazwaFolderuBlokady, NazwaPlikuBlokady)
        If File.Exists(plikBlokady) Then
            'Otwarcie używanej blokady zgłasza IOException, które obsługuje UsunJesliPorzucony.
            Using New FileStream(plikBlokady, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
            End Using
            Return True
        End If
        Dim granica = DateTime.UtcNow.AddDays(-DniBezZmianBezBlokady)
        Dim info As New DirectoryInfo(folder)
        If info.CreationTimeUtc > granica OrElse info.LastWriteTimeUtc > granica Then Return False
        Return Not info.EnumerateFileSystemInfos("*", SearchOption.AllDirectories).
            Any(Function(p) p.CreationTimeUtc > granica OrElse p.LastWriteTimeUtc > granica)
    End Function

    Private Shared Function ZawieraKopie(folder As String) As Boolean
        Dim kopie = Path.Combine(folder, NazwaFolderuKopii)
        Try
            Return Directory.Exists(kopie) AndAlso Directory.EnumerateFileSystemEntries(kopie).Any()
        Catch ex As IOException
            Return True
        Catch ex As UnauthorizedAccessException
            Return True
        End Try
    End Function

    Private Shared Sub SprobujUsunac(folder As String)
        Try
            Directory.Delete(folder, recursive:=True)
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub

    Private Shared Sub SprobujUsunacPlik(plik As String)
        Try
            File.Delete(plik)
        Catch ex As IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub
End Class
