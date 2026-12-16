'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Linq

''' <summary>
''' Reguły zależności pomiędzy zadaniami kolejki (np. jedno pobranie segmentów i wiele niezależnych eksportów).
''' </summary>
Public NotInheritable Class ZaleznosciZadan

    Private Sub New()
    End Sub

    Public Shared Function CzyTworzyCykl(zadania As IEnumerable(Of DefinicjaZadaniaKolejki),
                                         idZadania As String,
                                         idRodzica As String) As Boolean
        If String.IsNullOrWhiteSpace(idZadania) OrElse String.IsNullOrWhiteSpace(idRodzica) Then Return False
        If String.Equals(idZadania, idRodzica, StringComparison.Ordinal) Then Return True
        If zadania Is Nothing Then Return False

        Dim mapa = zadania.Where(Function(z) z IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(z.Id)) _
                          .ToDictionary(Function(z) z.Id, Function(z) z.IdZadaniaNadrzednego, StringComparer.Ordinal)

        Dim odwiedzone As New HashSet(Of String)(StringComparer.Ordinal) From {idZadania}
        Dim biezacy = idRodzica
        While Not String.IsNullOrWhiteSpace(biezacy)
            If Not odwiedzone.Add(biezacy) Then Return True
            Dim nastepny As String = Nothing
            If Not mapa.TryGetValue(biezacy, nastepny) Then Exit While
            biezacy = nastepny
        End While
        Return False
    End Function

    Public Shared Function CzyRodzicGotowy(zadania As IEnumerable(Of DefinicjaZadaniaKolejki),
                                           zadanie As DefinicjaZadaniaKolejki) As Boolean
        If zadanie Is Nothing Then Return False
        If String.IsNullOrWhiteSpace(zadanie.IdZadaniaNadrzednego) Then Return True
        If zadania Is Nothing Then Return False

        Dim rodzic = zadania.FirstOrDefault(Function(z) z IsNot Nothing AndAlso
                                                        String.Equals(z.Id, zadanie.IdZadaniaNadrzednego, StringComparison.Ordinal))
        If rodzic Is Nothing Then Return False
        Return rodzic.Stan = StanZadaniaKolejki.Gotowe OrElse
               rodzic.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem
    End Function

    Public Shared Function CzyRodzicZablokowany(zadania As IEnumerable(Of DefinicjaZadaniaKolejki),
                                                zadanie As DefinicjaZadaniaKolejki) As Boolean
        If zadanie Is Nothing OrElse String.IsNullOrWhiteSpace(zadanie.IdZadaniaNadrzednego) Then Return False
        If zadania Is Nothing Then Return True

        Dim rodzic = zadania.FirstOrDefault(Function(z) z IsNot Nothing AndAlso
                                                        String.Equals(z.Id, zadanie.IdZadaniaNadrzednego, StringComparison.Ordinal))
        If rodzic Is Nothing Then Return True
        Return rodzic.Stan = StanZadaniaKolejki.Blad OrElse
               rodzic.Stan = StanZadaniaKolejki.WymagaDecyzji OrElse
               rodzic.Stan = StanZadaniaKolejki.Wstrzymane OrElse
               rodzic.Stan = StanZadaniaKolejki.Anulowane
    End Function

    Public Shared Function CzyMoznaPrzesunac(zadania As IList(Of DefinicjaZadaniaKolejki),
                                             idZadania As String,
                                             docelowyIndeks As Integer) As Boolean
        If zadania Is Nothing OrElse docelowyIndeks < 0 OrElse docelowyIndeks >= zadania.Count Then Return False
        Dim staryIndeks = -1
        For i = 0 To zadania.Count - 1
            If String.Equals(zadania(i).Id, idZadania, StringComparison.Ordinal) Then
                staryIndeks = i
                Exit For
            End If
        Next
        If staryIndeks < 0 OrElse staryIndeks = docelowyIndeks Then Return False

        Dim przenoszone = zadania(staryIndeks)
        If Not RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(przenoszone.Stan) Then Return False

        Dim poZmianie = zadania.ToList()
        poZmianie.RemoveAt(staryIndeks)
        poZmianie.Insert(docelowyIndeks, przenoszone)

        If Not String.IsNullOrWhiteSpace(przenoszone.IdZadaniaNadrzednego) Then
            Dim idxRodzica = poZmianie.FindIndex(Function(z) String.Equals(z.Id, przenoszone.IdZadaniaNadrzednego, StringComparison.Ordinal))
            If idxRodzica >= 0 AndAlso docelowyIndeks <= idxRodzica Then Return False
        End If

        For i = 0 To poZmianie.Count - 1
            If String.Equals(poZmianie(i).IdZadaniaNadrzednego, przenoszone.Id, StringComparison.Ordinal) AndAlso i <= docelowyIndeks Then
                Return False
            End If
        Next

        Return True
    End Function

    Public Shared Function ZadaniaZalezne(zadania As IEnumerable(Of DefinicjaZadaniaKolejki),
                                          idRodzica As String) As List(Of DefinicjaZadaniaKolejki)
        If zadania Is Nothing OrElse String.IsNullOrWhiteSpace(idRodzica) Then Return New List(Of DefinicjaZadaniaKolejki)()
        Return zadania.Where(Function(z) z IsNot Nothing AndAlso
                                         String.Equals(z.IdZadaniaNadrzednego, idRodzica, StringComparison.Ordinal)).ToList()
    End Function

End Class
