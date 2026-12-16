'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Text

''' <summary>Pojedynczy wiersz zbiorczego raportu wykonania kolejki.</summary>
Public NotInheritable Class PozycjaRaportuKolejki
    Public Property IdZadania As String = ""
    Public Property NazwaZadania As String = ""
    Public Property Stan As StanZadaniaKolejki
    Public Property Komunikat As String = ""
    Public Property NazwaPlikuWyniku As String = ""
    Public Property RozmiarBajty As Long
End Class

''' <summary>Zbiorczy raport wyników po zakończeniu lub przerwaniu przebiegu kolejki.</summary>
Public NotInheritable Class RaportZbiorczyKolejki
    Public Property Gotowe As Integer
    Public Property GotoweZOstrzezeniem As Integer
    Public Property Bledy As Integer
    Public Property WymagajaDecyzji As Integer
    Public Property Wstrzymane As Integer
    Public Property Anulowane As Integer
    Public Property Oczekujace As Integer
    Public Property RozmiarWynikowBajty As Long
    Public Property CzasWykonania As TimeSpan
    Public ReadOnly Property Pozycje As New List(Of PozycjaRaportuKolejki)

    Public ReadOnly Property WymagajaceUwagi As IReadOnlyList(Of PozycjaRaportuKolejki)
        Get
            Return Pozycje.Where(Function(p) p.Stan = StanZadaniaKolejki.Blad OrElse
                                             p.Stan = StanZadaniaKolejki.WymagaDecyzji OrElse
                                             p.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem).ToList()
        End Get
    End Property
End Class

''' <summary>
''' Tworzy czytelny raport zbiorczy kolejki bez wrażliwych ścieżek systemowych, tokenów ani surowych zrzutów wyjątków.
''' </summary>
Public NotInheritable Class GeneratorRaportuKolejki

    Private Sub New()
    End Sub

    Public Shared Function Zbuduj(zadania As IEnumerable(Of DefinicjaZadaniaKolejki),
                                  rozmiaryWynikow As IDictionary(Of String, Long),
                                  czasWykonania As TimeSpan) As RaportZbiorczyKolejki
        Dim raport As New RaportZbiorczyKolejki With {
            .CzasWykonania = If(czasWykonania < TimeSpan.Zero, TimeSpan.Zero, czasWykonania)
        }
        If zadania Is Nothing Then Return raport

        For Each z In zadania
            If z Is Nothing Then Continue For
            Dim rozmiar As Long = 0
            If rozmiaryWynikow IsNot Nothing Then rozmiaryWynikow.TryGetValue(z.Id, rozmiar)

            Dim nazwaPliku = ""
            If z.RodzajOperacji <> RodzajOperacjiKolejki.PobierzSegmenty AndAlso
               z.Eksport IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(z.Eksport.PlikDocelowy) Then
                nazwaPliku = Path.GetFileName(z.Eksport.PlikDocelowy)
            End If

            raport.Pozycje.Add(New PozycjaRaportuKolejki With {
                .IdZadania = z.Id,
                .NazwaZadania = z.Nazwa,
                .Stan = z.Stan,
                .Komunikat = If(z.KomunikatStanu, ""),
                .NazwaPlikuWyniku = nazwaPliku,
                .RozmiarBajty = rozmiar
            })

            Select Case z.Stan
                Case StanZadaniaKolejki.Gotowe
                    raport.Gotowe += 1
                    raport.RozmiarWynikowBajty += rozmiar
                Case StanZadaniaKolejki.GotoweZOstrzezeniem
                    raport.GotoweZOstrzezeniem += 1
                    raport.RozmiarWynikowBajty += rozmiar
                Case StanZadaniaKolejki.Blad
                    raport.Bledy += 1
                Case StanZadaniaKolejki.WymagaDecyzji
                    raport.WymagajaDecyzji += 1
                Case StanZadaniaKolejki.Wstrzymane
                    raport.Wstrzymane += 1
                Case StanZadaniaKolejki.Anulowane
                    raport.Anulowane += 1
                Case StanZadaniaKolejki.Oczekuje
                    raport.Oczekujace += 1
            End Select
        Next

        Return raport
    End Function

    Public Shared Function FormatujTekst(raport As RaportZbiorczyKolejki) As String
        If raport Is Nothing Then Return ""
        Dim sb As New StringBuilder()
        sb.AppendLine("Podsumowanie kolejki zadań MapoTero")
        sb.AppendLine($"Gotowe: {raport.Gotowe}")
        If raport.GotoweZOstrzezeniem > 0 Then sb.AppendLine($"Gotowe z ostrzeżeniem: {raport.GotoweZOstrzezeniem}")
        If raport.Bledy > 0 Then sb.AppendLine($"Zakończone błędem: {raport.Bledy}")
        If raport.WymagajaDecyzji > 0 Then sb.AppendLine($"Wymagające decyzji: {raport.WymagajaDecyzji}")
        If raport.Wstrzymane > 0 Then sb.AppendLine($"Wstrzymane: {raport.Wstrzymane}")
        If raport.Anulowane > 0 Then sb.AppendLine($"Anulowane: {raport.Anulowane}")
        sb.AppendLine($"Czas wykonania: {FormatujCzas(raport.CzasWykonania)}")
        sb.AppendLine($"Rozmiar wyników: {FormatujRozmiar(raport.RozmiarWynikowBajty)}")

        Dim gotowe = raport.Pozycje.Where(Function(p) p.Stan = StanZadaniaKolejki.Gotowe OrElse p.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem).ToList()
        If gotowe.Count > 0 Then
            sb.AppendLine()
            sb.AppendLine("Wyniki:")
            For Each g In gotowe
                Dim plikOpis = If(String.IsNullOrWhiteSpace(g.NazwaPlikuWyniku), "", $" – {g.NazwaPlikuWyniku}")
                sb.AppendLine($"- {g.NazwaZadania}{plikOpis} ({FormatujRozmiar(g.RozmiarBajty)})")
            Next
        End If

        Dim uwagi = raport.WymagajaceUwagi
        If uwagi.Count > 0 Then
            sb.AppendLine()
            sb.AppendLine("Wymagają uwagi:")
            For Each u In uwagi
                sb.AppendLine($"- {u.NazwaZadania} ({RegulyStanuKolejki.OpisStanu(u.Stan)}): {u.Komunikat}")
            Next
        End If
        Return sb.ToString().TrimEnd()
    End Function

    Private Shared Function FormatujCzas(czas As TimeSpan) As String
        If czas.TotalHours >= 1 Then
            Return $"{CInt(Math.Floor(czas.TotalHours))} godz. {czas.Minutes} min"
        End If
        If czas.TotalMinutes >= 1 Then
            Return $"{czas.Minutes} min {czas.Seconds} s"
        End If
        Return $"{czas.Seconds} s"
    End Function

    Private Shared Function FormatujRozmiar(bajty As Long) As String
        If bajty <= 0 Then Return "0 B"
        Dim jednostki = {"B", "KB", "MB", "GB", "TB"}
        Dim wartosc As Double = bajty
        Dim idx = 0
        While wartosc >= 1024.0 AndAlso idx < jednostki.Length - 1
            wartosc /= 1024.0
            idx += 1
        End While
        Return String.Format(CultureInfo.GetCultureInfo("pl-PL"), "{0:0.##} {1}", wartosc, jednostki(idx))
    End Function

End Class
