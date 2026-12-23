'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

''' <summary>Stany zadania w kolejce wykonywania map.</summary>
Public Enum StanZadaniaKolejki
    Oczekuje = 0
    Sprawdzanie = 1
    Pobieranie = 2
    Kontrola = 3
    Eksport = 4
    Zatwierdzanie = 5
    Wstrzymane = 6
    WymagaDecyzji = 7
    Blad = 8
    Gotowe = 9
    GotoweZOstrzezeniem = 10
    Anulowane = 11
End Enum

''' <summary>Sposób zatrzymania kolejki na żądanie użytkownika.</summary>
Public Enum TrybZatrzymaniaKolejki
    PoZadaniu = 0
    PrzerwijIWstrzymaj = 1
End Enum

''' <summary>Reguły przejść między stanami oraz dostępności poleceń kolejki.</summary>
Public NotInheritable Class RegulyStanuKolejki

    Private Sub New()
    End Sub

    Public Shared Function CzyAktywne(stan As StanZadaniaKolejki) As Boolean
        Select Case stan
            Case StanZadaniaKolejki.Sprawdzanie,
                 StanZadaniaKolejki.Pobieranie,
                 StanZadaniaKolejki.Kontrola,
                 StanZadaniaKolejki.Eksport,
                 StanZadaniaKolejki.Zatwierdzanie
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Shared Function CzyZakonczone(stan As StanZadaniaKolejki) As Boolean
        Select Case stan
            Case StanZadaniaKolejki.Gotowe,
                 StanZadaniaKolejki.GotoweZOstrzezeniem,
                 StanZadaniaKolejki.Anulowane
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Shared Function CzyMoznaUruchomic(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Oczekuje
    End Function

    Public Shared Function CzyMoznaWstrzymac(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Oczekuje OrElse CzyAktywne(stan)
    End Function

    Public Shared Function CzyMoznaWznowic(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Wstrzymane OrElse stan = StanZadaniaKolejki.WymagaDecyzji
    End Function

    Public Shared Function CzyMoznaPonowic(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Blad OrElse stan = StanZadaniaKolejki.WymagaDecyzji
    End Function

    Public Shared Function CzyMoznaAnulowac(stan As StanZadaniaKolejki) As Boolean
        Return Not CzyZakonczone(stan)
    End Function

    Public Shared Function CzyMoznaZmienicKolejnosc(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Oczekuje OrElse
               stan = StanZadaniaKolejki.Wstrzymane OrElse
               stan = StanZadaniaKolejki.WymagaDecyzji
    End Function

    Public Shared Function CzyMoznaEdytowac(stan As StanZadaniaKolejki) As Boolean
        Return stan = StanZadaniaKolejki.Oczekuje OrElse
               stan = StanZadaniaKolejki.Wstrzymane OrElse
               stan = StanZadaniaKolejki.WymagaDecyzji OrElse
               stan = StanZadaniaKolejki.Blad
    End Function

    ''' <summary>
    ''' Wyznacza bezpieczny stan zadania po przerwaniu programu (np. awarii lub zamknięciu w trakcie pracy).
    ''' Nigdy nie zwraca stanu aktywnego, aby po restarcie nie uruchamiać pobierania automatycznie.
    ''' </summary>
    Public Shared Function StanPoRestarcie(stanPrzedAwaria As StanZadaniaKolejki) As StanZadaniaKolejki
        Select Case stanPrzedAwaria
            Case StanZadaniaKolejki.Zatwierdzanie
                Return StanZadaniaKolejki.WymagaDecyzji
            Case StanZadaniaKolejki.Sprawdzanie,
                 StanZadaniaKolejki.Pobieranie,
                 StanZadaniaKolejki.Kontrola,
                 StanZadaniaKolejki.Eksport
                Return StanZadaniaKolejki.Wstrzymane
            Case Else
                Return stanPrzedAwaria
        End Select
    End Function

    Public Shared Function CzyMoznaPrzejsc(odStanu As StanZadaniaKolejki, doStanu As StanZadaniaKolejki) As Boolean
        If odStanu = doStanu Then Return True

        Select Case odStanu
            Case StanZadaniaKolejki.Oczekuje
                Return doStanu = StanZadaniaKolejki.Sprawdzanie OrElse
                       doStanu = StanZadaniaKolejki.Wstrzymane OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case StanZadaniaKolejki.Sprawdzanie
                Return doStanu = StanZadaniaKolejki.Pobieranie OrElse
                       doStanu = StanZadaniaKolejki.Kontrola OrElse
                       doStanu = StanZadaniaKolejki.Eksport OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Wstrzymane OrElse
                       doStanu = StanZadaniaKolejki.Blad OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case StanZadaniaKolejki.Pobieranie
                Return doStanu = StanZadaniaKolejki.Kontrola OrElse
                       doStanu = StanZadaniaKolejki.Wstrzymane OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Blad OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case StanZadaniaKolejki.Kontrola
                Return doStanu = StanZadaniaKolejki.Eksport OrElse
                       doStanu = StanZadaniaKolejki.Gotowe OrElse
                       doStanu = StanZadaniaKolejki.GotoweZOstrzezeniem OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Wstrzymane OrElse
                       doStanu = StanZadaniaKolejki.Blad OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case StanZadaniaKolejki.Eksport
                Return doStanu = StanZadaniaKolejki.Zatwierdzanie OrElse
                       doStanu = StanZadaniaKolejki.Wstrzymane OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Blad OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case StanZadaniaKolejki.Zatwierdzanie
                Return doStanu = StanZadaniaKolejki.Gotowe OrElse
                       doStanu = StanZadaniaKolejki.GotoweZOstrzezeniem OrElse
                       doStanu = StanZadaniaKolejki.WymagaDecyzji OrElse
                       doStanu = StanZadaniaKolejki.Blad

            Case StanZadaniaKolejki.Wstrzymane, StanZadaniaKolejki.WymagaDecyzji, StanZadaniaKolejki.Blad
                Return doStanu = StanZadaniaKolejki.Oczekuje OrElse
                       doStanu = StanZadaniaKolejki.Anulowane

            Case Else
                Return False
        End Select
    End Function

    ''' <summary>Nazwa operacji zadania pokazywana w oknie kolejki i w podglądzie serii map.</summary>
    Public Shared Function OpisOperacji(rodzaj As RodzajOperacjiKolejki) As String
        Select Case rodzaj
            Case RodzajOperacjiKolejki.PobierzSegmenty : Return "Pobierz segmenty"
            Case RodzajOperacjiKolejki.EksportujSesje : Return "Eksportuj sesję"
            Case RodzajOperacjiKolejki.PobierzIEksportuj : Return "Pobierz i wyeksportuj"
            Case RodzajOperacjiKolejki.EksportujCad : Return "Eksportuj do CAD"
            Case RodzajOperacjiKolejki.EksportujAtlasPdf : Return "Utwórz atlas PDF"
            Case Else : Return rodzaj.ToString()
        End Select
    End Function

    ''' <summary>
    ''' Opis kolejki, która niczego nie wykonuje. Dawniej okno pokazywało zawsze „Kolejka gotowa.”, także wtedy,
    ''' gdy wszystkie zadania skończyły się błędem.
    ''' </summary>
    Public Shared Function OpisSpoczynku(stany As IEnumerable(Of StanZadaniaKolejki)) As String
        Dim lista = If(stany, Enumerable.Empty(Of StanZadaniaKolejki)()).ToList()
        If lista.Count = 0 Then Return "Kolejka jest pusta."
        If lista.Any(AddressOf CzyAktywne) Then Return "Kolejkę wykonuje inna uruchomiona kopia programu."
        Dim doPoprawy = lista.AsEnumerable().Count(Function(s) s = StanZadaniaKolejki.Blad OrElse s = StanZadaniaKolejki.WymagaDecyzji)
        If doPoprawy > 0 Then Return $"Zadania z błędem lub do decyzji: {doPoprawy}. Powód podaje kolumna ""Szczegóły""."
        Dim oczekujace = lista.AsEnumerable().Count(Function(s) s = StanZadaniaKolejki.Oczekuje)
        If oczekujace > 0 Then Return $"Zadania czekające na uruchomienie: {oczekujace}."
        Dim wstrzymane = lista.AsEnumerable().Count(Function(s) s = StanZadaniaKolejki.Wstrzymane)
        If wstrzymane > 0 Then Return $"Zadania wstrzymane: {wstrzymane}."
        Return "Wszystkie zadania są zakończone."
    End Function

    Public Shared Function OpisStanu(stan As StanZadaniaKolejki) As String
        Select Case stan
            Case StanZadaniaKolejki.Oczekuje : Return "Oczekuje"
            Case StanZadaniaKolejki.Sprawdzanie : Return "Sprawdzanie"
            Case StanZadaniaKolejki.Pobieranie : Return "Pobieranie"
            Case StanZadaniaKolejki.Kontrola : Return "Kontrola"
            Case StanZadaniaKolejki.Eksport : Return "Eksport"
            Case StanZadaniaKolejki.Zatwierdzanie : Return "Zatwierdzanie"
            Case StanZadaniaKolejki.Wstrzymane : Return "Wstrzymane"
            Case StanZadaniaKolejki.WymagaDecyzji : Return "Wymaga decyzji"
            Case StanZadaniaKolejki.Blad : Return "Błąd"
            Case StanZadaniaKolejki.Gotowe : Return "Gotowe"
            Case StanZadaniaKolejki.GotoweZOstrzezeniem : Return "Gotowe z ostrzeżeniem"
            Case StanZadaniaKolejki.Anulowane : Return "Anulowane"
            Case Else : Return stan.ToString()
        End Select
    End Function

End Class
