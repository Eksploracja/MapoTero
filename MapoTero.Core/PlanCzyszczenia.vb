'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Collections.Generic
Imports System.IO

''' <summary>Kategoria danych odtwarzalnych dopuszczona do ręcznego czyszczenia buforów.</summary>
Public Enum KategoriaCzyszczeniaBufora
    MiniaturyBiblioteki = 0
    GaleriaCache = 1
    KafleWmtsZakonczonychSesji = 2
    PlikiTymczasowe = 3
End Enum

''' <summary>Pojedynczy plik zakwalifikowany do bezpiecznego usunięcia.</summary>
Public NotInheritable Class KandydatDoCzyszczenia
    Public Property PelnaSciezka As String = ""
    Public Property Kategoria As KategoriaCzyszczeniaBufora
    Public Property RozmiarBajty As Long
    Public Property ModyfikacjaUtc As DateTime
    Public Property DozwolonyKatalogBazowy As String = ""
    Public Property Skutek As String = ""
End Class

''' <summary>Wejściowy opis pliku rozpatrywanego przy budowie planu czyszczenia.</summary>
Public NotInheritable Class ZrodloKandydataCzyszczenia
    Public Property PelnaSciezka As String = ""
    Public Property KategoriaPliku As KategoriaPlikuMapy
    Public Property RozmiarBajty As Long
    Public Property ModyfikacjaUtc As DateTime
    Public Property CzyPunktPonownejAnalizy As Boolean
    Public Property CzySesjaZakonczonaINieaktywna As Boolean
End Class

''' <summary>
''' Tworzy plan czyszczenia buforów z twardą ochroną segmentów, sesji, gotowych map, konfiguracji i plików użytkownika.
''' </summary>
Public NotInheritable Class PlanCzyszczenia

    ''' <summary>Plik blokady zasobu tworzony przez BlokadyZasobow (Silnik).</summary>
    Public Const NazwaPlikuBlokady As String = ".mapotero.lock"

    Private Sub New()
    End Sub

    Public Shared Function ZbudujPlan(kandydaci As IEnumerable(Of ZrodloKandydataCzyszczenia),
                                      katalogMiniaturBiblioteki As String,
                                      katalogGaleriiCache As String,
                                      uwzglednijMiniatury As Boolean,
                                      uwzglednijGalerie As Boolean,
                                      uwzglednijKafleWmts As Boolean,
                                      uwzglednijTymczasowe As Boolean) As List(Of KandydatDoCzyszczenia)
        Dim wynik As New List(Of KandydatDoCzyszczenia)()
        If kandydaci Is Nothing Then Return wynik

        Dim bMiniatur = ZarzadcaLokalizacji.NormalizujSciezke(katalogMiniaturBiblioteki)
        Dim bGalerii = ZarzadcaLokalizacji.NormalizujSciezke(katalogGaleriiCache)

        For Each k In kandydaci
            If k Is Nothing OrElse String.IsNullOrWhiteSpace(k.PelnaSciezka) Then Continue For
            If k.CzyPunktPonownejAnalizy Then Continue For

            Dim zPlik = ZarzadcaLokalizacji.NormalizujSciezke(k.PelnaSciezka)
            Dim nazwa = Path.GetFileName(zPlik)
            ' Plik blokady jest otwarty podczas czyszczenia, więc nigdy nie zostałby usunięty i wracałby w każdym planie.
            If nazwa.Equals(NazwaPlikuBlokady, StringComparison.OrdinalIgnoreCase) Then Continue For

            Select Case k.KategoriaPliku
                Case KategoriaPlikuMapy.Biblioteka
                    ' Z folderu biblioteki wolno czyścić wyłącznie katalog miniatur, nigdy biblioteka.sqlite.
                    If uwzglednijMiniatury AndAlso bMiniatur <> "" AndAlso ZarzadcaLokalizacji.CzyZagniezdzona(zPlik, bMiniatur) Then
                        wynik.Add(New KandydatDoCzyszczenia With {
                            .PelnaSciezka = zPlik,
                            .Kategoria = KategoriaCzyszczeniaBufora.MiniaturyBiblioteki,
                            .RozmiarBajty = k.RozmiarBajty,
                            .ModyfikacjaUtc = k.ModyfikacjaUtc,
                            .DozwolonyKatalogBazowy = bMiniatur,
                            .Skutek = "Miniatury zostaną wygenerowane ponownie przy przeglądaniu."
                        })
                    End If

                Case KategoriaPlikuMapy.Galeria
                    ' Zachowujemy plik definicji katalogu (warstwy.json), usuwamy wyłącznie obrazy podglądu.
                    If uwzglednijGalerie AndAlso bGalerii <> "" AndAlso ZarzadcaLokalizacji.CzyZagniezdzona(zPlik, bGalerii) AndAlso
                       Not nazwa.Equals("warstwy.json", StringComparison.OrdinalIgnoreCase) Then
                        wynik.Add(New KandydatDoCzyszczenia With {
                            .PelnaSciezka = zPlik,
                            .Kategoria = KategoriaCzyszczeniaBufora.GaleriaCache,
                            .RozmiarBajty = k.RozmiarBajty,
                            .ModyfikacjaUtc = k.ModyfikacjaUtc,
                            .DozwolonyKatalogBazowy = bGalerii,
                            .Skutek = "Lokalne próbki podglądu galerii zostaną usunięte (pobiorą się ponownie online)."
                        })
                    End If

                Case KategoriaPlikuMapy.KaflePomocnicze
                    If uwzglednijKafleWmts AndAlso k.CzySesjaZakonczonaINieaktywna AndAlso CzyWFolderzeKafleWmts(zPlik) Then
                        Dim katWmts = ZnajdzFolderKafleWmts(zPlik)
                        If katWmts <> "" Then
                            wynik.Add(New KandydatDoCzyszczenia With {
                                .PelnaSciezka = zPlik,
                                .Kategoria = KategoriaCzyszczeniaBufora.KafleWmtsZakonczonychSesji,
                                .RozmiarBajty = k.RozmiarBajty,
                                .ModyfikacjaUtc = k.ModyfikacjaUtc,
                                .DozwolonyKatalogBazowy = katWmts,
                                .Skutek = "Kafle WMTS zostaną usunięte; ponowne użycie będzie wymagało pobrania z serwera."
                            })
                        End If
                    End If

                Case KategoriaPlikuMapy.PlikTymczasowy
                    If uwzglednijTymczasowe AndAlso nazwa.EndsWith(".mapotero.tmp", StringComparison.OrdinalIgnoreCase) Then
                        Dim folderRodzica = ZarzadcaLokalizacji.NormalizujSciezke(Path.GetDirectoryName(zPlik))
                        If folderRodzica <> "" Then
                            wynik.Add(New KandydatDoCzyszczenia With {
                                .PelnaSciezka = zPlik,
                                .Kategoria = KategoriaCzyszczeniaBufora.PlikiTymczasowe,
                                .RozmiarBajty = k.RozmiarBajty,
                                .ModyfikacjaUtc = k.ModyfikacjaUtc,
                                .DozwolonyKatalogBazowy = folderRodzica,
                                .Skutek = "Rozpoznany plik tymczasowy zostanie usunięty."
                            })
                        End If
                    End If

                Case Else
                    ' Segmenty, sesje, gotowe mapy, georeferencja, konfiguracja, stan, nieznane pliki użytkownika – NIGDY.
            End Select
        Next

        Return wynik
    End Function

    Private Shared Function CzyWFolderzeKafleWmts(sciezka As String) As Boolean
        Return ZnajdzFolderKafleWmts(sciezka) <> ""
    End Function

    Private Shared Function ZnajdzFolderKafleWmts(sciezka As String) As String
        Dim folder = Path.GetDirectoryName(sciezka)
        While Not String.IsNullOrEmpty(folder)
            If String.Equals(Path.GetFileName(folder), "_kafle_wmts", StringComparison.OrdinalIgnoreCase) Then
                Return ZarzadcaLokalizacji.NormalizujSciezke(folder)
            End If
            folder = Path.GetDirectoryName(folder)
        End While
        Return ""
    End Function

End Class
