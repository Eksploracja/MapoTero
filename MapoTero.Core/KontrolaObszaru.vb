Option Strict On
Option Explicit On
Option Infer On

''' <summary>
''' Zabezpieczenia przed ogromnymi zadaniami pobierania: sprawdzenie wpisanych współrzędnych zasięgu
''' i próg liczby segmentów, powyżej którego program pyta o zgodę (ręczne testy 2026-12-11: B7, J21).
''' </summary>
Public Module KontrolaObszaru

    ''' <summary>Powyżej tej liczby segmentów program pyta przed rozpoczęciem pobierania.</summary>
    Public Const ProgPotwierdzeniaSegmentow As Long = 20000

    ''' <summary>Najdłuższy bok zasięgu w metrach (układy płaskie) - Polska ma ok. 700 km, UTM strefa ok. 1000 km.</summary>
    Public Const MaksBokZasieguMetry As Double = 2000000

    ''' <summary>Największa wartość bezwzględna współrzędnej płaskiej (PL-2000 i UTM mieszczą się w 10 000 km).</summary>
    Public Const MaksWspolrzednaMetry As Double = 20000000

    ''' <summary>
    ''' Opis błędu zasięgu wpisanego w oknie współrzędnych albo pusty tekst, gdy zasięg jest dopuszczalny.
    ''' Wcześniej okno przyjmowało np. X = 339990339500 m i program ustawiał biliony segmentów.
    ''' </summary>
    Public Function BladZasieguUkladu(z As Zasieg, geograficzny As Boolean) As String
        If geograficzny Then
            If Math.Abs(z.XDol) > 90 OrElse Math.Abs(z.XGora) > 90 Then
                Return "Szerokość geograficzna (X) musi mieścić się w zakresie od -90 do 90 stopni."
            End If
            If Math.Abs(z.YLewy) > 180 OrElse Math.Abs(z.YPrawy) > 180 Then
                Return "Długość geograficzna (Y) musi mieścić się w zakresie od -180 do 180 stopni."
            End If
            Return ""
        End If
        For Each w In {z.XDol, z.XGora, z.YLewy, z.YPrawy}
            If Math.Abs(w) > MaksWspolrzednaMetry Then
                Return "Współrzędna " & NarzedziaLiczb(w) & " m leży poza zakresem układu współrzędnych - sprawdź, czy nie dopisano cyfr."
            End If
        Next
        If Math.Abs(z.XGora - z.XDol) > MaksBokZasieguMetry OrElse Math.Abs(z.YPrawy - z.YLewy) > MaksBokZasieguMetry Then
            Return "Bok zasięgu przekracza " & (MaksBokZasieguMetry / 1000).ToString("N0", Globalization.CultureInfo.GetCultureInfo("pl-PL")) &
                   " km - zmniejsz obszar."
        End If
        Return ""
    End Function

    ''' <summary>Czy przed pobraniem tylu segmentów trzeba zapytać użytkownika o zgodę.</summary>
    Public Function WymagaPotwierdzenia(liczbaSegmentow As Long) As Boolean
        Return liczbaSegmentow > ProgPotwierdzeniaSegmentow
    End Function

    ''' <summary>Treść pytania przed dużym pobieraniem.</summary>
    Public Function PytanieODuzePobieranie(liczbaSegmentow As Long) As String
        Dim pl = Globalization.CultureInfo.GetCultureInfo("pl-PL")
        Return "Sesja obejmuje " & liczbaSegmentow.ToString("N0", pl) & " segmentów (próg ostrzeżenia: " &
               ProgPotwierdzeniaSegmentow.ToString("N0", pl) & "). Pobieranie może trwać wiele godzin, zająć dziesiątki GB " &
               "na dysku i mocno obciążyć serwer map." & vbCrLf & vbCrLf &
               "Rozpocząć pobieranie? Wybierz Nie, aby zmniejszyć obszar albo zwiększyć rozmiar piksela lub bok segmentu."
    End Function

    Private Function NarzedziaLiczb(w As Double) As String
        Return w.ToString("0.###", Globalization.CultureInfo.InvariantCulture)
    End Function

End Module
