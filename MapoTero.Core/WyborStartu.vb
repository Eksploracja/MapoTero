'Copyright (C) <2026>  MapoTero
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

''' <summary>Sposób pracy wybrany w oknie startowym.</summary>
Public Enum SposobPracy
    ''' <summary>Okno główne: własny wybór warstw, obszaru i pobieranie segmentów (tryb zaawansowany).</summary>
    OknoGlowne = 0
    ''' <summary>Szybki kreator mapy otwierany zaraz po starcie.</summary>
    Kreator = 1
End Enum

''' <summary>
''' Okno wyboru sposobu pracy przy starcie (audyt ER-13): nowy użytkownik widzi dwa wyraźne wejścia - Szybki kreator
''' mapy albo okno główne - zamiast okna z pustą listą warstw, w którym kreator jest jednym z wielu przycisków.
''' </summary>
Public NotInheritable Class WyborStartu

    Private Sub New()
    End Sub

    ''' <summary>
    ''' Wpis w lastsettings.txt. Brak wpisu w pliku starszej wersji oznacza „nie pokazuj”, więc dotychczasowi
    ''' użytkownicy nie zobaczą okna po aktualizacji.
    ''' </summary>
    Public Const NazwaUstawienia As String = "pokaz_wybor_startu"

    ''' <summary>
    ''' Czy pokazać okno wyboru: zawsze przy pierwszym starcie (brak pliku ustawień), później tylko gdy użytkownik
    ''' nie zaznaczył „Nie pokazuj ponownie”. Nigdy w testach bez sieci, bo modalne okno zatrzymałoby testy.
    ''' </summary>
    Public Shared Function CzyPokazac(istniejePlikUstawien As Boolean, pokazWyborStartu As Boolean, trybTestowy As Boolean) As Boolean
        If trybTestowy Then Return False
        If Not istniejePlikUstawien Then Return True
        Return pokazWyborStartu
    End Function

    ''' <summary>Wartość ustawienia <see cref="NazwaUstawienia"/> po zamknięciu okna wyboru.</summary>
    Public Shared Function PokazywacPonownie(niePokazujPonownie As Boolean) As Boolean
        Return Not niePokazujPonownie
    End Function

End Class
