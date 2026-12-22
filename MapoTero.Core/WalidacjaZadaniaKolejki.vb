'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic

''' <summary>Wynik walidacji definicji zadania przed dodaniem do kolejki lub wykonaniem.</summary>
Public NotInheritable Class WynikWalidacjiZadania
    Public ReadOnly Property Bledy As New List(Of String)
    Public ReadOnly Property Ostrzezenia As New List(Of String)

    Public ReadOnly Property CzyPoprawne As Boolean
        Get
            Return Bledy.Count = 0
        End Get
    End Property
End Class

''' <summary>Sprawdza poprawność i obsługiwany zakres definicji zadania kolejki.</summary>
Public NotInheritable Class WalidacjaZadaniaKolejki

    Private Sub New()
    End Sub

    Public Shared Function Waliduj(zadanie As DefinicjaZadaniaKolejki,
                                   Optional tylkoWydaniePierwsze As Boolean = True) As WynikWalidacjiZadania
        Dim wynik As New WynikWalidacjiZadania()
        If zadanie Is Nothing Then
            wynik.Bledy.Add("Brak definicji zadania kolejki.")
            Return wynik
        End If

        If String.IsNullOrWhiteSpace(zadanie.Id) Then
            wynik.Bledy.Add("Zadanie nie ma identyfikatora.")
        End If
        If String.IsNullOrWhiteSpace(zadanie.Nazwa) Then
            wynik.Bledy.Add("Podaj nazwę zadania.")
        End If
        If String.IsNullOrWhiteSpace(zadanie.FolderSesji) Then
            wynik.Bledy.Add("Nie wskazano folderu sesji.")
        End If

        Dim zawieraPobieranie = zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty OrElse
                                zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
        Dim zawieraEksport = zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje OrElse
                             zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj OrElse
                             zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad OrElse
                             zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf

        If zawieraPobieranie Then
            If zadanie.Obszar Is Nothing Then
                wynik.Bledy.Add("Brak parametrów obszaru pobierania.")
            Else
                If zadanie.Obszar.XGora <= zadanie.Obszar.XDol OrElse zadanie.Obszar.YPrawy <= zadanie.Obszar.YLewy Then
                    wynik.Bledy.Add("Zasięg obszaru jest pusty lub ma odwrócone współrzędne.")
                End If
                If zadanie.Obszar.PikselMetry <= 0 Then
                    wynik.Bledy.Add("Rozmiar piksela musi być dodatni.")
                End If
                If zadanie.Obszar.BokSegmentuPiksele <= 0 Then
                    wynik.Bledy.Add("Bok segmentu musi być dodatni.")
                End If
            End If

            If zadanie.Warstwy Is Nothing OrElse zadanie.Warstwy.Count = 0 Then
                wynik.Bledy.Add("Wybierz co najmniej jedną warstwę do pobrania.")
            Else
                For i = 0 To zadanie.Warstwy.Count - 1
                    Dim w = zadanie.Warstwy(i)
                    If w Is Nothing OrElse (String.IsNullOrWhiteSpace(w.Nazwa) AndAlso String.IsNullOrWhiteSpace(w.Zbior)) Then
                        wynik.Bledy.Add($"Warstwa nr {i + 1} nie ma określonej nazwy ani zbioru.")
                    End If
                    If w IsNot Nothing AndAlso String.IsNullOrWhiteSpace(w.Adres) Then
                        wynik.Bledy.Add($"Warstwa '{If(String.IsNullOrWhiteSpace(w.Nazwa), w.Zbior, w.Nazwa)}' nie ma adresu serwera map.")
                    End If
                    If w IsNot Nothing AndAlso (w.Krycie < 0 OrElse w.Krycie > 100) Then
                        wynik.Bledy.Add($"Krycie warstwy '{w.Nazwa}' musi mieścić się w zakresie 0–100%.")
                    End If
                Next
            End If

            If zadanie.Pobieranie Is Nothing Then
                wynik.Bledy.Add("Brak parametrów pobierania.")
            Else
                If zadanie.Pobieranie.LiczbaWatkow < 1 Then
                    wynik.Bledy.Add("Liczba wątków pobierania musi wynosić co najmniej 1.")
                End If
                If zadanie.Pobieranie.IloscProb < 1 Then
                    wynik.Bledy.Add("Liczba prób pobierania musi wynosić co najmniej 1.")
                End If
                If tylkoWydaniePierwsze AndAlso zadanie.Pobieranie.Odswiez Then
                    wynik.Bledy.Add("Pełne odświeżanie istniejącej mapy nie jest obsługiwane w pierwszym wydaniu kolejki.")
                End If
            End If
        End If

        If zawieraEksport Then
            If zadanie.Eksport Is Nothing Then
                wynik.Bledy.Add("Brak parametrów eksportu.")
            Else
                If String.IsNullOrWhiteSpace(zadanie.Eksport.PlikDocelowy) Then
                    wynik.Bledy.Add("Nie wskazano pliku docelowego eksportu.")
                End If
                If zadanie.Eksport.PoziomMin > zadanie.Eksport.PoziomMax Then
                    wynik.Bledy.Add("Minimalny poziom powiększenia nie może być większy od maksymalnego.")
                End If
                If zadanie.Eksport.JakoscJpeg < 1 OrElse zadanie.Eksport.JakoscJpeg > 100 Then
                    wynik.Bledy.Add("Jakość JPEG musi mieścić się w zakresie 1–100.")
                End If

                If tylkoWydaniePierwsze Then
                    If zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad OrElse zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf Then
                        wynik.Bledy.Add("Eksport CAD i Atlas PDF nie są obsługiwane w pierwszym wydaniu kolejki.")
                    End If
                    If zadanie.Eksport.Rodzaj <> RodzajEksportu.MBTiles Then
                        wynik.Bledy.Add($"Format eksportu '{zadanie.Eksport.Rodzaj}' nie jest obsługiwany w pierwszym wydaniu kolejki (dostępny jest wyłącznie MBTiles).")
                    End If
                    If zadanie.Eksport.TrybWykonania <> RodzajWykonaniaEksportu.Standardowy Then
                        wynik.Bledy.Add("Wieloskalowy eksport kolejki zostanie dodany w kolejnym wydaniu.")
                    End If
                    If zadanie.Eksport.PolitykaZapisu <> PolitykaZapisuWyniku.TylkoNowePliki Then
                        wynik.Bledy.Add("W pierwszym wydaniu kolejka zapisuje wyłącznie nowe wyniki i nie nadpisuje istniejących plików.")
                    End If
                ElseIf zadanie.Eksport.TrybWykonania <> RodzajWykonaniaEksportu.Standardowy Then
                    If zadanie.StopnieSkali Is Nothing OrElse zadanie.StopnieSkali.Count = 0 Then
                        wynik.Bledy.Add("Eksport wieloskalowy wymaga zdefiniowania co najmniej jednego stopnia skali.")
                    Else
                        For i = 0 To zadanie.StopnieSkali.Count - 1
                            Dim st = zadanie.StopnieSkali(i)
                            If st Is Nothing Then
                                wynik.Bledy.Add($"Stopień skali nr {i + 1} jest pusty.")
                            Else
                                If String.IsNullOrWhiteSpace(st.FolderSesji) Then
                                    wynik.Bledy.Add($"Stopień skali nr {i + 1} nie ma wskazanego folderu sesji.")
                                End If
                                If st.PikselMetry <= 0 Then
                                    wynik.Bledy.Add($"Stopień skali nr {i + 1} musi mieć dodatni rozmiar piksela.")
                                End If
                                If st.PoziomMin > st.PoziomMax Then
                                    wynik.Bledy.Add($"Stopień skali nr {i + 1} ma odwrócony zakres poziomów powiększenia.")
                                End If
                            End If
                        Next
                    End If
                End If
            End If
        End If

        Return wynik
    End Function

End Class
