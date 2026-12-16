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
Imports System.Threading
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>Opcje pojedynczego przebiegu skanowania zasobów biblioteki.</summary>
Public NotInheritable Class OpcjeSkanowaniaMap
    Public Property SciezkiKorzeni As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Public Property SciezkaBuforaPodkladu As String = ""
    Public Property SciezkaCacheGalerii As String = ""
    Public Property SciezkaBiblioteki As String = ""
    Public Property PotwierdzoneEksporty As ISet(Of String)
    Public Property MinimalnyOdstepPostepuMs As Integer = 200
End Class

''' <summary>Postęp raportowany podczas skanowania folderów.</summary>
Public NotInheritable Class PostepSkanowaniaMap
    Public Property PrzeskanowanePliki As Long
    Public Property PrzeskanowaneBajty As Long
    Public Property BiezacyFolder As String = ""
End Class

''' <summary>Informacja o zeskanowanym pliku wraz z jego kategorią i rozmiarem.</summary>
Public NotInheritable Class WpisZeskanowanegoPliku
    Public Property PelnaSciezka As String = ""
    Public Property RozmiarBajty As Long
    Public Property OstatniaModyfikacjaUtc As DateTime
    Public Property Klasyfikacja As WynikKlasyfikacjiPliku
    Public Property CzyTylkoWChmurze As Boolean
End Class

''' <summary>Rozpoznana sesja pobierania znaleziona w trakcie skanu.</summary>
Public NotInheritable Class WpisZeskanowanejSesji
    Public Property FolderSesji As String = ""
    Public Property NazwaSesji As String = ""
    Public Property RozmiarSegmentowBajty As Long
    Public Property RozmiarKafliPomocniczychBajty As Long
    Public Property RozmiarKonfiguracjiIGeoBajty As Long
    Public Property LiczbaSegmentow As Integer
End Class

''' <summary>Podsumowanie zajętości dysku oraz rozpoznanych zasobów po skanowaniu.</summary>
Public NotInheritable Class RaportSkanowaniaMap
    Public Property RozpoczetoUtc As DateTime
    Public Property ZakonczonoUtc As DateTime
    Public Property Anulowano As Boolean
    Public Property WynikCzesciowy As Boolean
    Public Property LiczbaPominietychFolderow As Integer
    Public Property LiczbaPominietychDowiazan As Integer
    Public Property PrzeskanowaneKorzenie As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Public Property PominieteLokalizacje As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Public Property Pliki As IReadOnlyList(Of WpisZeskanowanegoPliku) = Array.Empty(Of WpisZeskanowanegoPliku)()
    Public Property Sesje As IReadOnlyList(Of WpisZeskanowanejSesji) = Array.Empty(Of WpisZeskanowanejSesji)()
    Public Property RozmiaryKategorii As IReadOnlyDictionary(Of KategoriaZajetosciDysku, Long)

    Public ReadOnly Property CalkowityRozmiarBajty As Long
        Get
            Return RozmiaryKategorii.Values.Sum()
        End Get
    End Property

    Public ReadOnly Property RozmiarDanychMapowychBajty As Long
        Get
            Return RozmiaryKategorii(KategoriaZajetosciDysku.GotoweMapy) +
                   RozmiaryKategorii(KategoriaZajetosciDysku.SegmentySesji) +
                   RozmiaryKategorii(KategoriaZajetosciDysku.KaflePomocnicze) +
                   RozmiaryKategorii(KategoriaZajetosciDysku.PodkladMapy)
        End Get
    End Property

    Public ReadOnly Property RozmiarKonfiguracjiIGeoreferencjiBajty As Long
        Get
            Return RozmiaryKategorii(KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja)
        End Get
    End Property

    Public ReadOnly Property RozmiarPozostalychBajty As Long
        Get
            Return RozmiaryKategorii(KategoriaZajetosciDysku.Pozostale)
        End Get
    End Property

    Public ReadOnly Property LiczbaGotowychMap As Integer
        Get
            Return Pliki.Where(Function(p) p.Klasyfikacja.Kategoria = KategoriaPlikuMapy.GotoweOpracowanie).Count()
        End Get
    End Property
End Class

''' <summary>
''' Strumieniowy skaner folderów mapowych w tle z obsługą anulowania, ochroną przed podwójnym liczeniem
''' i pomijaniem dowiązań oraz bez wywoływania pobierania plików z chmury.
''' </summary>
Public NotInheritable Class SkanerZasobowMap

    ' Atrybuty plików dostępnych wyłącznie w chmurze (OneDrive / Cloud Files API), których nie wolno otwierać do odczytu treści.
    Private Const AtrybutOffline As FileAttributes = FileAttributes.Offline
    Private Const AtrybutRecallOnOpen As Integer = &H40000
    Private Const AtrybutRecallOnDataAccess As Integer = &H400000

    Private Shared ReadOnly RozszerzeniaGeoreferencjiTowarzyszacej As String() = {
        ".tfw", ".tifw", ".wld", ".prj", ".map", ".tab", ".gmi"
    }

    Private ReadOnly _blokadaJednegoSkanu As New SemaphoreSlim(1, 1)

    ''' <summary>Uruchamia jedno skanowanie wskazanych korzeni w wątku roboczym.</summary>
    Public Async Function SkanujAsync(opcje As OpcjeSkanowaniaMap,
                                      Optional postep As IProgress(Of PostepSkanowaniaMap) = Nothing,
                                      Optional ct As CancellationToken = Nothing) As Task(Of RaportSkanowaniaMap)
        If opcje Is Nothing Then Throw New ArgumentNullException(NameOf(opcje))
        If Not _blokadaJednegoSkanu.Wait(0) Then
            Throw New InvalidOperationException("Skanowanie zasobów już trwa.")
        End If

        Try
            Return Await Task.Run(Function() SkanujSynchronicznie(opcje, postep, ct), ct).ConfigureAwait(False)
        Finally
            _blokadaJednegoSkanu.Release()
        End Try
    End Function

    Friend Function SkanujSynchronicznie(opcje As OpcjeSkanowaniaMap,
                                          Optional postep As IProgress(Of PostepSkanowaniaMap) = Nothing,
                                          Optional ct As CancellationToken = Nothing) As RaportSkanowaniaMap
        Dim startUtc = DateTime.UtcNow
        Dim unikalneKorzenie = ZarzadcaLokalizacji.UsunNakladajaceSieSciezki(opcje.SciezkiKorzeni)
        Dim pliki As New List(Of WpisZeskanowanegoPliku)()
        Dim sesjeMapa As New Dictionary(Of String, WpisZeskanowanejSesji)(StringComparer.OrdinalIgnoreCase)
        Dim pominiete As New List(Of String)()
        Dim liczbaPominietychDowiazan As Integer = 0
        Dim rozmiary As New Dictionary(Of KategoriaZajetosciDysku, Long)()
        For Each k As KategoriaZajetosciDysku In [Enum].GetValues(GetType(KategoriaZajetosciDysku))
            rozmiary(k) = 0L
        Next

        Dim odwiedzoneFoldery As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim ostatniPostepTick = Environment.TickCount64
        Dim sumaPlikow As Long = 0
        Dim sumaBajtow As Long = 0
        Dim anulowano = False

        For Each korzen In unikalneKorzenie
            If ct.IsCancellationRequested Then
                anulowano = True
                Exit For
            End If

            If Not Directory.Exists(korzen) Then
                pominiete.Add(korzen)
                Continue For
            End If

            Try
                Dim rootInfo As New DirectoryInfo(korzen)
                If CzyPunktPonownejAnalizy(rootInfo.Attributes) Then
                    liczbaPominietychDowiazan += 1
                    pominiete.Add(korzen)
                    Continue For
                End If
            Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                pominiete.Add(korzen)
                Continue For
            End Try

            Dim stos As New Stack(Of Tuple(Of String, KontekstSesjiKlasyfikacji))()
            stos.Push(Tuple.Create(korzen, CType(Nothing, KontekstSesjiKlasyfikacji)))

            While stos.Count > 0
                If ct.IsCancellationRequested Then
                    anulowano = True
                    Exit While
                End If

                Dim biezacy = stos.Pop()
                Dim folder = biezacy.Item1
                If Not odwiedzoneFoldery.Add(folder) Then Continue While

                Dim kontekst = biezacy.Item2
                Dim sciezkaConf = Path.Combine(folder, "conf.txt")
                If File.Exists(sciezkaConf) Then
                    kontekst = KontekstSesjiKlasyfikacji.ZFolderu(
                        folder,
                        AddressOf File.Exists,
                        Function(p) KonfiguracjaSesji.Wczytaj(p, NarzedziaTekstu.KodowanieSystemowe()))
                    If opcje.PotwierdzoneEksporty IsNot Nothing Then
                        For Each exp In opcje.PotwierdzoneEksporty
                            kontekst.PotwierdzoneEksporty.Add(ZarzadcaLokalizacji.NormalizujSciezke(exp))
                        Next
                    End If
                    If Not sesjeMapa.ContainsKey(folder) Then
                        sesjeMapa(folder) = New WpisZeskanowanejSesji With {
                            .FolderSesji = folder,
                            .NazwaSesji = Path.GetFileName(folder)
                        }
                    End If
                End If

                ' Najpierw podkatalogi (z pominięciem dowiązań).
                Try
                    Dim dirInfo As New DirectoryInfo(folder)
                    For Each pod In dirInfo.EnumerateDirectories()
                        If ct.IsCancellationRequested Then
                            anulowano = True
                            Exit For
                        End If
                        Try
                            If CzyPunktPonownejAnalizy(pod.Attributes) Then
                                liczbaPominietychDowiazan += 1
                                Continue For
                            End If
                            stos.Push(Tuple.Create(ZarzadcaLokalizacji.NormalizujSciezke(pod.FullName), kontekst))
                        Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                            pominiete.Add(pod.FullName)
                        End Try
                    Next
                Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                    pominiete.Add(folder)
                    Continue While
                End Try

                If anulowano Then Exit While

                ' Następnie pliki w bieżącym folderze (strumieniowo, bez pobierania treści z chmury).
                Try
                    Dim dirInfo As New DirectoryInfo(folder)
                    Dim wszystkiePliki = dirInfo.EnumerateFiles().ToList()
                    Dim nazwyPlikowWFolderze As New HashSet(Of String)(
                        wszystkiePliki.Select(Function(f) f.Name),
                        StringComparer.OrdinalIgnoreCase)

                    For Each fi In wszystkiePliki
                        If ct.IsCancellationRequested Then
                            anulowano = True
                            Exit For
                        End If
                        Try
                            Dim atrybuty = fi.Attributes
                            If CzyPunktPonownejAnalizy(atrybuty) Then
                                liczbaPominietychDowiazan += 1
                                Continue For
                            End If

                            Dim dlugosc = fi.Length
                            Dim czyChmura = CzyPlikTylkoWChmurze(atrybuty)
                            Dim maGeoObok = CzyMaGeoreferencjeObok(fi.Name, nazwyPlikowWFolderze)

                            Dim wynikKlasyfikacji = KlasyfikacjaPlikowMap.KlasyfikujPlik(
                                fi.FullName,
                                kontekst,
                                maGeoObok,
                                opcje.SciezkaBuforaPodkladu,
                                opcje.SciezkaCacheGalerii,
                                opcje.SciezkaBiblioteki)

                            pliki.Add(New WpisZeskanowanegoPliku With {
                                .PelnaSciezka = ZarzadcaLokalizacji.NormalizujSciezke(fi.FullName),
                                .RozmiarBajty = dlugosc,
                                .OstatniaModyfikacjaUtc = fi.LastWriteTimeUtc,
                                .Klasyfikacja = wynikKlasyfikacji,
                                .CzyTylkoWChmurze = czyChmura
                            })

                            rozmiary(wynikKlasyfikacji.KategoriaZajetosci) += dlugosc

                            If kontekst IsNot Nothing AndAlso kontekst.CzyJestSesja AndAlso sesjeMapa.ContainsKey(kontekst.SciezkaFolderuSesji) Then
                                Dim wpisSesji = sesjeMapa(kontekst.SciezkaFolderuSesji)
                                Select Case wynikKlasyfikacji.Kategoria
                                    Case KategoriaPlikuMapy.SegmentSesji
                                        wpisSesji.LiczbaSegmentow += 1
                                        wpisSesji.RozmiarSegmentowBajty += dlugosc
                                    Case KategoriaPlikuMapy.KaflePomocnicze
                                        wpisSesji.RozmiarKafliPomocniczychBajty += dlugosc
                                    Case KategoriaPlikuMapy.KonfiguracjaSesji, KategoriaPlikuMapy.StanSesji, KategoriaPlikuMapy.Georeferencja
                                        wpisSesji.RozmiarKonfiguracjiIGeoBajty += dlugosc
                                End Select
                            End If

                            sumaPlikow += 1
                            sumaBajtow += dlugosc
                            If postep IsNot Nothing AndAlso Environment.TickCount64 - ostatniPostepTick >= Math.Max(50, opcje.MinimalnyOdstepPostepuMs) Then
                                ostatniPostepTick = Environment.TickCount64
                                postep.Report(New PostepSkanowaniaMap With {
                                    .PrzeskanowanePliki = sumaPlikow,
                                    .PrzeskanowaneBajty = sumaBajtow,
                                    .BiezacyFolder = folder
                                })
                            End If
                        Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                            pominiete.Add(fi.FullName)
                        End Try
                    Next
                Catch ex As Exception When TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                    pominiete.Add(folder)
                End Try
            End While
        Next

        Return New RaportSkanowaniaMap With {
            .RozpoczetoUtc = startUtc,
            .ZakonczonoUtc = DateTime.UtcNow,
            .Anulowano = anulowano,
            .WynikCzesciowy = anulowano OrElse pominiete.Count > 0,
            .LiczbaPominietychFolderow = pominiete.Count,
            .LiczbaPominietychDowiazan = liczbaPominietychDowiazan,
            .PrzeskanowaneKorzenie = unikalneKorzenie,
            .PominieteLokalizacje = pominiete,
            .Pliki = pliki,
            .Sesje = sesjeMapa.Values.ToList(),
            .RozmiaryKategorii = rozmiary
        }
    End Function

    Private Shared Function CzyPunktPonownejAnalizy(atrybuty As FileAttributes) As Boolean
        Return (atrybuty And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint
    End Function

    Private Shared Function CzyPlikTylkoWChmurze(atrybuty As FileAttributes) As Boolean
        If (atrybuty And AtrybutOffline) = AtrybutOffline Then Return True
        Dim raw = CInt(atrybuty)
        Return (raw And AtrybutRecallOnOpen) <> 0 OrElse (raw And AtrybutRecallOnDataAccess) <> 0
    End Function

    Private Shared Function CzyMaGeoreferencjeObok(nazwaPliku As String, nazwyWFolderze As HashSet(Of String)) As Boolean
        Dim rozsz = Path.GetExtension(nazwaPliku)
        If Not rozsz.Equals(".tif", StringComparison.OrdinalIgnoreCase) AndAlso
           Not rozsz.Equals(".tiff", StringComparison.OrdinalIgnoreCase) Then
            Return False
        End If
        Dim baza = Path.GetFileNameWithoutExtension(nazwaPliku)
        For Each extGeo In RozszerzeniaGeoreferencjiTowarzyszacej
            If nazwyWFolderze.Contains(baza & extGeo) Then Return True
        Next
        Return False
    End Function

End Class
