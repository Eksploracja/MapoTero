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

''' <summary>Informacja o zmianie stanu lub postępu zadania w kolejce.</summary>
Public NotInheritable Class PostepKolejkiEventArgs
    Inherits EventArgs

    Public Property IdZadania As String = ""
    Public Property Stan As StanZadaniaKolejki
    Public Property ProcentZadania As Integer
    Public Property Komunikat As String = ""
End Class

''' <summary>Podsumowanie pojedynczego uruchomienia kolejki.</summary>
Public NotInheritable Class PodsumowaniePrzebieguKolejki
    Public Property WykonaneZadania As Integer
    Public Property Gotowe As Integer
    Public Property WymagajaDecyzji As Integer
    Public Property Bledy As Integer
    Public Property Wstrzymane As Integer
    Public Property Anulowane As Integer
    Public Property PrzerwanoPrzebieg As Boolean
End Class

''' <summary>
''' Wykonuje zadania z <see cref="MagazynKolejki"/> pojedynczo w kolejności, z ochroną zasobów,
''' kontrolą bez nadpisywania i możliwością wstrzymania lub anulowania.
''' </summary>
Public NotInheritable Class WykonawcaKolejki

    Private ReadOnly _magazyn As MagazynKolejki
    Private ReadOnly _blokadaSterowania As New Object()
    Private ReadOnly _wykonajEksport As Func(Of DefinicjaZadaniaKolejki, IProgress(Of Integer), CancellationToken, String())
    Private ReadOnly _wykonajPobieranie As Func(Of DefinicjaZadaniaKolejki, IProgress(Of PostepPobierania), CancellationToken, Task(Of WynikPobierania))

    Private _pracuje As Boolean
    Private _zatrzymajPoZadaniu As Boolean
    Private _ctsPrzebiegu As CancellationTokenSource
    Private _ctsAktywnegoZadania As CancellationTokenSource
    Private _aktywneZadanieId As String = ""
    Private _anulowanoAktywneZadanie As Boolean

    Public Event PostepZmieniony As EventHandler(Of PostepKolejkiEventArgs)

    Public Property KontynuujPoBledzie As Boolean = True

    ''' <summary>Opcjonalny dostawca wolnego miejsca na woluminie (do testów i kontroli prognozy miejsca 4B.2).</summary>
    Public Property DostawcaWolnegoMiejsca As Func(Of String, Long?) = AddressOf DomyslneWolneMiejsce

    Private Shared Function DomyslneWolneMiejsce(korzen As String) As Long?
        Try
            Dim di As New DriveInfo(korzen)
            Return If(di.IsReady, CType(di.AvailableFreeSpace, Long?), Nothing)
        Catch
            Return Nothing
        End Try
    End Function

    Public ReadOnly Property CzyPracuje As Boolean
        Get
            SyncLock _blokadaSterowania
                Return _pracuje
            End SyncLock
        End Get
    End Property

    Public Sub New(magazyn As MagazynKolejki,
                   Optional wykonajEksport As Func(Of DefinicjaZadaniaKolejki, IProgress(Of Integer), CancellationToken, String()) = Nothing,
                   Optional wykonajPobieranie As Func(Of DefinicjaZadaniaKolejki, IProgress(Of PostepPobierania), CancellationToken, Task(Of WynikPobierania)) = Nothing)
        If magazyn Is Nothing Then Throw New ArgumentNullException(NameOf(magazyn))
        _magazyn = magazyn
        _wykonajEksport = If(wykonajEksport, AddressOf DomyslnyEksport)
        _wykonajPobieranie = If(wykonajPobieranie, AddressOf DomyslnePobieranieAsync)
    End Sub

    Private Shared Function DomyslnyEksport(def As DefinicjaZadaniaKolejki, postep As IProgress(Of Integer), token As CancellationToken) As String()
        If def.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad Then
            Return WykonajEksportCadKolejki(def, token)
        End If
        If def.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf Then
            Return WykonajEksportAtlasuKolejki(def, postep, token)
        End If
        If def.Eksport.TrybWykonania = RodzajWykonaniaEksportu.KompilacjaMbtiles Then
            Dim kompilacja = PrzygotowanieZadania.UtworzKompilacjeMbtiles(def)
            Dim cel = Path.GetFullPath(def.Eksport.PlikDocelowy)
            If def.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki AndAlso File.Exists(cel) Then
                Throw New WyjatekKonfliktuWyniku(cel)
            End If
            Dim folder = Path.GetDirectoryName(cel)
            Dim roboczy = Path.Combine(folder, ".mapotero-" & Guid.NewGuid().ToString("N"))
            Directory.CreateDirectory(roboczy)
            Dim kopie = Path.Combine(roboczy, "kopie")
            Try
                kompilacja.Opcje.PlikDocelowy = Path.Combine(roboczy, Path.GetFileName(cel))
                Dim postepMbtiles = New Progress(Of RaportPostepuKompilacji)(
                    Sub(r)
                        If postep IsNot Nothing AndAlso r IsNot Nothing Then
                            postep.Report(Math.Max(0, Math.Min(100, r.Procent)))
                        End If
                    End Sub)
                Dim wynikPlik = KompilatorMbtiles.KompilujAsync(kompilacja.Warstwy, kompilacja.Opcje, postepMbtiles, token).GetAwaiter().GetResult()
                token.ThrowIfCancellationRequested()
                WymianaPlikowMapy.Zatwierdz({wynikPlik}, folder, kopie, polityka:=def.Eksport.PolitykaZapisu)
                Return {cel}
            Finally
                Try
                    If Directory.Exists(roboczy) Then Directory.Delete(roboczy, recursive:=True)
                Catch
                End Try
            End Try
        End If

        Dim zadanieEksportu = PrzygotowanieZadania.UtworzZadanieEksportu(def)
        Return EksportMapy.EksportujBezpiecznie(zadanieEksportu, postep, token, def.Eksport.PolitykaZapisu)
    End Function

    Private Shared Function WykonajEksportCadKolejki(def As DefinicjaZadaniaKolejki, token As CancellationToken) As String()
        Dim folder = Path.GetFullPath(def.FolderSesji).TrimEnd(Path.DirectorySeparatorChar) & Path.DirectorySeparatorChar
        Dim scConf = Path.Combine(folder, "conf.txt")
        Dim conf = KonfiguracjaSesji.Wczytaj(scConf, NarzedziaTekstu.KodowanieSystemowe())
        Dim styl = Siatka.StylZTekstu(If(String.IsNullOrWhiteSpace(conf.Numeracja), def.Obszar.NumeracjaTekst, conf.Numeracja))
        Dim cel = Path.GetFullPath(def.Eksport.PlikDocelowy)
        If def.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki AndAlso File.Exists(cel) Then
            Throw New WyjatekKonfliktuWyniku(cel)
        End If
        Dim folderDoc = Path.GetDirectoryName(cel)
        Dim roboczy = Path.Combine(folderDoc, ".mapotero-cad-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(roboczy)
        Dim kopie = Path.Combine(roboczy, "kopie")
        Try
            token.ThrowIfCancellationRequested()
            Dim plikRoboczy = Path.Combine(roboczy, Path.GetFileName(cel))
            Dim zad = EksportCad.ZSesji(folder, conf, styl, wstawSegmenty:=True)
            zad.RysujObrys = True
            zad.RysujSiatke = True
            zad.RysujNumery = True
            EksportCad.ZapiszPliki(zad, plikRoboczy, True, True, False, NarzedziaTekstu.KodowanieSystemowe())
            Dim plikiRob = {plikRoboczy, Path.ChangeExtension(plikRoboczy, ".scr")}.Where(AddressOf File.Exists).ToArray()
            WymianaPlikowMapy.Zatwierdz(plikiRob, folderDoc, kopie, polityka:=def.Eksport.PolitykaZapisu)
            Return plikiRob.Select(Function(p) Path.Combine(folderDoc, Path.GetFileName(p))).ToArray()
        Finally
            Try
                If Directory.Exists(roboczy) Then Directory.Delete(roboczy, recursive:=True)
            Catch
            End Try
        End Try
    End Function

    Private Shared Function WykonajEksportAtlasuKolejki(def As DefinicjaZadaniaKolejki, postep As IProgress(Of Integer), token As CancellationToken) As String()
        Dim folder = Path.GetFullPath(def.FolderSesji).TrimEnd(Path.DirectorySeparatorChar) & Path.DirectorySeparatorChar
        Dim scConf = Path.Combine(folder, "conf.txt")
        Dim conf = KonfiguracjaSesji.Wczytaj(scConf, NarzedziaTekstu.KodowanieSystemowe())
        Dim siatka = conf.SiatkaSesji()
        If Not siatka.Poprawna Then Throw New InvalidOperationException("Plik conf.txt zawiera niepoprawne parametry siatki.")
        Dim uklad = UkladWspolrzednych.ZKodu(conf.UkladEpsg)
        Dim styl = Siatka.StylZTekstu(If(String.IsNullOrWhiteSpace(conf.Numeracja), def.Obszar.NumeracjaTekst, conf.Numeracja))
        Dim zrodlo = ZrodloSegmentow.ZSesji(folder, conf, styl, siatka)
        Dim obszarSesji = GeometriaSesji.WczytajZFolderu(folder)
        If obszarSesji IsNot Nothing AndAlso obszarSesji.Rodzaj <> RodzajObszaruPobierania.Prostokat Then
            zrodlo.OgraniczDoPlanu(PlanSegmentowObszaru.Utworz(obszarSesji, siatka, uklad))
        End If
        Dim cel = Path.GetFullPath(def.Eksport.PlikDocelowy)
        If def.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki AndAlso File.Exists(cel) Then
            Throw New WyjatekKonfliktuWyniku(cel)
        End If
        Dim folderDoc = Path.GetDirectoryName(cel)
        Dim roboczy = Path.Combine(folderDoc, ".mapotero-atlas-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(roboczy)
        Dim kopie = Path.Combine(roboczy, "kopie")
        Try
            Dim plikRoboczy = Path.Combine(roboczy, Path.GetFileName(cel))
            Dim skala = PlanAtlasu.SugerowanaSkala(210, 297, siatka.Obszar, Nothing, True, True, False, 10, 0)
            Dim plan As New PlanAtlasu(210, 297, skala, siatka.Obszar)
            Dim zad As New ZadanieEksportu With {
                .Zrodlo = zrodlo,
                .Uklad = uklad,
                .Nazwa = If(String.IsNullOrWhiteSpace(def.Eksport.NazwaMapy), def.Nazwa, def.Eksport.NazwaMapy),
                .KorekcjaMip = def.Eksport.Korekcja
            }
            Dim postepStron = New Progress(Of Integer)(Sub(n) postep?.Report(CInt(Math.Min(100, n * 100 \ Math.Max(1, plan.Arkusze.Count)))))
            AtlasPdf.Zapisz(plikRoboczy, zad, plan, uklad, Nothing, postepStron, token, zeSkorowidzem:=True, dpi:=150)
            WymianaPlikowMapy.Zatwierdz({plikRoboczy}, folderDoc, kopie, polityka:=def.Eksport.PolitykaZapisu)
            Return {cel}
        Finally
            Try
                If Directory.Exists(roboczy) Then Directory.Delete(roboczy, recursive:=True)
            Catch
            End Try
        End Try
    End Function

    Private Shared Function DomyslnePobieranieAsync(def As DefinicjaZadaniaKolejki,
                                                    postep As IProgress(Of PostepPobierania),
                                                    token As CancellationToken) As Task(Of WynikPobierania)
        Dim zadaniePobierania = PrzygotowanieZadania.UtworzZadaniePobierania(def)
        Return PobieranieSegmentow.PobierzAsync(zadaniePobierania, postep, token)
    End Function

    Public Sub Wstrzymaj(Optional tryb As TrybZatrzymaniaKolejki = TrybZatrzymaniaKolejki.PoZadaniu)
        SyncLock _blokadaSterowania
            If Not _pracuje Then Return
            _zatrzymajPoZadaniu = True
            If tryb = TrybZatrzymaniaKolejki.PrzerwijIWstrzymaj AndAlso _ctsPrzebiegu IsNot Nothing Then
                _ctsPrzebiegu.Cancel()
            End If
        End SyncLock
    End Sub

    Public Function AnulujZadanie(idZadania As String) As Boolean
        If String.IsNullOrWhiteSpace(idZadania) Then Return False
        SyncLock _blokadaSterowania
            If _pracuje AndAlso String.Equals(_aktywneZadanieId, idZadania, StringComparison.Ordinal) Then
                _anulowanoAktywneZadanie = True
                If _ctsAktywnegoZadania IsNot Nothing Then _ctsAktywnegoZadania.Cancel()
                Return True
            End If
        End SyncLock

        Dim zadanie = _magazyn.Pobierz(idZadania)
        If zadanie Is Nothing OrElse Not RegulyStanuKolejki.CzyMoznaAnulowac(zadanie.Stan) Then Return False
        _magazyn.ZmienStan(idZadania, StanZadaniaKolejki.Anulowane, "Anulowane przez użytkownika.")
        ZglosPostep(idZadania, StanZadaniaKolejki.Anulowane, 0, "Anulowane przez użytkownika.")
        Return True
    End Function

    Public Function WznowZadanie(idZadania As String) As Boolean
        Dim zadanie = _magazyn.Pobierz(idZadania)
        If zadanie Is Nothing OrElse Not RegulyStanuKolejki.CzyMoznaWznowic(zadanie.Stan) Then Return False
        _magazyn.ZmienStan(idZadania, StanZadaniaKolejki.Oczekuje, "Przygotowane do wznowienia.")
        ZglosPostep(idZadania, StanZadaniaKolejki.Oczekuje, 0, "Przygotowane do wznowienia.")
        Return True
    End Function

    Public Async Function UruchomAsync(Optional zewnetrznyToken As CancellationToken = Nothing) As Task(Of PodsumowaniePrzebieguKolejki)
        Dim ctsLokalny As CancellationTokenSource = Nothing
        SyncLock _blokadaSterowania
            If _pracuje Then
                Throw New InvalidOperationException("Kolejka jest już uruchomiona.")
            End If
            _pracuje = True
            _zatrzymajPoZadaniu = False
            _anulowanoAktywneZadanie = False
            _aktywneZadanieId = ""
            ctsLokalny = CancellationTokenSource.CreateLinkedTokenSource(zewnetrznyToken)
            _ctsPrzebiegu = ctsLokalny
        End SyncLock

        Dim folderMagazynu = Path.GetDirectoryName(_magazyn.SciezkaBazy)
        Dim blokadaKolejki As WynikBlokadyZasobu = Nothing
        Dim podsumowanie As New PodsumowaniePrzebieguKolejki()
        Try
            If Not String.IsNullOrWhiteSpace(folderMagazynu) Then
                Directory.CreateDirectory(folderMagazynu)
                blokadaKolejki = BlokadyZasobow.SprobujUzyskacSzczegolowo(folderMagazynu, TrybBlokadyZasobu.Wylaczny)
                If Not blokadaKolejki.CzySukces Then
                    Dim komBlokady = If(blokadaKolejki.Stan = StanUzyskaniaBlokady.ZasobZajety,
                                        "Kolejka zadań jest już wykonywana przez inną instancję programu.",
                                        "Nie można uzyskać blokady kolejki zadań: " & blokadaKolejki.Opis)
                    Throw New InvalidOperationException(komBlokady)
                End If
            End If

            Await Task.Run(Sub() WykonajPetle(podsumowanie, ctsLokalny.Token), CancellationToken.None).ConfigureAwait(False)
        Finally
            blokadaKolejki?.Dispose()
            SyncLock _blokadaSterowania
                _pracuje = False
                _aktywneZadanieId = ""
                _anulowanoAktywneZadanie = False
                _ctsPrzebiegu = Nothing
                _ctsAktywnegoZadania = Nothing
            End SyncLock
            ctsLokalny.Dispose()
        End Try
        Return podsumowanie
    End Function

    Private Sub WykonajPetle(podsumowanie As PodsumowaniePrzebieguKolejki, tokenPrzebiegu As CancellationToken)
        While True
            Dim zatrzymac As Boolean
            SyncLock _blokadaSterowania
                zatrzymac = _zatrzymajPoZadaniu OrElse tokenPrzebiegu.IsCancellationRequested
            End SyncLock
            If zatrzymac Then
                podsumowanie.PrzerwanoPrzebieg = True
                Exit While
            End If

            Dim wszystkie = _magazyn.PobierzWszystkie()
            For Each z In wszystkie
                If z.Stan = StanZadaniaKolejki.Oczekuje AndAlso ZaleznosciZadan.CzyRodzicZablokowany(wszystkie, z) Then
                    _magazyn.ZmienStan(z.Id, StanZadaniaKolejki.WymagaDecyzji, "Zadanie nadrzędne nie zostało ukończone.")
                    ZglosPostep(z.Id, StanZadaniaKolejki.WymagaDecyzji, 0, "Zadanie nadrzędne nie zostało ukończone.")
                    podsumowanie.WymagajaDecyzji += 1
                End If
            Next

            wszystkie = _magazyn.PobierzWszystkie()
            Dim nastepne = wszystkie.FirstOrDefault(Function(z) z.Stan = StanZadaniaKolejki.Oczekuje AndAlso
                                                                 ZaleznosciZadan.CzyRodzicGotowy(wszystkie, z))
            If nastepne Is Nothing Then Exit While

            Dim stanKoncowy As StanZadaniaKolejki
            Using ctsZadania = CancellationTokenSource.CreateLinkedTokenSource(tokenPrzebiegu)
                SyncLock _blokadaSterowania
                    _aktywneZadanieId = nastepne.Id
                    _anulowanoAktywneZadanie = False
                    _ctsAktywnegoZadania = ctsZadania
                End SyncLock
                Try
                    ' Ponowne sprawdzenie w bazie zamyka okno wyścigu między wyborem zadania a AnulujZadanie z innego wątku.
                    Dim aktualne = _magazyn.Pobierz(nastepne.Id)
                    If aktualne Is Nothing OrElse aktualne.Stan <> StanZadaniaKolejki.Oczekuje Then
                        Continue While
                    End If
                    stanKoncowy = WykonajPojedynczeZadanie(aktualne, ctsZadania.Token)
                Finally
                    SyncLock _blokadaSterowania
                        _aktywneZadanieId = ""
                        _ctsAktywnegoZadania = Nothing
                    End SyncLock
                End Try
            End Using
            podsumowanie.WykonaneZadania += 1
            Select Case stanKoncowy
                Case StanZadaniaKolejki.Gotowe, StanZadaniaKolejki.GotoweZOstrzezeniem
                    podsumowanie.Gotowe += 1
                Case StanZadaniaKolejki.WymagaDecyzji
                    podsumowanie.WymagajaDecyzji += 1
                    If Not KontynuujPoBledzie Then Exit While
                Case StanZadaniaKolejki.Blad
                    podsumowanie.Bledy += 1
                    If Not KontynuujPoBledzie Then Exit While
                Case StanZadaniaKolejki.Wstrzymane
                    podsumowanie.Wstrzymane += 1
                    podsumowanie.PrzerwanoPrzebieg = True
                    Exit While
                Case StanZadaniaKolejki.Anulowane
                    podsumowanie.Anulowane += 1
            End Select
        End While
    End Sub

    Private Function WykonajPojedynczeZadanie(zadanie As DefinicjaZadaniaKolejki, token As CancellationToken) As StanZadaniaKolejki
        Dim startUtc = DateTime.UtcNow
        Dim blokady As WynikWieluBlokadZasobow = Nothing

        Try
            UstawStan(zadanie.Id, StanZadaniaKolejki.Sprawdzanie, 0, "Sprawdzanie konfiguracji i zasobów...")

            Dim walidacja = WalidacjaZadaniaKolejki.Waliduj(zadanie, tylkoWydaniePierwsze:=False)
            If walidacja.CzyPoprawne Then
                If zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Odswiez Then
                    walidacja.Bledy.Add("Pełne odświeżanie istniejącej mapy nie jest jeszcze obsługiwane w kolejce.")
                End If
                If zadanie.Eksport IsNot Nothing AndAlso zadanie.Eksport.PolitykaZapisu <> PolitykaZapisuWyniku.TylkoNowePliki Then
                    walidacja.Bledy.Add("Kolejka zapisuje wyłącznie nowe wyniki i nie nadpisuje istniejących plików.")
                End If
            End If
            If Not walidacja.CzyPoprawne Then
                Dim kom = String.Join(" ", walidacja.Bledy)
                Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji, kom)
            End If

            Dim zawieraPobieranie = zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty OrElse
                                    zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj
            Dim zawieraEksport = zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje OrElse
                                 zadanie.RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj OrElse
                                 zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad OrElse
                                 zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf

            Dim folderSesji = Path.GetFullPath(zadanie.FolderSesji)
            Dim pobrania = If(zawieraPobieranie, PrzygotowanieZadania.UtworzListePobran(zadanie), New List(Of DefinicjaZadaniaKolejki)())
            If zawieraPobieranie Then
                Dim korzenSesji = Path.GetPathRoot(folderSesji)
                If Not String.IsNullOrEmpty(korzenSesji) AndAlso Not Directory.Exists(korzenSesji) Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        $"Wolumin sesji '{korzenSesji}' jest niedostępny.")
                End If
                Directory.CreateDirectory(folderSesji)
                'foldery stopni mapy wieloskalowej też będą wypełniane, więc muszą istnieć przed założeniem blokad
                For Each pobranie In pobrania
                    Directory.CreateDirectory(pobranie.FolderSesji)
                Next
            ElseIf Not Directory.Exists(folderSesji) Then
                Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                    $"Folder sesji nie istnieje: {folderSesji}")
            End If

            Dim wymaganiaBlokad As New List(Of (Folder As String, Tryb As TrybBlokadyZasobu)) From {
                (folderSesji, If(zawieraPobieranie, TrybBlokadyZasobu.Wylaczny, TrybBlokadyZasobu.Wspoldzielony))
            }
            If zadanie.StopnieSkali IsNot Nothing Then
                For Each st In zadanie.StopnieSkali
                    If st IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(st.FolderSesji) AndAlso Directory.Exists(st.FolderSesji) Then
                        wymaganiaBlokad.Add((Path.GetFullPath(st.FolderSesji),
                                             If(zawieraPobieranie, TrybBlokadyZasobu.Wylaczny, TrybBlokadyZasobu.Wspoldzielony)))
                    End If
                Next
            End If

            If zawieraEksport Then
                Dim plikDocelowy = Path.GetFullPath(zadanie.Eksport.PlikDocelowy)
                If zadanie.Eksport.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki AndAlso
                   (File.Exists(plikDocelowy) OrElse Directory.Exists(plikDocelowy)) Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        $"Plik docelowy już istnieje: {plikDocelowy}")
                End If

                Dim folderWyniku = Path.GetDirectoryName(plikDocelowy)
                If String.IsNullOrWhiteSpace(folderWyniku) Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        "Nie można wyznaczyć folderu docelowego.")
                End If
                Dim korzenWyniku = Path.GetPathRoot(folderWyniku)
                If Not String.IsNullOrEmpty(korzenWyniku) AndAlso Not Directory.Exists(korzenWyniku) Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        $"Wolumin docelowy '{korzenWyniku}' jest niedostępny.")
                End If
                Directory.CreateDirectory(folderWyniku)
                wymaganiaBlokad.Add((folderWyniku, TrybBlokadyZasobu.Wylaczny))
            End If

            ' 4B.2: Wielowoluminowa kontrola wolnego miejsca przed uruchomieniem zadania.
            If DostawcaWolnegoMiejsca IsNot Nothing Then
                Dim szacSeg As Long = 0
                For Each pobranie In pobrania
                    Dim s = PrzygotowanieZadania.UtworzSiatke(pobranie.Obszar)
                    If s.Poprawna Then szacSeg += CLng(Math.Min(Integer.MaxValue, s.LiczbaSegmentow)) * 131072L
                Next
                Dim szacWynik As Long = If(zawieraEksport, Math.Max(1048576L, szacSeg), 0L)
                Dim prognoza = PrognozaMiejsca.Oblicz(
                    New ZadanieZapotrzebowaniaMiejsca With {
                        .FolderSesji = folderSesji,
                        .SciezkaPlikuWynikowego = If(zawieraEksport, Path.GetFullPath(zadanie.Eksport.PlikDocelowy), ""),
                        .NoweSegmentyBajty = szacSeg,
                        .PlikWynikowyBajty = szacWynik,
                        .PlikiRoboczeBajty = szacWynik \ 2
                    }, DostawcaWolnegoMiejsca)
                Dim niedobor = prognoza.FirstOrDefault(Function(w) w.CzyNiedobor)
                If niedobor IsNot Nothing Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        $"Brak wystarczającego wolnego miejsca na dysku {niedobor.KorzenWoluminu} ({niedobor.Opis}).")
                End If
            End If

            blokady = BlokadyZasobow.SprobujUzyskacWiele(wymaganiaBlokad)
            If Not blokady.CzySukces Then
                Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji, blokady.Opis)
            End If

            token.ThrowIfCancellationRequested()

            If zawieraPobieranie Then
                For Each pobranie In pobrania
                    Dim konflikt = PrzygotowanieZadania.PrzygotujFolderSesji(pobranie)
                    If konflikt <> "" Then Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji, konflikt)
                Next
            End If

            For nr = 0 To pobrania.Count - 1
                Dim indeks = nr
                UstawStan(zadanie.Id, StanZadaniaKolejki.Pobieranie, indeks * 100 \ pobrania.Count,
                          If(pobrania.Count > 1, $"Pobieranie segmentów stopnia {indeks + 1} z {pobrania.Count}...", "Pobieranie segmentów..."))
                Dim postepPob = New Progress(Of PostepPobierania)(
                    Sub(p)
                        Dim proc = If(p.Wszystkie > 0, CInt(Math.Min(100, p.Pobrane * 100L \ p.Wszystkie)), 0)
                        proc = (indeks * 100 + proc) \ pobrania.Count
                        Dim kom = If(String.IsNullOrWhiteSpace(p.Komunikat),
                                     $"Pobrano {p.Pobrane} z {p.Wszystkie} segmentów.",
                                     p.Komunikat)
                        ZglosPostep(zadanie.Id, StanZadaniaKolejki.Pobieranie, proc, kom)
                    End Sub)

                Dim wynikPob = _wykonajPobieranie(pobrania(indeks).Kopia(), postepPob, token).GetAwaiter().GetResult()
                If wynikPob Is Nothing Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.Blad, "Pobieranie nie zwróciło wyniku.")
                End If
                If wynikPob.Przerwano Then
                    Throw New OperationCanceledException(token)
                End If
                If wynikPob.Nieudane > 0 Then
                    Dim szczegol = If(String.IsNullOrWhiteSpace(wynikPob.PierwszyBlad),
                                      $"Nie pobrano {wynikPob.Nieudane} z {wynikPob.Wszystkie} segmentów.",
                                      $"Nie pobrano {wynikPob.Nieudane} z {wynikPob.Wszystkie} segmentów ({wynikPob.PierwszyBlad}).")
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.Blad, szczegol)
                End If

                UstawStan(zadanie.Id, StanZadaniaKolejki.Kontrola, 100, "Kontrola kompletności sesji...")
                If wynikPob.PusteWarstwy IsNot Nothing AndAlso wynikPob.PusteWarstwy.Count > 0 Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                        $"Wykryto puste warstwy w {wynikPob.PusteWarstwy.Count} segmentach.")
                End If
            Next

            If zawieraEksport Then
                UstawStan(zadanie.Id, StanZadaniaKolejki.Kontrola, 0, "Kontrola kompletności przed eksportem...")
                If zadanie.Eksport.TrybWykonania = RodzajWykonaniaEksportu.Standardowy Then
                    Dim raport = PrzygotowanieZadania.SprawdzKompletnosc(zadanie)
                    If raport.Brakujace > 0 Then
                        Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                            $"Brakuje {raport.Brakujace} z {raport.Wymagane} segmentów sesji.")
                    End If
                ElseIf zadanie.StopnieSkali IsNot Nothing Then
                    For Each st In zadanie.StopnieSkali
                        If st Is Nothing OrElse String.IsNullOrWhiteSpace(st.FolderSesji) Then Continue For
                        Dim kopiaStopnia = zadanie.Kopia()
                        kopiaStopnia.FolderSesji = st.FolderSesji
                        kopiaStopnia.Obszar.PikselMetry = st.PikselMetry
                        Dim raport = PrzygotowanieZadania.SprawdzKompletnosc(kopiaStopnia)
                        If raport.Brakujace > 0 Then
                            Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji,
                                                $"W stopniu {st.NazwaStopnia} brakuje {raport.Brakujace} z {raport.Wymagane} segmentów sesji.")
                        End If
                    Next
                End If

                UstawStan(zadanie.Id, StanZadaniaKolejki.Eksport, 0, "Trwa eksport mapy...")
                Dim postep = New Progress(Of Integer)(
                    Sub(procent)
                        ZglosPostep(zadanie.Id, StanZadaniaKolejki.Eksport, Math.Max(0, Math.Min(100, procent)), "Trwa eksport mapy...")
                    End Sub)

                Dim wyniki = _wykonajEksport(zadanie.Kopia(), postep, token)

                UstawStan(zadanie.Id, StanZadaniaKolejki.Zatwierdzanie, 100, "Zapisywanie informacji o wyniku...")
                Dim ostrzezenieBiblioteki As String = ""
                If wyniki IsNot Nothing Then
                    Dim folderySesji = New List(Of String) From {folderSesji}
                    If zadanie.StopnieSkali IsNot Nothing Then
                        For Each st In zadanie.StopnieSkali
                            If st IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(st.FolderSesji) Then
                                folderySesji.Add(Path.GetFullPath(st.FolderSesji))
                            End If
                        Next
                    End If
                    Dim unikalneFoldery = folderySesji.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()

                    For Each sciezka In wyniki
                        If Not String.IsNullOrWhiteSpace(sciezka) Then
                            Dim rozm As Long = If(File.Exists(sciezka), New FileInfo(sciezka).Length, 0L)
                            _magazyn.ZapiszWynik(zadanie.Id, sciezka, rozm)
                        End If
                    Next
                    Try
                        Dim nazwaFormatu = If(zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujCad, "CAD DXF",
                                           If(zadanie.RodzajOperacji = RodzajOperacjiKolejki.EksportujAtlasPdf, "Atlas GeoPDF",
                                              zadanie.Eksport.Rodzaj.ToString()))
                        RejestrPowiazanEksportow.ZarejestrujOperacjeGlobalnie(wyniki, nazwaFormatu, zadanie.Id, unikalneFoldery)
                    Catch exBib As Exception
                        ostrzezenieBiblioteki = $"Mapa zapisana, ale nie udało się jej zarejestrować w bibliotece: {OpisBledu.Z(exBib)}"
                    End Try
                End If

                If Not String.IsNullOrWhiteSpace(ostrzezenieBiblioteki) Then
                    Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.GotoweZOstrzezeniem, ostrzezenieBiblioteki)
                End If
            End If

            Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.Gotowe, "Gotowe.")
        Catch ex As WyjatekKonfliktuWyniku
            Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.WymagaDecyzji, ex.Message)
        Catch ex As OperationCanceledException
            Dim czyAnulowanoZadanie As Boolean
            SyncLock _blokadaSterowania
                czyAnulowanoZadanie = _anulowanoAktywneZadanie
            End SyncLock
            Dim stan = If(czyAnulowanoZadanie, StanZadaniaKolejki.Anulowane, StanZadaniaKolejki.Wstrzymane)
            Dim opis = If(czyAnulowanoZadanie, "Zadanie anulowane przez użytkownika.", "Zadanie wstrzymane – można wznowić.")
            Return ZakonczProbe(zadanie.Id, startUtc, stan, opis)
        Catch ex As Exception
            Return ZakonczProbe(zadanie.Id, startUtc, StanZadaniaKolejki.Blad, OpisBledu.Z(ex))
        Finally
            blokady?.Dispose()
        End Try
    End Function

    Private Sub UstawStan(idZadania As String, stan As StanZadaniaKolejki, procent As Integer, komunikat As String)
        _magazyn.ZmienStan(idZadania, stan, komunikat)
        ZglosPostep(idZadania, stan, procent, komunikat)
    End Sub

    Private Function ZakonczProbe(idZadania As String, startUtc As DateTime, stan As StanZadaniaKolejki, komunikat As String) As StanZadaniaKolejki
        Try
            _magazyn.ZmienStan(idZadania, stan, komunikat)
            _magazyn.ZapiszProbe(idZadania, startUtc, DateTime.UtcNow, stan, komunikat)
        Catch ex As KeyNotFoundException
            ' Zadanie zostało usunięte w międzyczasie — nie przerywamy pętli pozostałych zadań.
        End Try
        Dim procent = If(stan = StanZadaniaKolejki.Gotowe OrElse stan = StanZadaniaKolejki.GotoweZOstrzezeniem, 100, 0)
        ZglosPostep(idZadania, stan, procent, komunikat)
        Return stan
    End Function

    Private Sub ZglosPostep(idZadania As String, stan As StanZadaniaKolejki, procent As Integer, komunikat As String)
        RaiseEvent PostepZmieniony(Me, New PostepKolejkiEventArgs With {
            .IdZadania = idZadania,
            .Stan = stan,
            .ProcentZadania = procent,
            .Komunikat = komunikat
        })
    End Sub

End Class
