Imports System.IO
Imports MapoTero.Core

''' <summary>Segmenty i parametry sesji pobierania odczytane z folderu z plikiem conf.txt.</summary>
Friend NotInheritable Class SesjaEksportu
    Public Folder As String = ""
    Public Konfiguracja As KonfiguracjaSesji
    Public Siatka As Siatka
    Public Uklad As UkladWspolrzednych = UkladWspolrzednych.PL1992
    Public Zrodlo As ZrodloSegmentow

    ''' <summary>Zbiór map i pierwsza warstwa, np. "ortofotomapa Raster".</summary>
    Public ReadOnly Property Opis As String
        Get
            Return (Konfiguracja.RodzajMapy & " " & Konfiguracja.Warstwy(0)).Trim()
        End Get
    End Property

    ''' <summary>
    ''' Adres serwera: z conf.txt, a w sesjach z poprzednich wersji programu - z pliku zbioru map w katalogu "warstwy".
    ''' </summary>
    Public ReadOnly Property AdresSerwera As String
        Get
            If Konfiguracja.AdresSerwera <> "" Then Return Konfiguracja.AdresSerwera
            Try
                Dim plik = Program.SciezkaZbioruMap(Konfiguracja.RodzajMapy)
                If File.Exists(plik) Then Return PlikWarstw.Wczytaj(plik).Adres
            Catch
            End Try
            Return ""
        End Get
    End Property

    ''' <summary>Odczyt sesji z folderu: conf.txt i lista istniejących segmentów. Nothing i opis błędu, gdy się nie udało.</summary>
    Public Shared Function Odczytaj(folder As String, ByRef blad As String) As SesjaEksportu
        blad = ""
        If String.IsNullOrWhiteSpace(folder) Then
            blad = "W tym folderze nie ma zapisanej sesji MapoTero. Wskaż folder pobranej mapy."
            Return Nothing
        End If
        Dim plik As String = folder & "conf.txt"
        If File.Exists(plik) = False Then
            blad = "W tym folderze nie ma zapisanej sesji MapoTero. Wskaż folder pobranej mapy."
            Return Nothing
        End If
        Dim s As New SesjaEksportu With {.Folder = folder}
        Try
            s.Konfiguracja = KonfiguracjaSesji.Wczytaj(plik, KodowanieSystemowe())
            Dim c = s.Konfiguracja
            s.Uklad = UkladWspolrzednych.ZKodu(c.UkladEpsg)
            s.Siatka = New Siatka(New Zasieg(Wartosc(c.XDol), Wartosc(c.YLewy), Wartosc(c.XGora), Wartosc(c.YPrawy)),
                                  Wartosc(c.RozmiarPiksela), WartoscCalkowita(c.BokSegmentuPx))
        Catch ex As Exception
            blad = "Nie udało się odczytać pliku conf.txt: " & OpisBledu.Z(ex)
            Return Nothing
        End Try
        If Not s.Siatka.Poprawna Then
            blad = "Plik conf.txt zawiera niepoprawne parametry segmentów."
            Return Nothing
        End If
        Dim k = s.Konfiguracja
        Try
            s.Zrodlo = ZrodloSegmentow.ZSesji(folder, k, Siatka.StylZTekstu(If(k.Numeracja = "", Ustawienia.Numeracja, k.Numeracja)), s.Siatka)
        Catch ex As IOException
            blad = OpisBledu.Z(ex)
            Return Nothing
        End Try
        Return s
    End Function

End Class
