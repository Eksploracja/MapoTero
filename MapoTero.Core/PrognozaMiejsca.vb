'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO

''' <summary>Zapotrzebowanie na miejsce dla pojedynczej operacji pobierania i/lub eksportu.</summary>
Public NotInheritable Class ZadanieZapotrzebowaniaMiejsca
    Public Property FolderSesji As String = ""
    Public Property SciezkaPlikuWynikowego As String = ""
    Public Property FolderRoboczy As String = ""
    Public Property NoweSegmentyBajty As Long
    Public Property KaflePomocniczeBajty As Long
    Public Property PlikWynikowyBajty As Long
    Public Property PlikiRoboczeBajty As Long
    Public Property KopiaPodmianyBajty As Long
    Public Property CzyPodmianaIstniejacego As Boolean
End Class

''' <summary>Prognoza wykorzystania miejsca na konkretnym woluminie.</summary>
Public NotInheritable Class WynikPrognozyWoluminu
    Public Property KorzenWoluminu As String = ""
    Public Property WolneMiejsceBajty As Long?
    Public Property SzczytDodatkowegoZapotrzebowaniaBajty As Long
    Public Property PrzewidywanyZapasBajty As Long?
    Public Property CzyNiedobor As Boolean
    Public Property CzyBrakPomiaru As Boolean
    Public Property Opis As String = ""
End Class

''' <summary>
''' Wielowoluminowy kalkulator szczytowego zapotrzebowania na miejsce podczas pobierania, eksportu i zatwierdzania podmiany.
''' </summary>
Public NotInheritable Class PrognozaMiejsca

    Private Sub New()
    End Sub

    Public Shared Function Oblicz(zadanie As ZadanieZapotrzebowaniaMiejsca,
                                  pobierzWolneMiejsce As Func(Of String, Long?)) As List(Of WynikPrognozyWoluminu)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If pobierzWolneMiejsce Is Nothing Then Throw New ArgumentNullException(NameOf(pobierzWolneMiejsce))

        ' Wyznaczamy woluminy dla poszczególnych ról.
        Dim korzenSesji = WyznaczKorzen(zadanie.FolderSesji)
        Dim korzenWyniku = WyznaczKorzen(zadanie.SciezkaPlikuWynikowego)
        Dim korzenRoboczy = WyznaczKorzen(If(String.IsNullOrWhiteSpace(zadanie.FolderRoboczy), zadanie.SciezkaPlikuWynikowego, zadanie.FolderRoboczy))

        Dim wszystkieKorzenie As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If korzenSesji <> "" Then wszystkieKorzenie.Add(korzenSesji)
        If korzenWyniku <> "" Then wszystkieKorzenie.Add(korzenWyniku)
        If korzenRoboczy <> "" Then wszystkieKorzenie.Add(korzenRoboczy)

        Dim wyniki As New List(Of WynikPrognozyWoluminu)()
        For Each korzen In wszystkieKorzenie
            ' Szczyt na etapie 1: pobieranie (segmenty + kafle pomocnicze na woluminie sesji).
            Dim etapPobierania As Long = 0
            If String.Equals(korzen, korzenSesji, StringComparison.OrdinalIgnoreCase) Then
                etapPobierania = Math.Max(0L, zadanie.NoweSegmentyBajty) + Math.Max(0L, zadanie.KaflePomocniczeBajty)
            End If

            ' Szczyt na etapie 2: budowanie wyniku (segmenty/kafle już istnieją + pliki robocze + plik wynikowy).
            Dim etapEksportu As Long = etapPobierania
            If String.Equals(korzen, korzenRoboczy, StringComparison.OrdinalIgnoreCase) Then
                etapEksportu += Math.Max(0L, zadanie.PlikiRoboczeBajty)
            End If
            If String.Equals(korzen, korzenWyniku, StringComparison.OrdinalIgnoreCase) Then
                etapEksportu += Math.Max(0L, zadanie.PlikWynikowyBajty)
            End If

            ' Szczyt na etapie 3: zatwierdzenie podmiany (tymczasowa kopia starego pliku przed jego usunięciem).
            Dim etapPodmiany As Long = etapEksportu
            If zadanie.CzyPodmianaIstniejacego AndAlso String.Equals(korzen, korzenWyniku, StringComparison.OrdinalIgnoreCase) Then
                etapPodmiany += Math.Max(0L, zadanie.KopiaPodmianyBajty)
            End If

            Dim szczyt = Math.Max(etapPobierania, Math.Max(etapEksportu, etapPodmiany))
            Dim wolne = pobierzWolneMiejsce(korzen)

            Dim poz As New WynikPrognozyWoluminu With {
                .KorzenWoluminu = korzen,
                .WolneMiejsceBajty = wolne,
                .SzczytDodatkowegoZapotrzebowaniaBajty = szczyt
            }

            If Not wolne.HasValue Then
                poz.CzyBrakPomiaru = True
                poz.Opis = "Nie udało się ustalić wolnego miejsca."
            Else
                Dim roznica = wolne.Value - szczyt
                poz.PrzewidywanyZapasBajty = roznica
                poz.CzyNiedobor = roznica < 0
                poz.Opis = If(poz.CzyNiedobor, "Przewidywany niedobór miejsca", "Przewidywany zapas miejsca")
            End If

            wyniki.Add(poz)
        Next

        Return wyniki
    End Function

    Private Shared Function WyznaczKorzen(sciezka As String) As String
        If String.IsNullOrWhiteSpace(sciezka) Then Return ""
        Try
            Dim pelna = Path.GetFullPath(sciezka.Trim())
            Dim korzen = Path.GetPathRoot(pelna)
            Return If(korzen, "")
        Catch
            Return ""
        End Try
    End Function

End Class
