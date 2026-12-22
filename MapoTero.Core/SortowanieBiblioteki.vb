'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic

''' <summary>Kolumny tabeli opracowań w zakładce Biblioteka.</summary>
Public Enum KolumnaSortowaniaBiblioteki
    Nazwa = 0
    Format = 1
    Zmodyfikowano = 2
    Rozmiar = 3
    Stan = 4
End Enum

''' <summary>Lekki klucz sortowania pozycji biblioteki bez zależności od WinForms i Silnika.</summary>
Public NotInheritable Class KluczSortowaniaBiblioteki
    Public Property Nazwa As String = ""
    Public Property Format As String = ""
    Public Property ModyfikacjaUtc As DateTime
    Public Property RozmiarBajty As Long
    Public Property Stan As StanLokalizacji
End Class

''' <summary>Logika sortowania listy opracowań w zakładce Biblioteka.</summary>
Public NotInheritable Class SortowanieBiblioteki

    Private Sub New()
    End Sub

    Public Shared Function Porownaj(a As KluczSortowaniaBiblioteki,
                                    b As KluczSortowaniaBiblioteki,
                                    kolumna As KolumnaSortowaniaBiblioteki,
                                    rosnaco As Boolean) As Integer
        If a Is Nothing AndAlso b Is Nothing Then Return 0
        If a Is Nothing Then Return If(rosnaco, -1, 1)
        If b Is Nothing Then Return If(rosnaco, 1, -1)

        Dim porownywacz = StringComparer.CurrentCultureIgnoreCase
        Dim wynik As Integer

        Select Case kolumna
            Case KolumnaSortowaniaBiblioteki.Nazwa
                wynik = porownywacz.Compare(If(a.Nazwa, ""), If(b.Nazwa, ""))
            Case KolumnaSortowaniaBiblioteki.Format
                wynik = porownywacz.Compare(If(a.Format, ""), If(b.Format, ""))
            Case KolumnaSortowaniaBiblioteki.Zmodyfikowano
                wynik = a.ModyfikacjaUtc.CompareTo(b.ModyfikacjaUtc)
            Case KolumnaSortowaniaBiblioteki.Rozmiar
                wynik = a.RozmiarBajty.CompareTo(b.RozmiarBajty)
            Case KolumnaSortowaniaBiblioteki.Stan
                wynik = porownywacz.Compare(
                    LogikaStanuBiblioteki.OpisStanuLokalizacji(a.Stan),
                    LogikaStanuBiblioteki.OpisStanuLokalizacji(b.Stan))
            Case Else
                wynik = porownywacz.Compare(If(a.Nazwa, ""), If(b.Nazwa, ""))
        End Select

        If wynik = 0 AndAlso kolumna <> KolumnaSortowaniaBiblioteki.Nazwa Then
            wynik = porownywacz.Compare(If(a.Nazwa, ""), If(b.Nazwa, ""))
        End If

        Return If(rosnaco, wynik, -wynik)
    End Function

    Public Shared Function Sortuj(Of T)(elementy As IEnumerable(Of T),
                                        kluczSelektor As Func(Of T, KluczSortowaniaBiblioteki),
                                        kolumna As KolumnaSortowaniaBiblioteki,
                                        rosnaco As Boolean) As List(Of T)
        If elementy Is Nothing Then Return New List(Of T)()
        If kluczSelektor Is Nothing Then Throw New ArgumentNullException(NameOf(kluczSelektor))

        Dim para = New List(Of Tuple(Of T, KluczSortowaniaBiblioteki))()
        For Each el In elementy
            para.Add(Tuple.Create(el, kluczSelektor(el)))
        Next
        para.Sort(Function(x, y) Porownaj(x.Item2, y.Item2, kolumna, rosnaco))

        Dim wynik As New List(Of T)(para.Count)
        For Each p In para
            wynik.Add(p.Item1)
        Next
        Return wynik
    End Function

End Class
