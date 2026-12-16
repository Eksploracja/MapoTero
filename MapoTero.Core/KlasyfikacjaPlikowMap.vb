'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO
Imports System.Text.RegularExpressions

''' <summary>Szczegółowa kategoria pojedynczego pliku rozpoznana przez klasyfikator biblioteki.</summary>
Public Enum KategoriaPlikuMapy
    GotoweOpracowanie = 0
    SegmentSesji = 1
    Georeferencja = 2
    KonfiguracjaSesji = 3
    StanSesji = 4
    KaflePomocnicze = 5
    BuforPodkladu = 6
    Galeria = 7
    Biblioteka = 8
    PlikTymczasowy = 9
    Nierozpoznany = 10
End Enum

''' <summary>Grupa rozliczeniowa używana w podsumowaniu zajętości miejsca na dysku.</summary>
Public Enum KategoriaZajetosciDysku
    GotoweMapy = 0
    SegmentySesji = 1
    KaflePomocnicze = 2
    PodkladMapy = 3
    Galeria = 4
    Tymczasowe = 5
    KonfiguracjaIGeoreferencja = 6
    Pozostale = 7
End Enum

''' <summary>Informacje o folderze sesji potrzebne do odróżnienia segmentów od innych rastrów.</summary>
Public NotInheritable Class KontekstSesjiKlasyfikacji
    Public Property SciezkaFolderuSesji As String = ""
    Public Property CzyJestSesja As Boolean
    Public Property Konfiguracja As KonfiguracjaSesji
    Public Property StylNumeracji As StylNumeracji = StylNumeracji.WierszKolumna
    Public Property RozszerzenieSegmentu As String = ""
    Public Property PrefiksSegmentow As String = ""
    Public Property PotwierdzoneEksporty As HashSet(Of String) = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

    Public Shared Function ZFolderu(folderSesji As String,
                                    Optional czyIstniejePlik As Func(Of String, Boolean) = Nothing,
                                    Optional wczytajConf As Func(Of String, KonfiguracjaSesji) = Nothing) As KontekstSesjiKlasyfikacji
        Dim istnieje = If(czyIstniejePlik, New Func(Of String, Boolean)(AddressOf File.Exists))
        Dim zFolder = ZarzadcaLokalizacji.NormalizujSciezke(folderSesji)
        Dim sciezkaConf = Path.Combine(zFolder, "conf.txt")
        Dim wynik As New KontekstSesjiKlasyfikacji With {
            .SciezkaFolderuSesji = zFolder,
            .CzyJestSesja = istnieje(sciezkaConf)
        }
        If Not wynik.CzyJestSesja Then Return wynik

        Dim nazwaFolderu = Path.GetFileName(zFolder)
        wynik.PrefiksSegmentow = If(nazwaFolderu, "")

        If wczytajConf IsNot Nothing Then
            Try
                wynik.Konfiguracja = wczytajConf(sciezkaConf)
            Catch
            End Try
        End If

        If wynik.Konfiguracja IsNot Nothing Then
            wynik.StylNumeracji = Siatka.StylZTekstu(wynik.Konfiguracja.Numeracja)
            wynik.RozszerzenieSegmentu = Wms.RozszerzeniePliku(wynik.Konfiguracja.Format)
        End If

        Return wynik
    End Function
End Class

''' <summary>Rezultat klasyfikacji pojedynczego pliku.</summary>
Public NotInheritable Class WynikKlasyfikacjiPliku
    Public Property Kategoria As KategoriaPlikuMapy
    Public Property KategoriaZajetosci As KategoriaZajetosciDysku
    Public Property CzyChroniony As Boolean
    Public Property CzySporny As Boolean
    Public Property CzyDaneMapowe As Boolean
End Class

''' <summary>
''' Rozpoznaje przeznaczenie plików mapowych, sesji, buforów oraz chroni pliki użytkownika i przypadki sporne.
''' </summary>
Public NotInheritable Class KlasyfikacjaPlikowMap

    Private Shared ReadOnly WzorzecWierszKolumna As New Regex("^.+?_\d{2,}_\d{2,}$", RegexOptions.Compiled)
    Private Shared ReadOnly WzorzecNumerKolejny As New Regex("^.+?_\d+$", RegexOptions.Compiled)

    Private Shared ReadOnly RozszerzeniaGotowychMap As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        ".mbtiles", ".kmz", ".jnx", ".sqlitedb", ".gpkg", ".pdf", ".dxf", ".scr", ".lsp"
    }

    Private Shared ReadOnly RozszerzeniaObrazowSegmentow As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        ".jpg", ".jpeg", ".png", ".tif", ".tiff"
    }

    Private Shared ReadOnly RozszerzeniaGeoreferencji As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        ".tfw", ".tifw", ".jgw", ".pgw", ".wld", ".prj", ".map", ".tab", ".gmi"
    }

    Private Shared ReadOnly PlikiKonfiguracjiSesji As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "conf.txt", "korytarz.txt", "obszar.json"
    }

    Private Shared ReadOnly PlikiStanuSesji As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        "error.txt", "stan_segmentow.json", "koordynaty.txt"
    }

    Private Sub New()
    End Sub

    ''' <summary>Klasyfikuje pojedynczy plik na podstawie ścieżki, folderu nadrzędnego i opcjonalnego kontekstu sesji.</summary>
    Public Shared Function KlasyfikujPlik(sciezkaPliku As String,
                                          Optional kontekstSesji As KontekstSesjiKlasyfikacji = Nothing,
                                          Optional maGeoreferencjeObok As Boolean = False,
                                          Optional sciezkaBuforaPodkladu As String = Nothing,
                                          Optional sciezkaCacheGalerii As String = Nothing,
                                          Optional sciezkaBiblioteki As String = Nothing) As WynikKlasyfikacjiPliku
        If String.IsNullOrWhiteSpace(sciezkaPliku) Then
            Throw New ArgumentException("Ścieżka pliku nie może być pusta.", NameOf(sciezkaPliku))
        End If

        Dim zPlik = ZarzadcaLokalizacji.NormalizujSciezke(sciezkaPliku)
        Dim nazwa = Path.GetFileName(zPlik)
        Dim rozszerzenie = Path.GetExtension(nazwa)

        ' 1. Wydzielone katalogi buforów programu (zawsze przed analizą rozszerzeń).
        If Not String.IsNullOrWhiteSpace(sciezkaBiblioteki) AndAlso ZarzadcaLokalizacji.CzyZagniezdzona(zPlik, sciezkaBiblioteki) Then
            Return UtworzWynik(KategoriaPlikuMapy.Biblioteka, KategoriaZajetosciDysku.Pozostale, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=False)
        End If
        If Not String.IsNullOrWhiteSpace(sciezkaBuforaPodkladu) AndAlso ZarzadcaLokalizacji.CzyZagniezdzona(zPlik, sciezkaBuforaPodkladu) Then
            Return UtworzWynik(KategoriaPlikuMapy.BuforPodkladu, KategoriaZajetosciDysku.PodkladMapy, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=True)
        End If
        If Not String.IsNullOrWhiteSpace(sciezkaCacheGalerii) AndAlso ZarzadcaLokalizacji.CzyZagniezdzona(zPlik, sciezkaCacheGalerii) Then
            Return UtworzWynik(KategoriaPlikuMapy.Galeria, KategoriaZajetosciDysku.Galeria, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=False)
        End If
        If CzyWPodkatalogu(zPlik, "_kafle_wmts") Then
            Return UtworzWynik(KategoriaPlikuMapy.KaflePomocnicze, KategoriaZajetosciDysku.KaflePomocnicze, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=True)
        End If
        If CzyWPodkatalogu(zPlik, "GMap.NET") Then
            Return UtworzWynik(KategoriaPlikuMapy.BuforPodkladu, KategoriaZajetosciDysku.PodkladMapy, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=True)
        End If
        If CzyWPodkatalogu(zPlik, "galeria_cache") Then
            Return UtworzWynik(KategoriaPlikuMapy.Galeria, KategoriaZajetosciDysku.Galeria, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=False)
        End If

        ' 2. Pliki konfiguracji i stanu sesji.
        If PlikiKonfiguracjiSesji.Contains(nazwa) Then
            Return UtworzWynik(KategoriaPlikuMapy.KonfiguracjaSesji, KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=False)
        End If
        If PlikiStanuSesji.Contains(nazwa) Then
            Return UtworzWynik(KategoriaPlikuMapy.StanSesji, KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=False)
        End If

        ' 3. Potwierdzony wynik eksportu ma pierwszeństwo przed heurystykami nazw.
        If kontekstSesji?.PotwierdzoneEksporty IsNot Nothing AndAlso kontekstSesji.PotwierdzoneEksporty.Contains(zPlik) Then
            Return UtworzWynik(KategoriaPlikuMapy.GotoweOpracowanie, KategoriaZajetosciDysku.GotoweMapy, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=True)
        End If

        ' 4. Pliki georeferencji towarzyszące segmentom lub arkuszom.
        If RozszerzeniaGeoreferencji.Contains(rozszerzenie) Then
            Return UtworzWynik(KategoriaPlikuMapy.Georeferencja, KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=False)
        End If

        ' 5. Gotowe formaty opracowań mapowych (jednoznaczne rozszerzenia).
        If RozszerzeniaGotowychMap.Contains(rozszerzenie) Then
            Return UtworzWynik(KategoriaPlikuMapy.GotoweOpracowanie, KategoriaZajetosciDysku.GotoweMapy, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=True)
        End If

        ' 6. Obrazy rastrowe (JPG/PNG/TIFF): rozróżniamy segmenty sesji, arkusze GeoTIFF i prywatne rastry użytkownika.
        If RozszerzeniaObrazowSegmentow.Contains(rozszerzenie) Then
            If kontekstSesji IsNot Nothing AndAlso kontekstSesji.CzyJestSesja Then
                If CzyPasujeDoSegmentuSesji(nazwa, kontekstSesji) Then
                    Return UtworzWynik(KategoriaPlikuMapy.SegmentSesji, KategoriaZajetosciDysku.SegmentySesji, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=True)
                End If

                ' Pułapka z TIFF: w folderze sesji plik TIFF niepasujący do numeracji segmentów może być scalonym arkuszem lub prywatnym rastrem.
                If rozszerzenie.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozszerzenie.Equals(".tiff", StringComparison.OrdinalIgnoreCase) Then
                    Return UtworzWynik(KategoriaPlikuMapy.Nierozpoznany, KategoriaZajetosciDysku.Pozostale, czyChroniony:=True, czySporny:=True, czyDaneMapowe:=False)
                End If
            Else
                ' Poza sesją TIFF z georeferencją traktujemy jako gotowe opracowanie (GeoTIFF); bez georeferencji jako przypadek sporny do sprawdzenia metadanymi.
                If (rozszerzenie.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozszerzenie.Equals(".tiff", StringComparison.OrdinalIgnoreCase)) AndAlso maGeoreferencjeObok Then
                    Return UtworzWynik(KategoriaPlikuMapy.GotoweOpracowanie, KategoriaZajetosciDysku.GotoweMapy, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=True)
                End If
                If rozszerzenie.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozszerzenie.Equals(".tiff", StringComparison.OrdinalIgnoreCase) Then
                    Return UtworzWynik(KategoriaPlikuMapy.Nierozpoznany, KategoriaZajetosciDysku.Pozostale, czyChroniony:=True, czySporny:=True, czyDaneMapowe:=False)
                End If
            End If
        End If

        ' 7. Rozpoznane pliki tymczasowe MapoTero (np. .mapotero.tmp).
        If nazwa.EndsWith(".mapotero.tmp", StringComparison.OrdinalIgnoreCase) Then
            Return UtworzWynik(KategoriaPlikuMapy.PlikTymczasowy, KategoriaZajetosciDysku.Tymczasowe, czyChroniony:=False, czySporny:=False, czyDaneMapowe:=False)
        End If

        ' 8. Wszystko inne jest chronionym plikiem użytkownika.
        Return UtworzWynik(KategoriaPlikuMapy.Nierozpoznany, KategoriaZajetosciDysku.Pozostale, czyChroniony:=True, czySporny:=False, czyDaneMapowe:=False)
    End Function

    ''' <summary>Sprawdza, czy nazwa pliku pasuje do segmentu sesji (wg konfiguracji lub standardowych wzorców MapoTero).</summary>
    Public Shared Function CzyPasujeDoSegmentuSesji(nazwaPliku As String, kontekst As KontekstSesjiKlasyfikacji) As Boolean
        If String.IsNullOrWhiteSpace(nazwaPliku) OrElse kontekst Is Nothing OrElse Not kontekst.CzyJestSesja Then
            Return False
        End If

        Dim rozsz = Path.GetExtension(nazwaPliku)
        If Not RozszerzeniaObrazowSegmentow.Contains(rozsz) Then Return False

        ' Jeśli conf.txt określa format segmentu, niezgodne rozszerzenie (np. .tif przy sesji .jpg) nie jest segmentem.
        If Not String.IsNullOrWhiteSpace(kontekst.RozszerzenieSegmentu) Then
            Dim oczekiwane = kontekst.RozszerzenieSegmentu
            If Not oczekiwane.StartsWith("."c) Then oczekiwane = "." & oczekiwane
            Dim czyJpgOba = (oczekiwane.Equals(".jpg", StringComparison.OrdinalIgnoreCase) OrElse oczekiwane.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)) AndAlso
                            (rozsz.Equals(".jpg", StringComparison.OrdinalIgnoreCase) OrElse rozsz.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            Dim czyTifOba = (oczekiwane.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse oczekiwane.Equals(".tiff", StringComparison.OrdinalIgnoreCase)) AndAlso
                            (rozsz.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozsz.Equals(".tiff", StringComparison.OrdinalIgnoreCase))
            If Not rozsz.Equals(oczekiwane, StringComparison.OrdinalIgnoreCase) AndAlso Not czyJpgOba AndAlso Not czyTifOba Then
                Return False
            End If
        End If

        Dim baza = Path.GetFileNameWithoutExtension(nazwaPliku)
        If Not String.IsNullOrWhiteSpace(kontekst.PrefiksSegmentow) Then
            Dim prefiks = kontekst.PrefiksSegmentow & "_"
            If baza.StartsWith(prefiks, StringComparison.OrdinalIgnoreCase) Then
                Dim ogon = baza.Substring(prefiks.Length)
                If CzyOgonPasujeDoStylu(ogon, kontekst.StylNumeracji) Then Return True
            End If
        End If

        Select Case kontekst.StylNumeracji
            Case StylNumeracji.WierszKolumna
                Return WzorzecWierszKolumna.IsMatch(baza)
            Case StylNumeracji.Kolejny, StylNumeracji.KolejnyDwucyfrowy
                Return WzorzecNumerKolejny.IsMatch(baza) OrElse WzorzecWierszKolumna.IsMatch(baza)
            Case Else
                Return WzorzecWierszKolumna.IsMatch(baza) OrElse WzorzecNumerKolejny.IsMatch(baza)
        End Select
    End Function

    Private Shared Function CzyOgonPasujeDoStylu(ogon As String, styl As StylNumeracji) As Boolean
        If String.IsNullOrEmpty(ogon) Then Return False
        Select Case styl
            Case StylNumeracji.WierszKolumna
                Dim czesci = ogon.Split("_"c)
                Return czesci.Length = 2 AndAlso CzySameCyfry(czesci(0)) AndAlso CzySameCyfry(czesci(1))
            Case StylNumeracji.Kolejny, StylNumeracji.KolejnyDwucyfrowy
                Return CzySameCyfry(ogon)
            Case Else
                Return False
        End Select
    End Function

    Private Shared Function CzySameCyfry(tekst As String) As Boolean
        If String.IsNullOrEmpty(tekst) Then Return False
        For Each ch In tekst
            If ch < "0"c OrElse ch > "9"c Then Return False
        Next
        Return True
    End Function

    Private Shared Function CzyWPodkatalogu(sciezkaPliku As String, nazwaPodkatalogu As String) As Boolean
        Dim folder = Path.GetDirectoryName(sciezkaPliku)
        While Not String.IsNullOrEmpty(folder)
            Dim nazwaFolderu = Path.GetFileName(folder)
            If String.Equals(nazwaFolderu, nazwaPodkatalogu, StringComparison.OrdinalIgnoreCase) Then
                Return True
            End If
            folder = Path.GetDirectoryName(folder)
        End While
        Return False
    End Function

    Private Shared Function UtworzWynik(kat As KategoriaPlikuMapy,
                                        zajetosc As KategoriaZajetosciDysku,
                                        czyChroniony As Boolean,
                                        czySporny As Boolean,
                                        czyDaneMapowe As Boolean) As WynikKlasyfikacjiPliku
        Return New WynikKlasyfikacjiPliku With {
            .Kategoria = kat,
            .KategoriaZajetosci = zajetosc,
            .CzyChroniony = czyChroniony,
            .CzySporny = czySporny,
            .CzyDaneMapowe = czyDaneMapowe
        }
    End Function

End Class
