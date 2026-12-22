'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.Linq

''' <summary>Lekki opis opracowania potrzebny do wyboru i priorytetyzacji zasięgów na mapie.</summary>
Public NotInheritable Class PozycjaZasieguMapy
    Public Property IdOpracowania As String = ""
    Public Property CzyDostepna As Boolean = True
    Public Property ModyfikacjaUtc As DateTime
    Public Property ZasiegWgs84 As ProstokatGeo
End Class

''' <summary>Wynik wyboru zasięgów do narysowania w bieżącym widoku mapy.</summary>
Public NotInheritable Class WynikWyboruZasiegow
    Public Property DoNarysowania As IReadOnlyList(Of PozycjaZasieguMapy) = Array.Empty(Of PozycjaZasieguMapy)()
    Public Property LiczbaWWidoku As Integer
End Class

''' <summary>
''' Czysta logika wyboru, priorytetyzacji i wyszukiwania punktowego zasięgów na mapie biblioteki.
''' </summary>
Public NotInheritable Class WyborZasiegowMapy

    Public Const DomyslnyLimitRysowania As Integer = 300
    ''' <summary>Minimalny rozmiar (w pikselach ekranowych), poniżej którego obrys jest wspierany wyraźnym znacznikiem punktowym.</summary>
    Public Const DomyslnyProgMalegoZasieguPx As Single = 18.0F

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Filtruje rekordy przecinające widok, gwarantuje obecność wybranego opracowania (jeśli jest w widoku)
    ''' i ogranicza liczbę zwracanych obiektów deterministycznie (dostępne przed niedostępnymi, potem nowsze).
    ''' </summary>
    Public Shared Function WybierzDoNarysowania(
        rekordy As IEnumerable(Of PozycjaZasieguMapy),
        widok As ProstokatGeo?,
        idWybranego As String,
        Optional limit As Integer = DomyslnyLimitRysowania) As WynikWyboruZasiegow

        Dim wynik As New WynikWyboruZasiegow()
        If rekordy Is Nothing OrElse limit <= 0 Then Return wynik

        Dim filtrWidoku = widok.HasValue AndAlso widok.Value.Poprawny
        Dim wWidoku As New List(Of PozycjaZasieguMapy)()
        Dim wybrany As PozycjaZasieguMapy = Nothing

        For Each r In rekordy
            If r Is Nothing OrElse Not r.ZasiegWgs84.Poprawny Then Continue For
            If filtrWidoku AndAlso Not CzyPrzecina(r.ZasiegWgs84, widok.Value) Then Continue For

            wWidoku.Add(r)
            If wybrany Is Nothing AndAlso
               Not String.IsNullOrEmpty(idWybranego) AndAlso
               String.Equals(r.IdOpracowania, idWybranego, StringComparison.Ordinal) Then
                wybrany = r
            End If
        Next

        wynik.LiczbaWWidoku = wWidoku.Count
        If wWidoku.Count = 0 Then Return wynik

        Dim posortowane = wWidoku.
            Where(Function(r) wybrany Is Nothing OrElse Not Object.ReferenceEquals(r, wybrany)).
            OrderByDescending(Function(r) r.CzyDostepna).
            ThenByDescending(Function(r) r.ModyfikacjaUtc).
            ThenBy(Function(r) r.IdOpracowania, StringComparer.Ordinal).
            ToList()

        Dim lista As New List(Of PozycjaZasieguMapy)(Math.Min(limit, wWidoku.Count))
        Dim ilePozostalych = If(wybrany IsNot Nothing, Math.Max(0, limit - 1), limit)
        lista.AddRange(posortowane.Take(ilePozostalych))
        If wybrany IsNot Nothing Then
            ' Wybrane opracowanie na końcu, aby w razie nakładania było rysowane na wierzchu.
            lista.Add(wybrany)
        End If

        wynik.DoNarysowania = lista
        Return wynik
    End Function

    ''' <summary>
    ''' Znajduje wszystkie opracowania zawierające wskazany punkt (w całym przekazanym zbiorze),
    ''' posortowane: dostępne najpierw, potem mniejsza powierzchnia, potem nowsze.
    ''' </summary>
    Public Shared Function ZnajdzWPunkcie(
        rekordy As IEnumerable(Of PozycjaZasieguMapy),
        punkt As PunktGeo) As IReadOnlyList(Of PozycjaZasieguMapy)

        Return ZnajdzWTolerancji(rekordy, punkt, 0.0, 0.0)
    End Function

    ''' <summary>
    ''' Znajduje opracowania trafione w punkcie lub w zadanej tolerancji geograficznej (ułatwia klikanie małych map na dużym oddaleniu).
    ''' Trafienia dokładne mają pierwszeństwo przed trafieniami w marginesie tolerancji.
    ''' </summary>
    Public Shared Function ZnajdzWTolerancji(
        rekordy As IEnumerable(Of PozycjaZasieguMapy),
        punkt As PunktGeo,
        tolerancjaSzerokosc As Double,
        tolerancjaDlugosc As Double) As IReadOnlyList(Of PozycjaZasieguMapy)

        If rekordy Is Nothing Then Return Array.Empty(Of PozycjaZasieguMapy)()
        Dim tolLat = Math.Max(0.0, tolerancjaSzerokosc)
        Dim tolLng = Math.Max(0.0, tolerancjaDlugosc)

        Return rekordy.
            Where(Function(r) r IsNot Nothing AndAlso r.ZasiegWgs84.Poprawny AndAlso CzyZawieraPunktZTolerancja(r.ZasiegWgs84, punkt, tolLat, tolLng)).
            OrderByDescending(Function(r) CzyZawieraPunkt(r.ZasiegWgs84, punkt)).
            ThenByDescending(Function(r) r.CzyDostepna).
            ThenBy(Function(r) PowierzchniaStopnie(r.ZasiegWgs84)).
            ThenByDescending(Function(r) r.ModyfikacjaUtc).
            ThenBy(Function(r) r.IdOpracowania, StringComparer.Ordinal).
            ToList()
    End Function

    ''' <summary>Sprawdza, czy obrys na ekranie jest na tyle mały, że powinien otrzymać pomocniczy znacznik punktowy.</summary>
    Public Shared Function CzyMalyNaEkranie(
        szerokoscPx As Single,
        wysokoscPx As Single,
        Optional progPx As Single = DomyslnyProgMalegoZasieguPx) As Boolean

        Return Math.Max(Math.Abs(szerokoscPx), Math.Abs(wysokoscPx)) < progPx
    End Function

    Public Shared Function CzyPrzecina(a As ProstokatGeo, b As ProstokatGeo) As Boolean
        If Not a.Poprawny OrElse Not b.Poprawny Then Return False
        Return a.Polnoc >= b.Poludnie AndAlso a.Poludnie <= b.Polnoc AndAlso
               a.Wschod >= b.Zachod AndAlso a.Zachod <= b.Wschod
    End Function

    Public Shared Function CzyZawieraPunkt(prostokat As ProstokatGeo, punkt As PunktGeo) As Boolean
        If Not prostokat.Poprawny Then Return False
        Return punkt.Szerokosc >= prostokat.Poludnie AndAlso punkt.Szerokosc <= prostokat.Polnoc AndAlso
               punkt.Dlugosc >= prostokat.Zachod AndAlso punkt.Dlugosc <= prostokat.Wschod
    End Function

    Public Shared Function CzyZawieraPunktZTolerancja(
        prostokat As ProstokatGeo,
        punkt As PunktGeo,
        tolerancjaSzerokosc As Double,
        tolerancjaDlugosc As Double) As Boolean

        If Not prostokat.Poprawny Then Return False
        Dim tolLat = Math.Max(0.0, tolerancjaSzerokosc)
        Dim tolLng = Math.Max(0.0, tolerancjaDlugosc)
        Return punkt.Szerokosc >= prostokat.Poludnie - tolLat AndAlso punkt.Szerokosc <= prostokat.Polnoc + tolLat AndAlso
               punkt.Dlugosc >= prostokat.Zachod - tolLng AndAlso punkt.Dlugosc <= prostokat.Wschod + tolLng
    End Function

    Private Shared Function PowierzchniaStopnie(p As ProstokatGeo) As Double
        If Not p.Poprawny Then Return Double.MaxValue
        Return (p.Polnoc - p.Poludnie) * (p.Wschod - p.Zachod)
    End Function

End Class
