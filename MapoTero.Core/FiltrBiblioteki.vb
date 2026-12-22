'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Globalization
Imports System.Text

''' <summary>Kryteria wyszukiwania i filtrowania opracowań w bibliotece map.</summary>
Public NotInheritable Class KryteriaFiltruBiblioteki
    Public Property SzukanyTekst As String = ""
    ''' <summary>0 = Sesja, 1 = GotowaMapa, Nothing = wszystkie.</summary>
    Public Property Rodzaj As Integer?
    Public Property Format As String = ""
    Public Property IdLokalizacji As String = ""
    Public Property TylkoDostepne As Boolean
    Public Property UkryjArchiwalne As Boolean = True
    Public Property DataOdUtc As DateTime?
    Public Property DataDoUtc As DateTime?
    Public Property PunktGeo As PunktGeo?
    Public Property ObszarGeo As ProstokatGeo?
End Class

''' <summary>Lekki opis opracowania przekazywany do filtra biblioteki w Core.</summary>
Public NotInheritable Class PozycjaFiltruBiblioteki
    Public Property Nazwa As String = ""
    Public Property WarstwyTekst As String = ""
    Public Property Rodzaj As Integer
    Public Property Format As String = ""
    Public Property IdLokalizacji As String = ""
    Public Property CzyDostepna As Boolean = True
    Public Property CzyArchiwalne As Boolean
    Public Property DataUtc As DateTime
    Public Property ZasiegWgs84 As ProstokatGeo
End Class

''' <summary>Filtrowanie opracowań biblioteki (bez wielkości liter i polskich znaków, filtry przestrzenne).</summary>
Public NotInheritable Class FiltrBiblioteki

    Private Sub New()
    End Sub

    Public Shared Function Pasuje(pozycja As PozycjaFiltruBiblioteki, kryteria As KryteriaFiltruBiblioteki) As Boolean
        If pozycja Is Nothing Then Return False
        If kryteria Is Nothing Then Return True

        If kryteria.UkryjArchiwalne AndAlso pozycja.CzyArchiwalne Then Return False
        If kryteria.TylkoDostepne AndAlso Not pozycja.CzyDostepna Then Return False
        If kryteria.Rodzaj.HasValue AndAlso pozycja.Rodzaj <> kryteria.Rodzaj.Value Then Return False

        If Not String.IsNullOrWhiteSpace(kryteria.Format) AndAlso
           Not String.Equals(pozycja.Format, kryteria.Format.Trim(), StringComparison.OrdinalIgnoreCase) Then
            Return False
        End If

        If Not String.IsNullOrWhiteSpace(kryteria.IdLokalizacji) AndAlso
           Not String.Equals(pozycja.IdLokalizacji, kryteria.IdLokalizacji, StringComparison.OrdinalIgnoreCase) Then
            Return False
        End If

        If kryteria.DataOdUtc.HasValue AndAlso pozycja.DataUtc < kryteria.DataOdUtc.Value Then Return False
        If kryteria.DataDoUtc.HasValue AndAlso pozycja.DataUtc > kryteria.DataDoUtc.Value Then Return False

        If kryteria.PunktGeo.HasValue Then
            If Not pozycja.ZasiegWgs84.Poprawny Then Return False
            Dim p = kryteria.PunktGeo.Value
            If p.Szerokosc < pozycja.ZasiegWgs84.Poludnie OrElse p.Szerokosc > pozycja.ZasiegWgs84.Polnoc OrElse
               p.Dlugosc < pozycja.ZasiegWgs84.Zachod OrElse p.Dlugosc > pozycja.ZasiegWgs84.Wschod Then
                Return False
            End If
        End If

        If kryteria.ObszarGeo.HasValue AndAlso kryteria.ObszarGeo.Value.Poprawny Then
            If Not pozycja.ZasiegWgs84.Poprawny Then Return False
            Dim o = kryteria.ObszarGeo.Value
            If pozycja.ZasiegWgs84.Polnoc < o.Poludnie OrElse pozycja.ZasiegWgs84.Poludnie > o.Polnoc OrElse
               pozycja.ZasiegWgs84.Wschod < o.Zachod OrElse pozycja.ZasiegWgs84.Zachod > o.Wschod Then
                Return False
            End If
        End If

        If Not String.IsNullOrWhiteSpace(kryteria.SzukanyTekst) Then
            Dim igla = Normalizuj(kryteria.SzukanyTekst)
            Dim tekst = Normalizuj(pozycja.Nazwa & " " & pozycja.WarstwyTekst & " " & pozycja.Format)
            If Not tekst.Contains(igla, StringComparison.Ordinal) Then Return False
        End If

        Return True
    End Function

    Public Shared Function Normalizuj(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim rozlozone = tekst.Trim().ToLowerInvariant().Replace("ł"c, "l"c).Normalize(NormalizationForm.FormD)
        Dim sb As New StringBuilder(rozlozone.Length)
        For Each ch In rozlozone
            If CharUnicodeInfo.GetUnicodeCategory(ch) <> UnicodeCategory.NonSpacingMark Then
                sb.Append(ch)
            End If
        Next
        Return sb.ToString().Normalize(NormalizationForm.FormC)
    End Function

    ''' <summary>Zwraca indeks pozycji o podanym IdOpracowania na przefiltrowanej liście lub -1, gdy została ukryta.</summary>
    Public Shared Function ZnajdzIndeksPoId(idOpracowania As String, widoczneId As IReadOnlyList(Of String)) As Integer
        If String.IsNullOrEmpty(idOpracowania) OrElse widoczneId Is Nothing Then Return -1
        For i = 0 To widoczneId.Count - 1
            If String.Equals(widoczneId(i), idOpracowania, StringComparison.Ordinal) Then Return i
        Next
        Return -1
    End Function

End Class
