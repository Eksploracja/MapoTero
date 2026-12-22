'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization

''' <summary>
''' Przenośny szablon serii zadań (<c>*.mapotero-seria.json</c>), bez danych uwierzytelniających,
''' historii wykonania, lokalnych ścieżek wynikowych ani zgody na nadpisanie plików.
''' </summary>
Public NotInheritable Class ZapisanaSeriaMap

    Public Const AktualnaWersjaSchematu As Integer = 1
    Public Const RozszerzeniePliku As String = ".mapotero-seria.json"

    Public Property WersjaSchematu As Integer = AktualnaWersjaSchematu
    Public Property Nazwa As String = ""
    Public Property Opis As String = ""
    Public Property TrybSerii As String = "WieleStylow"
    Public Property Style As New List(Of PozycjaStyluSerii)
    Public Property Formaty As New List(Of ParametryEksportuKolejki)

    Private Shared ReadOnly _opcjeJson As New JsonSerializerOptions With {
        .WriteIndented = True,
        .PropertyNameCaseInsensitive = True
    }

    Shared Sub New()
        _opcjeJson.Converters.Add(New JsonStringEnumConverter())
    End Sub

    Public Function DoJson() As String
        Dim oczyszczona = KopiaBezDanychLokalnych()
        Return JsonSerializer.Serialize(oczyszczona, _opcjeJson)
    End Function

    Public Shared Function ZJson(json As String) As ZapisanaSeriaMap
        If String.IsNullOrWhiteSpace(json) Then
            Throw New ArgumentException("Pusty plik zapisanej serii map.", NameOf(json))
        End If
        Dim seria = JsonSerializer.Deserialize(Of ZapisanaSeriaMap)(json, _opcjeJson)
        If seria Is Nothing Then
            Throw New InvalidOperationException("Nie udało się odczytać zapisanej serii map.")
        End If
        Return seria.KopiaBezDanychLokalnych()
    End Function

    Public Sub ZapiszDoPliku(sciezka As String)
        If String.IsNullOrWhiteSpace(sciezka) Then Throw New ArgumentException("Podaj ścieżkę pliku.", NameOf(sciezka))
        Dim folder = Path.GetDirectoryName(Path.GetFullPath(sciezka))
        If Not String.IsNullOrEmpty(folder) Then Directory.CreateDirectory(folder)
        File.WriteAllText(sciezka, DoJson(), New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False))
    End Sub

    Public Shared Function WczytajZPliku(sciezka As String) As ZapisanaSeriaMap
        If String.IsNullOrWhiteSpace(sciezka) OrElse Not File.Exists(sciezka) Then
            Throw New FileNotFoundException("Nie znaleziono pliku zapisanej serii.", sciezka)
        End If
        Return ZJson(File.ReadAllText(sciezka, Encoding.UTF8))
    End Function

    Private Function KopiaBezDanychLokalnych() As ZapisanaSeriaMap
        Dim k As New ZapisanaSeriaMap With {
            .WersjaSchematu = WersjaSchematu,
            .Nazwa = If(Nazwa, ""),
            .Opis = If(Opis, ""),
            .TrybSerii = If(String.IsNullOrWhiteSpace(TrybSerii), "WieleStylow", TrybSerii)
        }
        If Style IsNot Nothing Then
            For Each s In Style
                If s Is Nothing Then Continue For
                Dim sk = s.Kopia()
                sk.Eksport.PlikDocelowy = ""
                sk.Eksport.SladArkusza = Nothing
                sk.Eksport.Metadane = Nothing
                sk.Eksport.NakladkiWektorowe.Clear()
                sk.Eksport.NakladkiSesji.Clear()
                sk.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
                k.Style.Add(sk)
            Next
        End If
        If Formaty IsNot Nothing Then
            For Each f In Formaty
                If f Is Nothing Then Continue For
                Dim fk = f.Kopia()
                fk.PlikDocelowy = ""
                fk.SladArkusza = Nothing
                fk.Metadane = Nothing
                fk.NakladkiWektorowe.Clear()
                fk.NakladkiSesji.Clear()
                fk.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
                k.Formaty.Add(fk)
            Next
        End If
        Return k
    End Function

End Class
