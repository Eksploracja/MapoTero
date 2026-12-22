'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.Text
Imports System.Text.RegularExpressions

Public Enum StatusDiagnostykiWarstwy
    OtrzymanoObraz = 0
    BrakWidocznychDanych = 1
    ProblemKonfiguracji = 2
    BladUslugi = 3
    NieRozstrzygnieto = 4
    Anulowano = 5
End Enum

Public Enum StanKrokuDiagnostyki
    Ok = 0
    Ostrzezenie = 1
    Blad = 2
    Pominieto = 3
End Enum

Public NotInheritable Class KrokDiagnostyki
    Public Property Tytul As String = ""
    Public Property Stan As StanKrokuDiagnostyki = StanKrokuDiagnostyki.Ok
    Public Property CzasMs As Integer?
    Public Property Szczegoly As String = ""
End Class

Public NotInheritable Class ParametryDiagnostykiWarstwy
    Public Property NazwaWyswietlana As String = ""
    Public Property NazwaZbioru As String = ""
    Public Property NazwaWarstwy As String = ""
    Public Property Plik As PlikWarstw
    Public Property Uklad As UkladWspolrzednych = UkladWspolrzednych.PL1992
    Public Property PunktTestowy As PunktXY
    Public Property RozmiarPiksela As Double = 1.0
    Public Property FormatObrazu As String = "png"
    Public Property OpisMiejsca As String = ""
    Public Property JestWewnatrzObszaru As Boolean
    Public Property LimitCapabilitiesSek As Integer = 5
    Public Property LimitProbkiSek As Integer = 10
    Public Property WersjaProgramu As String = ""
End Class

''' <summary>
''' Wynik diagnostyki pojedynczej warstwy wraz z listą kroków i bezpiecznym raportem pozbawionym danych wrażliwych.
''' </summary>
Public NotInheritable Class WynikDiagnostykiWarstwy

    Private Shared ReadOnly WzorzecUrl As New Regex("https?://\S+", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly WzorzecSekretu As New Regex("(token|key|apikey|api_key|auth|secret|password|haslo|sig|signature)=[^&\s]+", RegexOptions.IgnoreCase Or RegexOptions.Compiled)
    Private Shared ReadOnly WzorzecWspolrzednych As New Regex("\b(\d{1,3}[.,]\d{4,}|\d{6,7}([.,]\d{1,4})?)\b", RegexOptions.Compiled)

    Public Property Status As StatusDiagnostykiWarstwy = StatusDiagnostykiWarstwy.NieRozstrzygnieto
    Public Property WersjaProgramu As String = ""
    Public Property RodzajUslugi As TypUslugiMapowej = TypUslugiMapowej.Nieznana
    Public Property WersjaUslugi As String = ""
    Public Property NazwaWarstwy As String = ""
    Public Property NazwaWyswietlana As String = ""
    Public Property Crs As String = ""
    Public Property SkalaOpis As String = ""
    Public Property ZestawMacierzy As String = ""
    Public Property PoziomKafla As String = ""
    Public Property FormatObrazu As String = ""
    Public Property SzerokoscPx As Integer
    Public Property WysokoscPx As Integer
    Public Property KodHttp As Integer?
    Public Property CzasOdpowiedziMs As Integer
    Public Property IgnorujSsl As Boolean
    Public Property OpisUslugiPotwierdzony As Boolean
    Public Property CzyJednolityLubPusty As Boolean
    Public Property Komunikat As String = ""
    Public Property Zalecenie As String = ""
    Public ReadOnly Property Kroki As New List(Of KrokDiagnostyki)()
    Public Property BajtyObrazu As Byte()
    ''' <summary>Nazwa serwera i klucze z adresu warstwy - teksty, których raport nie może zawierać. Nie są pokazywane.</summary>
    Public ReadOnly Property TekstyUkrywane As New List(Of String)()

    Public Function EtykietaStatusu() As String
        Select Case Status
            Case StatusDiagnostykiWarstwy.OtrzymanoObraz : Return "Otrzymano obraz"
            Case StatusDiagnostykiWarstwy.BrakWidocznychDanych : Return "Brak widocznych danych"
            Case StatusDiagnostykiWarstwy.ProblemKonfiguracji : Return "Problem konfiguracji"
            Case StatusDiagnostykiWarstwy.BladUslugi : Return "Błąd usługi"
            Case StatusDiagnostykiWarstwy.Anulowano : Return "Anulowano"
            Case Else : Return "Nie udało się rozstrzygnąć"
        End Select
    End Function

    ''' <summary>
    ''' Buduje tekst raportu diagnostycznego wyłącznie z dozwolonych pól — bez adresów URL, tokenów,
    ''' nagłówków HTTP, surowych wyjątków, ścieżek dyskowych i współrzędnych miejsca testu.
    ''' </summary>
    Public Function GenerujRaportBezpieczny() As String
        Dim sb As New StringBuilder()
        sb.AppendLine("MapoTero – raport diagnostyczny")
        If Not String.IsNullOrWhiteSpace(WersjaProgramu) Then
            sb.AppendLine("Wersja programu: " & WersjaProgramu.Trim())
        End If
        sb.AppendLine()

        Dim usluga = NazwaUslugi() & If(Not String.IsNullOrWhiteSpace(WersjaUslugi), " " & OczyscIdentyfikator(WersjaUslugi), "")
        sb.AppendLine("Rodzaj usługi: " & usluga)
        sb.AppendLine("Warstwa: " & OczyscIdentyfikator(NazwaWarstwy))
        If Not String.IsNullOrWhiteSpace(NazwaWyswietlana) AndAlso Not String.Equals(NazwaWyswietlana, NazwaWarstwy, StringComparison.Ordinal) Then
            sb.AppendLine("Nazwa wyświetlana: " & OczyscIdentyfikator(NazwaWyswietlana))
        End If
        If Not String.IsNullOrWhiteSpace(Crs) Then sb.AppendLine("Układ: " & Crs.Trim())
        If Not String.IsNullOrWhiteSpace(ZestawMacierzy) Then sb.AppendLine("Zestaw macierzy: " & OczyscIdentyfikator(ZestawMacierzy))
        If Not String.IsNullOrWhiteSpace(PoziomKafla) Then sb.AppendLine("Poziom kafla: " & OczyscIdentyfikator(PoziomKafla))
        If Not String.IsNullOrWhiteSpace(SkalaOpis) Then sb.AppendLine("Rozdzielczość/skala: " & SkalaOpis.Trim())
        If SzerokoscPx > 0 AndAlso WysokoscPx > 0 Then
            sb.AppendLine("Rozmiar próbki: " & SzerokoscPx & " × " & WysokoscPx & " px")
        End If
        If Not String.IsNullOrWhiteSpace(FormatObrazu) Then sb.AppendLine("Format: " & OczyscIdentyfikator(FormatObrazu))
        If IgnorujSsl Then sb.AppendLine("Certyfikat SSL: wyłączona weryfikacja w definicji źródła")
        sb.AppendLine()

        sb.AppendLine("Opis usługi: " & If(OpisUslugiPotwierdzony, "potwierdzony", "niepotwierdzony"))
        If KodHttp.HasValue Then sb.AppendLine("Odpowiedź HTTP: " & KodHttp.Value)
        sb.AppendLine("Czas odpowiedzi: " & Math.Max(0, CzasOdpowiedziMs) & " ms")
        sb.AppendLine()
        sb.AppendLine("Wynik: " & EtykietaStatusu())
        If Not String.IsNullOrWhiteSpace(Komunikat) Then sb.AppendLine(OczyscTekstRaportu(Komunikat))
        If Not String.IsNullOrWhiteSpace(Zalecenie) Then sb.AppendLine("Zalecenie: " & OczyscTekstRaportu(Zalecenie))
        Return sb.ToString().TrimEnd()
    End Function

    Private Function NazwaUslugi() As String
        Select Case RodzajUslugi
            Case TypUslugiMapowej.Wms : Return "WMS"
            Case TypUslugiMapowej.Wmts : Return "WMTS"
            Case TypUslugiMapowej.Xyz : Return "XYZ"
            Case TypUslugiMapowej.Tms : Return "TMS"
            Case Else : Return "Nieznana"
        End Select
    End Function

    Private Function OczyscIdentyfikator(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim wynik = MetadaneMapy.MaskujSekrety(tekst.Trim())
        wynik = WzorzecUrl.Replace(wynik, "[ukryty-adres]")
        wynik = MetadaneMapy.UkryjTeksty(wynik, TekstyUkrywane, "[ukryte]")
        wynik = WzorzecSekretu.Replace(wynik, "$1=***")
        Return wynik
    End Function

    Private Function OczyscTekstRaportu(tekst As String) As String
        If String.IsNullOrWhiteSpace(tekst) Then Return ""
        Dim wynik = MetadaneMapy.MaskujSekrety(tekst.Trim())
        wynik = WzorzecUrl.Replace(wynik, "[ukryty-adres]")
        wynik = MetadaneMapy.UkryjTeksty(wynik, TekstyUkrywane, "[ukryte]")
        wynik = WzorzecSekretu.Replace(wynik, "$1=***")
        wynik = WzorzecWspolrzednych.Replace(wynik, "[współrzędna]")
        Return wynik
    End Function
End Class
