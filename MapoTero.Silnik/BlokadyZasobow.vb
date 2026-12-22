'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.IO
Imports MapoTero.Core

''' <summary>Tryb blokady zasobu między oknem, CLI i kolejnymi instancjami programu.</summary>
Public Enum TrybBlokadyZasobu
    Wspoldzielony = 0
    Wylaczny = 1
End Enum

''' <summary>Uchwyt blokady pliku zwalniany przy Dispose lub automatycznie przez system po awarii procesu.</summary>
Public NotInheritable Class UchwytBlokadyZasobu
    Implements IDisposable

    Private _strumien As FileStream
    Private _disposed As Boolean

    Friend Sub New(strumien As FileStream)
        _strumien = strumien
    End Sub

    Public Sub Dispose() Implements IDisposable.Dispose
        If _disposed Then Return
        _disposed = True
        If _strumien IsNot Nothing Then
            Try
                _strumien.Dispose()
            Catch
            End Try
            _strumien = Nothing
        End If
    End Sub
End Class

''' <summary>Przyczyna powodzenia lub niepowodzenia uzyskania blokady zasobu.</summary>
Public Enum StanUzyskaniaBlokady
    Uzyskano = 0
    ZasobZajety = 1
    BrakFolderu = 2
    BrakDostepu = 3
    NiedostepnyWolumin = 4
    NieprawidlowaSciezka = 5
    BladWejsciaWyjscia = 6
End Enum

''' <summary>Szczegółowy wynik próby zablokowania pojedynczego zasobu.</summary>
Public NotInheritable Class WynikBlokadyZasobu
    Implements IDisposable

    Public Property Stan As StanUzyskaniaBlokady
    Public Property Uchwyt As UchwytBlokadyZasobu
    Public Property Sciezka As String = ""
    Public Property Opis As String = ""

    Public ReadOnly Property CzySukces As Boolean
        Get
            Return Stan = StanUzyskaniaBlokady.Uzyskano AndAlso Uchwyt IsNot Nothing
        End Get
    End Property

    Public Sub Dispose() Implements IDisposable.Dispose
        If Uchwyt IsNot Nothing Then
            Uchwyt.Dispose()
            Uchwyt = Nothing
        End If
    End Sub
End Class

''' <summary>Zestaw wielu blokad zasobów zwalnianych razem w odwrotnej kolejności.</summary>
Public NotInheritable Class ZestawBlokadZasobow
    Implements IDisposable

    Private ReadOnly _uchwyty As New List(Of UchwytBlokadyZasobu)
    Private _disposed As Boolean

    Friend Sub Dodaj(uchwyt As UchwytBlokadyZasobu)
        If uchwyt IsNot Nothing Then _uchwyty.Add(uchwyt)
    End Sub

    Public ReadOnly Property Liczba As Integer
        Get
            Return _uchwyty.Count
        End Get
    End Property

    Public Sub Dispose() Implements IDisposable.Dispose
        If _disposed Then Return
        _disposed = True
        For i = _uchwyty.Count - 1 To 0 Step -1
            Try
                _uchwyty(i).Dispose()
            Catch
            End Try
        Next
        _uchwyty.Clear()
    End Sub
End Class

''' <summary>Wynik próby uzyskania kompletu blokad zasobów w uporządkowanej kolejności.</summary>
Public NotInheritable Class WynikWieluBlokadZasobow
    Implements IDisposable

    Public Property Stan As StanUzyskaniaBlokady
    Public Property Zestaw As ZestawBlokadZasobow
    Public Property ProblematycznaSciezka As String = ""
    Public Property Opis As String = ""

    Public ReadOnly Property CzySukces As Boolean
        Get
            Return Stan = StanUzyskaniaBlokady.Uzyskano AndAlso Zestaw IsNot Nothing
        End Get
    End Property

    Public Sub Dispose() Implements IDisposable.Dispose
        If Zestaw IsNot Nothing Then
            Zestaw.Dispose()
            Zestaw = Nothing
        End If
    End Sub
End Class

''' <summary>
''' Ochrona zasobów oparta na uchwytach plików systemowych (nie na samym istnieniu pliku-znacznika).
''' </summary>
Public NotInheritable Class BlokadyZasobow

    Public Const NazwaPlikuBlokady As String = PlanCzyszczenia.NazwaPlikuBlokady
    Private Const HResultSharingViolation As Integer = &H80070020
    Private Const HResultLockViolation As Integer = &H80070021
    Private Const HResultWriteProtect As Integer = &H80070013

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Próbuje uzyskać blokadę dla wskazanego folderu zasobu. Zwraca Nothing, gdy zasób jest zajęty lub niedostępny.
    ''' </summary>
    Public Shared Function SprobujUzyskac(folderZasobu As String, tryb As TrybBlokadyZasobu) As UchwytBlokadyZasobu
        Return SprobujUzyskacSzczegolowo(folderZasobu, tryb).Uchwyt
    End Function

    ''' <summary>
    ''' Próbuje uzyskać blokadę dla wskazanego folderu zasobu i zwraca szczegółową przyczynę ewentualnego niepowodzenia.
    ''' </summary>
    Public Shared Function SprobujUzyskacSzczegolowo(folderZasobu As String, tryb As TrybBlokadyZasobu) As WynikBlokadyZasobu
        If String.IsNullOrWhiteSpace(folderZasobu) Then
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.NieprawidlowaSciezka,
                .Opis = "Nie podano ścieżki folderu zasobu."
            }
        End If

        Dim zFolder As String
        Try
            zFolder = ZarzadcaLokalizacji.NormalizujSciezke(folderZasobu)
        Catch ex As Exception
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.NieprawidlowaSciezka,
                .Sciezka = folderZasobu,
                .Opis = $"Nieprawidłowa ścieżka zasobu: {OpisBledu.Z(ex)}"
            }
        End Try

        Dim sciezka = Path.Combine(zFolder, NazwaPlikuBlokady)
        Try
            Dim korzen = Path.GetPathRoot(zFolder)
            If Not String.IsNullOrEmpty(korzen) AndAlso Not Directory.Exists(korzen) Then
                Return New WynikBlokadyZasobu With {
                    .Stan = StanUzyskaniaBlokady.NiedostepnyWolumin,
                    .Sciezka = zFolder,
                    .Opis = $"Wolumin '{korzen}' jest niedostępny."
                }
            End If
            If Not Directory.Exists(zFolder) Then
                Return New WynikBlokadyZasobu With {
                    .Stan = StanUzyskaniaBlokady.BrakFolderu,
                    .Sciezka = zFolder,
                    .Opis = $"Folder nie istnieje: {zFolder}"
                }
            End If

            Dim dzielenie = If(tryb = TrybBlokadyZasobu.Wspoldzielony, FileShare.ReadWrite, FileShare.None)
            Dim dostep = If(tryb = TrybBlokadyZasobu.Wspoldzielony, FileAccess.Read, FileAccess.ReadWrite)

            Dim fs As New FileStream(sciezka, FileMode.OpenOrCreate, dostep, dzielenie, 1, FileOptions.None)
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.Uzyskano,
                .Uchwyt = New UchwytBlokadyZasobu(fs),
                .Sciezka = zFolder
            }
        Catch ex As Exception When tryb = TrybBlokadyZasobu.Wspoldzielony AndAlso CzyBrakPrawaZapisu(ex) AndAlso Not File.Exists(sciezka)
            ' Odczyt z folderu, w którym nie wolno tworzyć plików (płyta, udział tylko do odczytu, archiwum). Pobieranie
            ' ani czyszczenie też tu nie zapisze, więc odczyt nie wymaga pliku blokady. Uchwyt jest pusty.
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.Uzyskano,
                .Uchwyt = New UchwytBlokadyZasobu(Nothing),
                .Sciezka = zFolder
            }
        Catch ex As UnauthorizedAccessException
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.BrakDostepu,
                .Sciezka = zFolder,
                .Opis = $"Brak uprawnień zapisu lub folder jest tylko do odczytu: {zFolder}"
            }
        Catch ex As DriveNotFoundException
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.NiedostepnyWolumin,
                .Sciezka = zFolder,
                .Opis = OpisBledu.Z(ex)
            }
        Catch ex As DirectoryNotFoundException
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.BrakFolderu,
                .Sciezka = zFolder,
                .Opis = OpisBledu.Z(ex)
            }
        Catch ex As IOException When ex.HResult = HResultSharingViolation OrElse ex.HResult = HResultLockViolation
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.ZasobZajety,
                .Sciezka = zFolder,
                .Opis = $"Zasób jest używany przez inną operację: {zFolder}"
            }
        Catch ex As IOException When ex.HResult = HResultWriteProtect
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.BrakDostepu,
                .Sciezka = zFolder,
                .Opis = $"Nośnik jest zabezpieczony przed zapisem: {zFolder}"
            }
        Catch ex As IOException
            Return New WynikBlokadyZasobu With {
                .Stan = StanUzyskaniaBlokady.BladWejsciaWyjscia,
                .Sciezka = zFolder,
                .Opis = OpisBledu.Z(ex)
            }
        End Try
    End Function

    Private Shared Function CzyBrakPrawaZapisu(ex As Exception) As Boolean
        Return TypeOf ex Is UnauthorizedAccessException OrElse (TypeOf ex Is IOException AndAlso ex.HResult = HResultWriteProtect)
    End Function

    ''' <summary>
    ''' Uzyskuje blokady dla wielu folderów w jednoznacznej kolejności (alfabetycznie po znormalizowanej ścieżce),
    ''' łącząc duplikaty (wyłączna ma pierwszeństwo przed współdzieloną) i zwalniając już pobrane w razie błędu.
    ''' </summary>
    Public Shared Function SprobujUzyskacWiele(wymagania As IEnumerable(Of (Folder As String, Tryb As TrybBlokadyZasobu))) As WynikWieluBlokadZasobow
        Dim zestaw As New ZestawBlokadZasobow()
        If wymagania Is Nothing Then
            Return New WynikWieluBlokadZasobow With {.Stan = StanUzyskaniaBlokady.Uzyskano, .Zestaw = zestaw}
        End If

        Dim scalone As New Dictionary(Of String, TrybBlokadyZasobu)(StringComparer.OrdinalIgnoreCase)
        For Each w In wymagania
            If String.IsNullOrWhiteSpace(w.Folder) Then
                zestaw.Dispose()
                Return New WynikWieluBlokadZasobow With {
                    .Stan = StanUzyskaniaBlokady.NieprawidlowaSciezka,
                    .Opis = "Nie podano ścieżki folderu zasobu."
                }
            End If
            Dim norm As String
            Try
                norm = ZarzadcaLokalizacji.NormalizujSciezke(w.Folder)
            Catch ex As Exception
                zestaw.Dispose()
                Return New WynikWieluBlokadZasobow With {
                    .Stan = StanUzyskaniaBlokady.NieprawidlowaSciezka,
                    .ProblematycznaSciezka = w.Folder,
                    .Opis = $"Nieprawidłowa ścieżka zasobu: {OpisBledu.Z(ex)}"
                }
            End Try

            Dim istniejacy As TrybBlokadyZasobu
            If scalone.TryGetValue(norm, istniejacy) Then
                If w.Tryb = TrybBlokadyZasobu.Wylaczny Then scalone(norm) = TrybBlokadyZasobu.Wylaczny
            Else
                scalone(norm) = w.Tryb
            End If
        Next

        For Each pozycja In scalone.OrderBy(Function(kv) kv.Key, StringComparer.OrdinalIgnoreCase)
            Dim wynik = SprobujUzyskacSzczegolowo(pozycja.Key, pozycja.Value)
            If Not wynik.CzySukces Then
                zestaw.Dispose()
                Return New WynikWieluBlokadZasobow With {
                    .Stan = wynik.Stan,
                    .ProblematycznaSciezka = wynik.Sciezka,
                    .Opis = wynik.Opis
                }
            End If
            zestaw.Dodaj(wynik.Uchwyt)
        Next

        Return New WynikWieluBlokadZasobow With {
            .Stan = StanUzyskaniaBlokady.Uzyskano,
            .Zestaw = zestaw
        }
    End Function

    ''' <summary>Sprawdza, czy konkretny plik (np. Data.gmdb) nie jest zablokowany przez inny proces.</summary>
    Public Shared Function CzyPlikWolnyDoUsuniecia(sciezkaPliku As String) As Boolean
        If String.IsNullOrWhiteSpace(sciezkaPliku) OrElse Not File.Exists(sciezkaPliku) Then Return True
        Try
            Using fs As New FileStream(sciezkaPliku, FileMode.Open, FileAccess.ReadWrite, FileShare.None)
                Return True
            End Using
        Catch
            Return False
        End Try
    End Function

End Class
