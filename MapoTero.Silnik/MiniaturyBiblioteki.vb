'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>
''' Leniwe generowanie miniatur (maks. 256x256 px) z ograniczonym buforem LRU w pamięci.
''' </summary>
Public NotInheritable Class MiniaturyBiblioteki
    Implements IDisposable

    Public Const MaksRozmiarBokuPx As Integer = 256
    Private ReadOnly _limitLru As Integer
    Private ReadOnly _folderMiniatur As String
    Private ReadOnly _blokada As New Object()
    Private ReadOnly _lruSlownik As New Dictionary(Of String, LinkedListNode(Of WpisMiniatury))(StringComparer.OrdinalIgnoreCase)
    Private ReadOnly _lruLista As New LinkedList(Of WpisMiniatury)()
    Private ReadOnly _semaforGenerowania As New SemaphoreSlim(1, 1)
    Private _disposed As Boolean

    Private NotInheritable Class WpisMiniatury
        Public Klucz As String
        Public Obraz As Bitmap
    End Class

    Public Sub New(folderMiniatur As String, Optional limitLru As Integer = 24)
        _folderMiniatur = ZarzadcaLokalizacji.NormalizujSciezke(folderMiniatur)
        _limitLru = Math.Clamp(limitLru, 4, 64)
    End Sub

    Public Async Function PobierzLubUtworzAsync(rekord As RekordOpracowaniaBiblioteki,
                                                Optional ct As CancellationToken = Nothing) As Task(Of Bitmap)
        If _disposed OrElse rekord Is Nothing OrElse String.IsNullOrWhiteSpace(rekord.PelnaSciezka) Then Return Nothing

        Dim klucz = $"{rekord.IdOpracowania}|{rekord.ModyfikacjaUtc.Ticks}"
        SyncLock _blokada
            Dim wezel As LinkedListNode(Of WpisMiniatury) = Nothing
            If _lruSlownik.TryGetValue(klucz, wezel) Then
                _lruLista.Remove(wezel)
                _lruLista.AddFirst(wezel)
                Return New Bitmap(wezel.Value.Obraz)
            End If
        End SyncLock

        Dim zajetoSemafor = False
        Try
            Await _semaforGenerowania.WaitAsync(ct).ConfigureAwait(False)
            zajetoSemafor = True
        Catch ex As ObjectDisposedException
            Return Nothing
        End Try
        Try
            If ct.IsCancellationRequested OrElse _disposed Then Return Nothing

            'Wolny semafor nie zmienia wątku, więc bez Task.Run odczyt dużej mapy blokował okno biblioteki.
            Dim bmp = Await Task.Run(Function() WczytajZDyskuLubWygeneruj(rekord, ct)).ConfigureAwait(False)

            If bmp Is Nothing Then Return Nothing

            SyncLock _blokada
                If _disposed Then
                    bmp.Dispose()
                    Return Nothing
                End If
                If Not _lruSlownik.ContainsKey(klucz) Then
                    Dim wezel = New LinkedListNode(Of WpisMiniatury)(New WpisMiniatury With {.Klucz = klucz, .Obraz = New Bitmap(bmp)})
                    _lruLista.AddFirst(wezel)
                    _lruSlownik(klucz) = wezel
                    While _lruLista.Count > _limitLru
                        Dim ostatni = _lruLista.Last
                        _lruLista.RemoveLast()
                        _lruSlownik.Remove(ostatni.Value.Klucz)
                        ostatni.Value.Obraz.Dispose()
                    End While
                End If
            End SyncLock

            Return bmp
        Finally
            If zajetoSemafor Then
                Try
                    _semaforGenerowania.Release()
                Catch ex As ObjectDisposedException
                End Try
            End If
        End Try
    End Function

    Private Function WczytajZDyskuLubWygeneruj(rekord As RekordOpracowaniaBiblioteki, ct As CancellationToken) As Bitmap
        Dim plikCache = If(String.IsNullOrEmpty(_folderMiniatur), "", Path.Combine(_folderMiniatur, rekord.IdOpracowania & ".png"))
        Dim bmp As Bitmap = Nothing

        If plikCache <> "" AndAlso File.Exists(plikCache) AndAlso File.GetLastWriteTimeUtc(plikCache) >= rekord.ModyfikacjaUtc Then
            Try
                Using fs As New FileStream(plikCache, FileMode.Open, FileAccess.Read, FileShare.Read)
                    Using tymcz As New Bitmap(fs)
                        bmp = New Bitmap(tymcz)
                    End Using
                End Using
            Catch
                bmp = Nothing
            End Try
        End If

        If bmp Is Nothing Then
            bmp = WygenerujMiniature(rekord, ct)
            If bmp IsNot Nothing AndAlso plikCache <> "" Then
                Try
                    Directory.CreateDirectory(_folderMiniatur)
                    bmp.Save(plikCache, System.Drawing.Imaging.ImageFormat.Png)
                Catch
                End Try
            End If
        End If
        Return bmp
    End Function

    Private Shared Function WygenerujMiniature(rekord As RekordOpracowaniaBiblioteki, ct As CancellationToken) As Bitmap
        If ct.IsCancellationRequested OrElse Not File.Exists(rekord.PelnaSciezka) Then Return Nothing
        If SkanerZasobowMap.CzyPlikTylkoWChmurze(File.GetAttributes(rekord.PelnaSciezka)) Then Return Nothing

        If rekord.Format.Equals("MBTiles", StringComparison.OrdinalIgnoreCase) Then
            Return WygenerujZMBTiles(rekord.PelnaSciezka)
        End If
        Return Nothing
    End Function

    Private Shared Function WygenerujZMBTiles(sciezka As String) As Bitmap
        Try
            Dim csb As New SQLiteConnectionStringBuilder With {
                .DataSource = sciezka, .ReadOnly = True, .FailIfMissing = True, .Pooling = False, .DefaultTimeout = 1
            }
            Using p As New SQLiteConnection(csb.ToString())
                p.Open()
                Using k As New SQLiteCommand(
                    "SELECT tile_data FROM tiles WHERE zoom_level = (SELECT MIN(zoom_level) FROM tiles) LIMIT 1;", p)
                    Dim dane = TryCast(k.ExecuteScalar(), Byte())
                    If dane Is Nothing OrElse dane.Length = 0 Then Return Nothing
                    Using ms As New MemoryStream(dane)
                        Using zrodlo As New Bitmap(ms)
                            Return SkalujDoMaks(zrodlo, MaksRozmiarBokuPx)
                        End Using
                    End Using
                End Using
            End Using
        Catch
            Return Nothing
        End Try
    End Function

    Private Shared Function SkalujDoMaks(zrodlo As Bitmap, maksBok As Integer) As Bitmap
        Dim skala = Math.Min(1.0, CDbl(maksBok) / Math.Max(zrodlo.Width, zrodlo.Height))
        Dim w = Math.Max(1, CInt(Math.Round(zrodlo.Width * skala)))
        Dim h = Math.Max(1, CInt(Math.Round(zrodlo.Height * skala)))
        Dim wynik As New Bitmap(w, h)
        Using g = Graphics.FromImage(wynik)
            g.InterpolationMode = InterpolationMode.HighQualityBicubic
            g.DrawImage(zrodlo, 0, 0, w, h)
        End Using
        Return wynik
    End Function

    Public Sub Dispose() Implements IDisposable.Dispose
        If _disposed Then Return
        _disposed = True
        SyncLock _blokada
            For Each w In _lruLista
                w.Obraz.Dispose()
            Next
            _lruLista.Clear()
            _lruSlownik.Clear()
        End SyncLock
        _semaforGenerowania.Dispose()
    End Sub

End Class
