'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.Json
Imports System.Threading
Imports MapoTero.Core

''' <summary>Jednorazowe zlecenie wyczyszczenia bufora GMap.NET przy następnym uruchomieniu programu.</summary>
Public NotInheritable Class ZlecenieCzyszczeniaGMap
    Public Property FolderBufora As String = ""
    Public Property DataZleceniaUtc As DateTime = DateTime.UtcNow
End Class

''' <summary>Podsumowanie wykonania operacji czyszczenia buforów.</summary>
Public NotInheritable Class WynikCzyszczeniaBuforow
    Public Property UsunietePliki As Integer
    Public Property UsunieteBajty As Long
    Public Property PominietePliki As Integer
    Public Property BlednePliki As Integer
    Public Property Anulowano As Boolean
    Public Property Komunikaty As New List(Of String)()
End Class

''' <summary>
''' Bezpieczne czyszczenie rozpoznanych danych pomocniczych oraz obsługa zlecenia czyszczenia bufora GMap.NET przy starcie.
''' </summary>
Public NotInheritable Class CzyszczenieBuforow

    Private Const NazwaPlikuZleceniaGMap As String = "gmap_wyczysc_przy_starcie.json"

    Private Sub New()
    End Sub

    ''' <summary>Przygotowuje plan czyszczenia z bieżącego raportu skanu, nigdy na podstawie nieaktualnego indeksu.</summary>
    Public Shared Function PrzygotujPlan(raport As RaportSkanowaniaMap,
                                         katalogMiniaturBiblioteki As String,
                                         katalogGaleriiCache As String,
                                         uwzglednijMiniatury As Boolean,
                                         uwzglednijGalerie As Boolean,
                                         uwzglednijKafleWmts As Boolean,
                                         uwzglednijTymczasowe As Boolean,
                                         Optional czySesjaZakonczonaINieaktywna As Func(Of String, Boolean) = Nothing,
                                         Optional korzenWoluminu As String = "") As List(Of KandydatDoCzyszczenia)
        If raport Is Nothing Then Throw New ArgumentNullException(NameOf(raport))

        Dim filtrKorzenia = NormalizujKorzenWoluminu(korzenWoluminu)
        Dim sesjeZakonczone = If(czySesjaZakonczonaINieaktywna, Function(s As String) CzySesjaZakonczonaDomyslnie(s))
        Dim mapaSesji As New Dictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)

        Dim zrodla As New List(Of ZrodloKandydataCzyszczenia)(raport.Pliki.Count)
        For Each f In raport.Pliki
            If filtrKorzenia <> "" AndAlso Not String.Equals(NormalizujKorzenWoluminu(f.PelnaSciezka), filtrKorzenia, StringComparison.OrdinalIgnoreCase) Then
                Continue For
            End If

            Dim czyZakonczona As Boolean = False
            If f.Klasyfikacja.Kategoria = KategoriaPlikuMapy.KaflePomocnicze Then
                Dim folderSesji = ZnajdzNadrzednyFolderSesji(f.PelnaSciezka)
                If folderSesji <> "" Then
                    If Not mapaSesji.TryGetValue(folderSesji, czyZakonczona) Then
                        czyZakonczona = sesjeZakonczone(folderSesji)
                        mapaSesji(folderSesji) = czyZakonczona
                    End If
                End If
            End If

            zrodla.Add(New ZrodloKandydataCzyszczenia With {
                .PelnaSciezka = f.PelnaSciezka,
                .KategoriaPliku = f.Klasyfikacja.Kategoria,
                .RozmiarBajty = f.RozmiarBajty,
                .ModyfikacjaUtc = f.OstatniaModyfikacjaUtc,
                .CzyPunktPonownejAnalizy = False,
                .CzySesjaZakonczonaINieaktywna = czyZakonczona
            })
        Next

        Return PlanCzyszczenia.ZbudujPlan(
            zrodla,
            katalogMiniaturBiblioteki,
            katalogGaleriiCache,
            uwzglednijMiniatury,
            uwzglednijGalerie,
            uwzglednijKafleWmts,
            uwzglednijTymczasowe)
    End Function

    ''' <summary>
    ''' Wylicza rozmiar domyślnego planu czyszczenia („Do oczyszczenia”) dla wskazanego woluminu
    ''' zgodnie z domyślnymi regułami okna czyszczenia (miniatury + galeria_cache, bez _kafle_wmts i tymczasowych).
    ''' </summary>
    Public Shared Function ObliczRozmiarDomyslnegoPlanu(raport As RaportSkanowaniaMap,
                                                        katalogMiniaturBiblioteki As String,
                                                        katalogGaleriiCache As String,
                                                        Optional korzenWoluminu As String = "") As Long
        If raport Is Nothing Then Return 0L
        Dim plan = PrzygotujPlan(
            raport,
            katalogMiniaturBiblioteki,
            katalogGaleriiCache,
            uwzglednijMiniatury:=True,
            uwzglednijGalerie:=True,
            uwzglednijKafleWmts:=False,
            uwzglednijTymczasowe:=False,
            korzenWoluminu:=korzenWoluminu)
        Return plan.Sum(Function(p) p.RozmiarBajty)
    End Function

    Public Shared Function NormalizujKorzenWoluminu(sciezka As String) As String
        If String.IsNullOrWhiteSpace(sciezka) Then Return ""
        Dim trimmed = sciezka.Trim()
        If trimmed.Length = 2 AndAlso trimmed(1) = ":"c Then
            Return trimmed.ToUpperInvariant() & Path.DirectorySeparatorChar
        End If
        Try
            Dim korzen = Path.GetPathRoot(Path.GetFullPath(trimmed))
            If String.IsNullOrEmpty(korzen) Then Return ""
            If korzen.Length = 2 AndAlso korzen(1) = ":"c Then
                korzen &= Path.DirectorySeparatorChar
            End If
            Return korzen
        Catch
            Return ""
        End Try
    End Function

    ''' <summary>Wykonuje zatwierdzony plan czyszczenia z ponowną weryfikacją każdego pliku tuż przed usunięciem.</summary>
    Public Shared Function WykonajPlan(plan As IEnumerable(Of KandydatDoCzyszczenia),
                                       Optional aktywneFolderySesji As ISet(Of String) = Nothing,
                                       Optional ct As CancellationToken = Nothing) As WynikCzyszczeniaBuforow
        Dim wynik As New WynikCzyszczeniaBuforow()
        If plan Is Nothing Then Return wynik

        Dim uchwytyBlokad As New Dictionary(Of String, UchwytBlokadyZasobu)(StringComparer.OrdinalIgnoreCase)
        ' Jeden komunikat na zajęty folder - przy tysiącach kafli powtarzałby się dla każdego pliku.
        Dim odmowyBlokad As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Try
            For Each k In plan
                If ct.IsCancellationRequested Then
                    wynik.Anulowano = True
                    Exit For
                End If
                If k Is Nothing OrElse String.IsNullOrWhiteSpace(k.PelnaSciezka) OrElse String.IsNullOrWhiteSpace(k.DozwolonyKatalogBazowy) Then
                    wynik.PominietePliki += 1
                    Continue For
                End If

                Dim sciezka = ZarzadcaLokalizacji.NormalizujSciezke(k.PelnaSciezka)
                Dim baza = ZarzadcaLokalizacji.NormalizujSciezke(k.DozwolonyKatalogBazowy)

                ' 1. Ponowna kontrola przynależności do dozwolonego katalogu i braku aktywnej sesji.
                If Not ZarzadcaLokalizacji.CzyZagniezdzona(sciezka, baza) Then
                    wynik.PominietePliki += 1
                    Continue For
                End If
                If aktywneFolderySesji IsNot Nothing AndAlso aktywneFolderySesji.Any(Function(a) ZarzadcaLokalizacji.CzyZagniezdzona(sciezka, a)) Then
                    wynik.PominietePliki += 1
                    Continue For
                End If

                ' 2. Uzyskanie wyłącznej blokady (ochrona przed drugą instancją / CLI). Pobieranie i eksport blokują folder
                ' sesji, a nie jego podfolder _kafle_wmts, więc blokada samego podfolderu nie chroniłaby kafli w użyciu.
                Dim folderBlokady = If(k.Kategoria = KategoriaCzyszczeniaBufora.KafleWmtsZakonczonychSesji,
                                       Path.GetDirectoryName(baza), baza)
                If odmowyBlokad.Contains(folderBlokady) Then
                    wynik.PominietePliki += 1
                    Continue For
                End If
                If Not uchwytyBlokad.ContainsKey(folderBlokady) Then
                    Dim blokada = BlokadyZasobow.SprobujUzyskac(folderBlokady, TrybBlokadyZasobu.Wylaczny)
                    If blokada Is Nothing Then
                        odmowyBlokad.Add(folderBlokady)
                        wynik.PominietePliki += 1
                        wynik.Komunikaty.Add($"Pominięto {folderBlokady} (zasób zajęty przez inną operację lub instancję).")
                        Continue For
                    End If
                    uchwytyBlokad(folderBlokady) = blokada
                End If

                ' 3. Ponowna weryfikacja istnienia, braku ReparsePoint, rozmiaru i daty modyfikacji.
                Try
                    If Not File.Exists(sciezka) Then
                        wynik.PominietePliki += 1
                        Continue For
                    End If
                    Dim fi As New FileInfo(sciezka)
                    If (fi.Attributes And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint Then
                        wynik.PominietePliki += 1
                        Continue For
                    End If
                    If fi.Length <> k.RozmiarBajty OrElse fi.LastWriteTimeUtc <> k.ModyfikacjaUtc Then
                        wynik.PominietePliki += 1
                        Continue For
                    End If
                    If Not BlokadyZasobow.CzyPlikWolnyDoUsuniecia(sciezka) Then
                        wynik.PominietePliki += 1
                        Continue For
                    End If

                    File.Delete(sciezka)
                    wynik.UsunietePliki += 1
                    wynik.UsunieteBajty += k.RozmiarBajty
                Catch ex As Exception
                    wynik.BlednePliki += 1
                    wynik.Komunikaty.Add(OpisBledu.Z(ex))
                End Try
            Next
        Finally
            For Each u In uchwytyBlokad.Values
                u.Dispose()
            Next
        End Try

        Return wynik
    End Function

    ''' <summary>Zapisuje jednorazowe zlecenie czyszczenia bufora GMap.NET przy kolejnym uruchomieniu programu.</summary>
    Public Shared Sub ZaplanujCzyszczenieGMapPrzyStarcie(folderKonfiguracjiBiblioteki As String, folderBuforaGMap As String)
        Dim zKonf = ZarzadcaLokalizacji.NormalizujSciezke(folderKonfiguracjiBiblioteki)
        Directory.CreateDirectory(zKonf)
        Dim zlecenie As New ZlecenieCzyszczeniaGMap With {
            .FolderBufora = ZarzadcaLokalizacji.NormalizujSciezke(folderBuforaGMap),
            .DataZleceniaUtc = DateTime.UtcNow
        }
        ZapisAtomowy.Bajty(Path.Combine(zKonf, NazwaPlikuZleceniaGMap), JsonSerializer.SerializeToUtf8Bytes(zlecenie))
    End Sub

    ''' <summary>
    ''' Wykonuje zaplanowane czyszczenie bufora GMap.NET przed utworzeniem kontrolek mapy.
    ''' Usuwa zlecenie niezależnie od wyniku, aby nie ponawiać operacji w nieskończoność.
    ''' </summary>
    Public Shared Function WykonajZlecenieGMapPrzyStarcie(folderKonfiguracjiBiblioteki As String,
                                                           oczekiwanyFolderBuforaGMap As String) As WynikCzyszczeniaBuforow
        Dim wynik As New WynikCzyszczeniaBuforow()
        If String.IsNullOrWhiteSpace(folderKonfiguracjiBiblioteki) Then Return wynik

        Dim plikZlecenia = Path.Combine(ZarzadcaLokalizacji.NormalizujSciezke(folderKonfiguracjiBiblioteki), NazwaPlikuZleceniaGMap)
        If Not File.Exists(plikZlecenia) Then Return wynik

        Dim zlecenie As ZlecenieCzyszczeniaGMap = Nothing
        Try
            zlecenie = JsonSerializer.Deserialize(Of ZlecenieCzyszczeniaGMap)(File.ReadAllText(plikZlecenia))
        Catch
        Finally
            Try
                File.Delete(plikZlecenia)
            Catch
            End Try
        End Try

        If zlecenie Is Nothing OrElse String.IsNullOrWhiteSpace(zlecenie.FolderBufora) Then Return wynik
        Dim zBiezacy = ZarzadcaLokalizacji.NormalizujSciezke(oczekiwanyFolderBuforaGMap)
        Dim zZlecenia = ZarzadcaLokalizacji.NormalizujSciezke(zlecenie.FolderBufora)
        If Not String.Equals(zBiezacy, zZlecenia, StringComparison.OrdinalIgnoreCase) Then
            wynik.Komunikaty.Add("Pominięto czyszczenie GMap.NET: niezgodna ścieżka bufora.")
            Return wynik
        End If
        If Not Directory.Exists(zBiezacy) Then Return wynik

        Using blokada = BlokadyZasobow.SprobujUzyskac(zBiezacy, TrybBlokadyZasobu.Wylaczny)
            If blokada Is Nothing Then
                wynik.PominietePliki += 1
                wynik.Komunikaty.Add("Nie wyczyszczono bufora GMap.NET: inna instancja korzysta z katalogu.")
                Return wynik
            End If

            Dim kolejkaKatalogow As New Queue(Of String)()
            kolejkaKatalogow.Enqueue(zBiezacy)
            While kolejkaKatalogow.Count > 0
                Dim kat = kolejkaKatalogow.Dequeue()
                Try
                    Dim di As New DirectoryInfo(kat)
                    If (di.Attributes And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint Then
                        wynik.PominietePliki += 1
                        Continue While
                    End If
                    For Each podkat In Directory.EnumerateDirectories(kat)
                        Try
                            Dim pdi As New DirectoryInfo(podkat)
                            If (pdi.Attributes And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint Then
                                wynik.PominietePliki += 1
                                Continue For
                            End If
                            kolejkaKatalogow.Enqueue(podkat)
                        Catch ex As Exception
                            wynik.BlednePliki += 1
                            wynik.Komunikaty.Add(OpisBledu.Z(ex))
                        End Try
                    Next
                    For Each plik In Directory.EnumerateFiles(kat)
                        If Path.GetFileName(plik).Equals(BlokadyZasobow.NazwaPlikuBlokady, StringComparison.OrdinalIgnoreCase) Then Continue For
                        Try
                            Dim fi As New FileInfo(plik)
                            If (fi.Attributes And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint Then
                                wynik.PominietePliki += 1
                                Continue For
                            End If
                            If Not BlokadyZasobow.CzyPlikWolnyDoUsuniecia(plik) Then
                                wynik.PominietePliki += 1
                                Continue For
                            End If
                            Dim dl = fi.Length
                            File.Delete(plik)
                            wynik.UsunietePliki += 1
                            wynik.UsunieteBajty += dl
                        Catch ex As Exception
                            wynik.BlednePliki += 1
                            wynik.Komunikaty.Add(OpisBledu.Z(ex))
                        End Try
                    Next
                Catch ex As Exception
                    wynik.BlednePliki += 1
                    wynik.Komunikaty.Add(OpisBledu.Z(ex))
                End Try
            End While
        End Using

        Return wynik
    End Function

    Private Shared Function CzySesjaZakonczonaDomyslnie(folderSesji As String) As Boolean
        If Not File.Exists(Path.Combine(folderSesji, "conf.txt")) Then Return False
        If File.Exists(Path.Combine(folderSesji, "error.txt")) Then Return False
        Return True
    End Function

    Private Shared Function ZnajdzNadrzednyFolderSesji(sciezkaPliku As String) As String
        Dim folder = Path.GetDirectoryName(sciezkaPliku)
        While Not String.IsNullOrEmpty(folder)
            If File.Exists(Path.Combine(folder, "conf.txt")) Then
                Return ZarzadcaLokalizacji.NormalizujSciezke(folder)
            End If
            folder = Path.GetDirectoryName(folder)
        End While
        Return ""
    End Function

End Class
