'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.Globalization
Imports System.IO
Imports System.Linq
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports MapoTero.Core

''' <summary>Trwały profil biblioteki przechowywany w folderze danych użytkownika (przenośny).</summary>
Public NotInheritable Class ProfilBiblioteki
    Public Property IdProfilu As String = Guid.NewGuid().ToString("N")
    Public Property NazwaMaszyny As String = Environment.MachineName
    Public Property SciezkaBazowa As String = ""
End Class

''' <summary>Rekord opracowania odczytany z indeksu biblioteki.</summary>
Public NotInheritable Class RekordOpracowaniaBiblioteki
    Public Property IdOpracowania As String = ""
    Public Property IdLokalizacji As String = ""
    Public Property SciezkaWzgledna As String = ""
    Public Property PelnaSciezka As String = ""
    Public Property Rodzaj As RodzajOpracowaniaBiblioteki
    Public Property Format As String = ""
    Public Property Nazwa As String = ""
    Public Property RozmiarBajty As Long
    Public Property ModyfikacjaUtc As DateTime
    Public Property DataPobrania As String = ""
    Public Property KodEpsg As Integer?
    Public Property CzyCrsObslugiwany As Boolean
    Public Property CzyNmt As Boolean
    Public Property ZasiegWgs84 As ProstokatGeo
    Public Property ZrodloZasiegu As ZrodloZasieguBiblioteki
    Public Property ZoomMin As Integer?
    Public Property ZoomMax As Integer?
    Public Property SzerokoscPx As Integer?
    Public Property WysokoscPx As Integer?
    Public Property Warstwy As IReadOnlyList(Of String) = Array.Empty(Of String)()
    Public Property Uwaga As String = ""
    Public Property StanDostepnosci As StanLokalizacji = StanLokalizacji.Dostepna
    Public Property StanKompletnosci As StanKompletnosciOpracowania = StanKompletnosciOpracowania.NieSprawdzono
    Public Property DataKontroliKompletnosciUtc As DateTime?
    Public Property CzyArchiwalne As Boolean
End Class

''' <summary>Podsumowanie aktualizacji indeksu po skanie.</summary>
Public NotInheritable Class WynikAktualizacjiIndeksu
    Public Property GeneracjaId As Long
    Public Property LiczbaZapisanychPlikow As Integer
    Public Property LiczbaZapisanychOpracowan As Integer
    Public Property LiczbaOdczytowMetadanych As Integer
    Public Property PominietoZPowoduAnulowania As Boolean
End Class

''' <summary>
''' Zarządza trwałymi plikami konfiguracyjnymi biblioteki (profil, lokalizacje) oraz lokalnym indeksem SQLite.
''' </summary>
Public NotInheritable Class IndeksBiblioteki

    Public Const WersjaSchematu As Integer = 1

    Private Shared ReadOnly OpcjeJson As New JsonSerializerOptions With {
        .WriteIndented = True
    }

    Private ReadOnly _folderKonfiguracji As String
    Private ReadOnly _folderDanychOdtwarzalnych As String
    Private ReadOnly _sciezkaBazy As String
    Private ReadOnly _sciezkaListy As String
    Private ReadOnly _nazwaMuteksuListy As String
    Private ReadOnly _blokadaZapisu As New SemaphoreSlim(1, 1)

    Public Sub New(folderKonfiguracjiBiblioteki As String, folderIndeksuOdtwarzalnego As String)
        If String.IsNullOrWhiteSpace(folderKonfiguracjiBiblioteki) Then
            Throw New ArgumentException("Folder konfiguracji biblioteki nie może być pusty.", NameOf(folderKonfiguracjiBiblioteki))
        End If
        If String.IsNullOrWhiteSpace(folderIndeksuOdtwarzalnego) Then
            Throw New ArgumentException("Folder indeksu odtwarzalnego nie może być pusty.", NameOf(folderIndeksuOdtwarzalnego))
        End If

        _folderKonfiguracji = ZarzadcaLokalizacji.NormalizujSciezke(folderKonfiguracjiBiblioteki)
        _folderDanychOdtwarzalnych = ZarzadcaLokalizacji.NormalizujSciezke(folderIndeksuOdtwarzalnego)
        _sciezkaBazy = Path.Combine(_folderDanychOdtwarzalnych, "biblioteka.sqlite")
        _sciezkaListy = Path.Combine(_folderKonfiguracji, "lokalizacje.json")
        _nazwaMuteksuListy = "MapoTero_Lokalizacje_" & Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(_sciezkaListy.ToLowerInvariant())))
    End Sub

    Public ReadOnly Property SciezkaBazy As String
        Get
            Return _sciezkaBazy
        End Get
    End Property

    ''' <summary>Wczytuje lub tworzy profil biblioteki; wykrywa skopiowanie folderu przenośnego na inne miejsce/maszynę.</summary>
    Public Function WczytajLubUtworzProfil() As ProfilBiblioteki
        Directory.CreateDirectory(_folderKonfiguracji)
        Dim sciezkaProfilu = Path.Combine(_folderKonfiguracji, "profil.json")
        If File.Exists(sciezkaProfilu) Then
            Try
                Dim profil = JsonSerializer.Deserialize(Of ProfilBiblioteki)(File.ReadAllText(sciezkaProfilu))
                If profil IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(profil.IdProfilu) Then
                    Dim taSamaMaszyna = String.Equals(profil.NazwaMaszyny, Environment.MachineName, StringComparison.OrdinalIgnoreCase)
                    Dim taSamaSciezka = String.Equals(profil.SciezkaBazowa, _folderKonfiguracji, StringComparison.OrdinalIgnoreCase)
                    If Not taSamaMaszyna OrElse Not taSamaSciezka Then
                        ' Folder portable został przeniesiony/skopiowany – przydzielamy nowy niezależny identyfikator indeksu.
                        profil.IdProfilu = Guid.NewGuid().ToString("N")
                        profil.NazwaMaszyny = Environment.MachineName
                        profil.SciezkaBazowa = _folderKonfiguracji
                        ZapisAtomowy.Bajty(sciezkaProfilu, JsonSerializer.SerializeToUtf8Bytes(profil, OpcjeJson))
                    End If
                    Return profil
                End If
            Catch
            End Try
        End If

        Dim nowy As New ProfilBiblioteki With {
            .IdProfilu = Guid.NewGuid().ToString("N"),
            .NazwaMaszyny = Environment.MachineName,
            .SciezkaBazowa = _folderKonfiguracji
        }
        ZapisAtomowy.Bajty(sciezkaProfilu, JsonSerializer.SerializeToUtf8Bytes(nowy, OpcjeJson))
        Return nowy
    End Function

    ''' <summary>Zapisuje całą listę obserwowanych lokalizacji niezależnie od odbudowywalnego indeksu SQLite.</summary>
    Public Sub ZapiszLokalizacje(lokalizacje As IEnumerable(Of LokalizacjaBiblioteki))
        Dim lista = If(lokalizacje, Enumerable.Empty(Of LokalizacjaBiblioteki)()).ToList()
        PodBlokadaListy(Sub() ZapiszPlikListy(lista))
    End Sub

    ''' <summary>
    ''' Wczytuje trwałą listę obserwowanych lokalizacji. Uszkodzony plik jest odkładany do kopii, a błąd dostępu przerywa odczyt:
    ''' pusta lista w obu przypadkach kończyła się zapisem samego folderu domyślnego i utratą folderów użytkownika.
    ''' </summary>
    Public Function WczytajLokalizacje() As List(Of LokalizacjaBiblioteki)
        Dim lista As List(Of LokalizacjaBiblioteki) = Nothing
        PodBlokadaListy(Sub() lista = OdczytajPlikListy())
        Return lista
    End Function

    ''' <summary>Ścieżka kopii uszkodzonej listy folderów odłożonej przez ten obiekt (pusta, gdy lista była poprawna).</summary>
    Public Property KopiaUszkodzonejListy As String = ""

    ''' <summary>Dopisuje folder do listy zapisanej na dysku, zachowując zmiany z drugiej kopii programu.</summary>
    Public Sub DodajLokalizacje(lokalizacja As LokalizacjaBiblioteki)
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        ZmienListe(
            Sub(lista)
                If Not lista.Any(Function(l) String.Equals(l.OstatniaSciezka, lokalizacja.OstatniaSciezka, StringComparison.OrdinalIgnoreCase)) Then
                    lista.Add(lokalizacja)
                End If
            End Sub)
    End Sub

    ''' <summary>Zapisuje nową ścieżkę folderu wskazaną przez użytkownika.</summary>
    Public Sub ZapiszZmienionaLokalizacje(lokalizacja As LokalizacjaBiblioteki)
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        ZmienListe(
            Sub(lista)
                Dim indeks = lista.FindIndex(Function(l) CzyToSamoId(l, lokalizacja))
                If indeks >= 0 Then lista(indeks) = lokalizacja Else lista.Add(lokalizacja)
            End Sub)
    End Sub

    Public Sub UsunLokalizacjeZListy(idLokalizacji As String)
        ZmienListe(Sub(lista) lista.RemoveAll(Function(l) String.Equals(l.IdLokalizacji, idLokalizacji, StringComparison.OrdinalIgnoreCase)))
    End Sub

    ''' <summary>
    ''' Zapisuje wynik skanu (stan, datę, literę dysku) tylko dla folderów, które nadal są na liście. Zapis całej listy
    ''' z pamięci okna przywracał foldery odłączone i kasował dodane w tym czasie przez drugą kopię programu.
    ''' </summary>
    Public Sub AktualizujStanLokalizacji(lokalizacje As IEnumerable(Of LokalizacjaBiblioteki))
        Dim zmienione = If(lokalizacje, Enumerable.Empty(Of LokalizacjaBiblioteki)()).ToList()
        ZmienListe(
            Sub(lista)
                For Each wpis In lista
                    Dim nowa = zmienione.FirstOrDefault(Function(l) CzyToSamoId(l, wpis))
                    If nowa Is Nothing Then Continue For
                    If nowa.OstatniSkanUtc.HasValue AndAlso
                       (Not wpis.OstatniSkanUtc.HasValue OrElse nowa.OstatniSkanUtc.Value > wpis.OstatniSkanUtc.Value) Then
                        wpis.OstatniSkanUtc = nowa.OstatniSkanUtc
                    End If
                    'Inny wolumin albo ścieżka względna oznacza, że druga kopia programu zmieniła położenie folderu.
                    If String.Equals(wpis.IdWoluminu, nowa.IdWoluminu, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(wpis.SciezkaWzgledna, nowa.SciezkaWzgledna, StringComparison.OrdinalIgnoreCase) Then
                        wpis.OstatniaSciezka = nowa.OstatniaSciezka
                        wpis.NazwaWoluminu = nowa.NazwaWoluminu
                        wpis.Stan = nowa.Stan
                    End If
                Next
            End Sub)
    End Sub

    Private Shared Function CzyToSamoId(a As LokalizacjaBiblioteki, b As LokalizacjaBiblioteki) As Boolean
        Return String.Equals(a.IdLokalizacji, b.IdLokalizacji, StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub ZmienListe(zmiana As Action(Of List(Of LokalizacjaBiblioteki)))
        PodBlokadaListy(
            Sub()
                Dim lista = OdczytajPlikListy()
                zmiana(lista)
                ZapiszPlikListy(lista)
            End Sub)
    End Sub

    Private Function OdczytajPlikListy() As List(Of LokalizacjaBiblioteki)
        If Not File.Exists(_sciezkaListy) Then Return New List(Of LokalizacjaBiblioteki)()
        Try
            Dim lista = JsonSerializer.Deserialize(Of List(Of LokalizacjaBiblioteki))(File.ReadAllText(_sciezkaListy))
            Return If(lista, New List(Of LokalizacjaBiblioteki)()).Where(Function(l) l IsNot Nothing).ToList()
        Catch ex As JsonException
            Dim kopia = Path.Combine(_folderKonfiguracji,
                                     $"lokalizacje.uszkodzony-{DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture)}.json")
            File.Move(_sciezkaListy, kopia)
            KopiaUszkodzonejListy = kopia
            Return New List(Of LokalizacjaBiblioteki)()
        End Try
    End Function

    Private Sub ZapiszPlikListy(lista As List(Of LokalizacjaBiblioteki))
        Directory.CreateDirectory(_folderKonfiguracji)
        ZapisAtomowy.Bajty(_sciezkaListy, JsonSerializer.SerializeToUtf8Bytes(lista, OpcjeJson))
    End Sub

    Private Sub PodBlokadaListy(akcja As Action)
        Using mtx As New Mutex(False, _nazwaMuteksuListy)
            Dim przejeto As Boolean
            Try
                przejeto = mtx.WaitOne(TimeSpan.FromSeconds(5))
            Catch ex As AbandonedMutexException
                przejeto = True
            End Try
            If Not przejeto Then Throw New IOException("Lista folderów biblioteki jest zajęta przez inną operację programu. Spróbuj ponownie za chwilę.")
            Try
                akcja()
            Finally
                mtx.ReleaseMutex()
            End Try
        End Using
    End Sub

    ''' <summary>Zapewnia poprawną bazę SQLite; przy uszkodzeniu odbudowuje pusty schemat bez utraty lokalizacji.</summary>
    Public Sub ZapewnijBaze()
        Directory.CreateDirectory(_folderDanychOdtwarzalnych)
        If File.Exists(_sciezkaBazy) Then
            Try
                Using p = OtworzPolaczenie(tylkoDoOdczytu:=False)
                    Using k As New SQLiteCommand("PRAGMA quick_check;", p)
                        Dim wynik = Convert.ToString(k.ExecuteScalar(), CultureInfo.InvariantCulture)
                        If String.Equals(wynik, "ok", StringComparison.OrdinalIgnoreCase) Then
                            UtworzSchematJesliBrak(p)
                            Return
                        End If
                    End Using
                End Using
            Catch
            End Try

            ' Uszkodzony indeks – zwalniamy pule i usuwamy plik główny wraz z dziennikami WAL/SHM.
            SQLiteConnection.ClearAllPools()
            For Each plikBazy In {_sciezkaBazy, _sciezkaBazy & "-wal", _sciezkaBazy & "-shm", _sciezkaBazy & "-journal"}
                Try
                    If File.Exists(plikBazy) Then File.Delete(plikBazy)
                Catch
                End Try
            Next
        End If

        Using p = OtworzPolaczenie(tylkoDoOdczytu:=False)
            UtworzSchematJesliBrak(p)
        End Using
    End Sub

    ''' <summary>
    ''' Zapisuje wynik skanu dla podanej lokalizacji z przyrostowym pomijaniem niezmienionych metadanych.
    ''' Gdy skan został przerwany (także w trakcie odczytu metadanych), nie nadpisuje poprzednich zatwierdzonych wpisów.
    ''' Wpisy z folderów pominiętych przez skaner (brak dostępu, odłączony dysk) zostają bez zmian.
    ''' </summary>
    Public Function ZapiszRaportSkanowania(lokalizacja As LokalizacjaBiblioteki,
                                           raport As RaportSkanowaniaMap,
                                           Optional odczytajPonownie As Boolean = False,
                                           Optional ct As CancellationToken = Nothing) As WynikAktualizacjiIndeksu
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        If raport Is Nothing Then Throw New ArgumentNullException(NameOf(raport))

        If raport.Anulowano OrElse ct.IsCancellationRequested Then
            Return New WynikAktualizacjiIndeksu With {.PominietoZPowoduAnulowania = True}
        End If

        _blokadaZapisu.Wait(ct)
        Try
            ZapewnijBaze()

            Dim plikiLokalizacji = raport.Pliki _
                .Where(Function(f) ZarzadcaLokalizacji.CzyZagniezdzona(f.PelnaSciezka, lokalizacja.OstatniaSciezka)) _
                .ToList()
            Dim sesjeLokalizacji = raport.Sesje _
                .Where(Function(s) ZarzadcaLokalizacji.CzyZagniezdzona(s.FolderSesji, lokalizacja.OstatniaSciezka)) _
                .ToList()

            Dim licznikOdczytowMetadanych As Integer = 0
            Dim generacjaId As Long = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()

            Using p = OtworzPolaczenie(tylkoDoOdczytu:=False)
                Dim istniejaceOpracowania = WczytajIstniejaceOpracowaniaDlaLokalizacji(p, lokalizacja.IdLokalizacji)

                ' Przygotowanie nowych/zaktualizowanych opracowań przed krótką transakcją zapisu.
                Dim gotoweRekordy As New List(Of RekordOpracowaniaBiblioteki)()
                Dim najnowszeCzasySesji = ObliczNajnowszeCzasySesjiUtc(sesjeLokalizacji, plikiLokalizacji)
                Dim pominiete = If(raport.PominieteLokalizacje, Array.Empty(Of String)()).
                    Select(AddressOf ZarzadcaLokalizacji.NormalizujSciezke).ToList()
                Dim czyPominieta = Function(sciezka As String) pominiete.Any(Function(x) ZarzadcaLokalizacji.CzyZagniezdzona(sciezka, x))
                Dim dawnaGeoreferencja = WczytajZapamietanePlikiGeoreferencji(p, lokalizacja.IdLokalizacji)
                Dim obecnaGeoreferencja = OpiszPlikiGeoreferencji(lokalizacja, plikiLokalizacji)

                For Each s In sesjeLokalizacji
                    If ct.IsCancellationRequested Then Return New WynikAktualizacjiIndeksu With {.PominietoZPowoduAnulowania = True}
                    Dim wzgledna = ZarzadcaLokalizacji.SciezkaWzglednaDlaPliku(lokalizacja, s.FolderSesji)
                    Dim rozmiar = s.RozmiarSegmentowBajty + s.RozmiarKafliPomocniczychBajty + s.RozmiarKonfiguracjiIGeoBajty
                    Dim modyfikacja As DateTime = DateTime.MinValue
                    najnowszeCzasySesji.TryGetValue(ZarzadcaLokalizacji.NormalizujSciezke(s.FolderSesji), modyfikacja)
                    Dim poprzednie As RekordOpracowaniaBiblioteki = Nothing
                    istniejaceOpracowania.TryGetValue(KluczOpracowania(RodzajOpracowaniaBiblioteki.Sesja, wzgledna), poprzednie)

                    'Folder sesji bez dostępu ma w raporcie zerowy rozmiar, więc obowiązuje poprzedni wpis.
                    Dim bezZmian = poprzednie IsNot Nothing AndAlso
                                   (czyPominieta(s.FolderSesji) OrElse
                                    (Not odczytajPonownie AndAlso
                                     poprzednie.RozmiarBajty = rozmiar AndAlso
                                     poprzednie.ModyfikacjaUtc = modyfikacja AndAlso
                                     Not CzyOdczytDoPowtorzenia(poprzednie)))
                    If bezZmian Then
                        poprzednie.StanDostepnosci = lokalizacja.Stan
                        gotoweRekordy.Add(poprzednie)
                    Else
                        licznikOdczytowMetadanych += 1
                        Dim meta = MetadaneBiblioteki.OdczytajSesje(s.FolderSesji)
                        gotoweRekordy.Add(ZbudujRekordZMetadanych(lokalizacja, wzgledna, s.FolderSesji, rozmiar, modyfikacja, meta, poprzednie))
                    End If
                Next

                For Each f In plikiLokalizacji
                    If f.Klasyfikacja.Kategoria <> KategoriaPlikuMapy.GotoweOpracowanie Then Continue For
                    If ct.IsCancellationRequested Then Return New WynikAktualizacjiIndeksu With {.PominietoZPowoduAnulowania = True}
                    Dim wzgledna = ZarzadcaLokalizacji.SciezkaWzglednaDlaPliku(lokalizacja, f.PelnaSciezka)
                    Dim modyfikacja = NajnowszyCzasPlikuLubTowarzyszacychUtc(f.PelnaSciezka, f.OstatniaModyfikacjaUtc)
                    Dim poprzednie As RekordOpracowaniaBiblioteki = Nothing
                    istniejaceOpracowania.TryGetValue(KluczOpracowania(RodzajOpracowaniaBiblioteki.GotowaMapa, wzgledna), poprzednie)

                    If Not odczytajPonownie AndAlso poprzednie IsNot Nothing AndAlso
                       poprzednie.RozmiarBajty = f.RozmiarBajty AndAlso
                       poprzednie.ModyfikacjaUtc = modyfikacja AndAlso
                       Not CzyOdczytDoPowtorzenia(poprzednie) AndAlso
                       (Not CzyTiff(wzgledna) OrElse
                        PodpisGeoreferencji(wzgledna, dawnaGeoreferencja) = PodpisGeoreferencji(wzgledna, obecnaGeoreferencja)) Then
                        poprzednie.StanDostepnosci = lokalizacja.Stan
                        gotoweRekordy.Add(poprzednie)
                    Else
                        Dim meta As MetadaneOpracowaniaBiblioteki
                        If f.CzyTylkoWChmurze Then
                            'Otwarcie pliku kazałoby usłudze chmury pobrać całą mapę.
                            meta = MetadaneBiblioteki.DlaPlikuTylkoWChmurze(f.PelnaSciezka)
                        Else
                            licznikOdczytowMetadanych += 1
                            meta = MetadaneBiblioteki.OdczytajPlikMapy(f.PelnaSciezka)
                        End If
                        gotoweRekordy.Add(ZbudujRekordZMetadanych(lokalizacja, wzgledna, f.PelnaSciezka, f.RozmiarBajty, modyfikacja, meta, poprzednie))
                    End If
                Next

                If pominiete.Count > 0 Then
                    Dim zapisane As New HashSet(Of String)(gotoweRekordy.Select(Function(r) KluczOpracowania(r.Rodzaj, r.SciezkaWzgledna)), StringComparer.OrdinalIgnoreCase)
                    For Each stary In istniejaceOpracowania
                        If zapisane.Contains(stary.Key) Then Continue For
                        If Not czyPominieta(ZarzadcaLokalizacji.PelnaSciezkaDlaPliku(lokalizacja, stary.Value.SciezkaWzgledna)) Then Continue For
                        stary.Value.StanDostepnosci = lokalizacja.Stan
                        gotoweRekordy.Add(stary.Value)
                    Next
                End If

                Using tx = p.BeginTransaction()
                    UpsertLokalizacji(p, tx, lokalizacja)
                    ZapiszPrzebiegSkanowania(p, tx, raport)

                    Using delPliki As New SQLiteCommand("DELETE FROM Pliki WHERE IdLokalizacji = @id;", p, tx)
                        delPliki.Parameters.AddWithValue("@id", lokalizacja.IdLokalizacji)
                        delPliki.ExecuteNonQuery()
                    End Using

                    Using insPlik As New SQLiteCommand(
                        "INSERT INTO Pliki (IdPliku, IdLokalizacji, SciezkaWzgledna, Kategoria, KategoriaZajetosci, RozmiarBajty, ModyfikacjaUtc, CzyChroniony, CzySporny, GeneracjaId) " &
                        "VALUES (@idPliku, @idLok, @sciezka, @kat, @zaj, @rozm, @mod, @chr, @sp, @gen);", p, tx)
                        Dim pIdPliku = insPlik.Parameters.Add("@idPliku", System.Data.DbType.String)
                        Dim pIdLok = insPlik.Parameters.Add("@idLok", System.Data.DbType.String)
                        Dim pSciezka = insPlik.Parameters.Add("@sciezka", System.Data.DbType.String)
                        Dim pKat = insPlik.Parameters.Add("@kat", System.Data.DbType.Int32)
                        Dim pZaj = insPlik.Parameters.Add("@zaj", System.Data.DbType.Int32)
                        Dim pRozm = insPlik.Parameters.Add("@rozm", System.Data.DbType.Int64)
                        Dim pMod = insPlik.Parameters.Add("@mod", System.Data.DbType.String)
                        Dim pChr = insPlik.Parameters.Add("@chr", System.Data.DbType.Int32)
                        Dim pSp = insPlik.Parameters.Add("@sp", System.Data.DbType.Int32)
                        Dim pGen = insPlik.Parameters.Add("@gen", System.Data.DbType.Int64)

                        For Each f In plikiLokalizacji
                            pIdPliku.Value = Guid.NewGuid().ToString("N")
                            pIdLok.Value = lokalizacja.IdLokalizacji
                            pSciezka.Value = ZarzadcaLokalizacji.SciezkaWzglednaDlaPliku(lokalizacja, f.PelnaSciezka)
                            pKat.Value = CInt(f.Klasyfikacja.Kategoria)
                            pZaj.Value = CInt(f.Klasyfikacja.KategoriaZajetosci)
                            pRozm.Value = f.RozmiarBajty
                            pMod.Value = f.OstatniaModyfikacjaUtc.ToString("O", CultureInfo.InvariantCulture)
                            pChr.Value = If(f.Klasyfikacja.CzyChroniony, 1, 0)
                            pSp.Value = If(f.Klasyfikacja.CzySporny, 1, 0)
                            pGen.Value = generacjaId
                            insPlik.ExecuteNonQuery()
                        Next
                    End Using

                    Using delOpr As New SQLiteCommand("DELETE FROM Opracowania WHERE IdLokalizacji = @id;", p, tx)
                        delOpr.Parameters.AddWithValue("@id", lokalizacja.IdLokalizacji)
                        delOpr.ExecuteNonQuery()
                    End Using

                    For Each r In gotoweRekordy
                        WstawOpracowanie(p, tx, r, generacjaId)
                    Next

                    tx.Commit()
                End Using

                Return New WynikAktualizacjiIndeksu With {
                    .GeneracjaId = generacjaId,
                    .LiczbaZapisanychPlikow = plikiLokalizacji.Count,
                    .LiczbaZapisanychOpracowan = gotoweRekordy.Count,
                    .LiczbaOdczytowMetadanych = licznikOdczytowMetadanych,
                    .PominietoZPowoduAnulowania = False
                }
            End Using
        Finally
            _blokadaZapisu.Release()
        End Try
    End Function

    ''' <summary>Aktualizuje wyłącznie status dostępności lokalizacji (np. po odpięciu dysku), zachowując ostatnią kompletność.</summary>
    Public Sub OznaczStanLokalizacji(lokalizacja As LokalizacjaBiblioteki)
        If lokalizacja Is Nothing Then Throw New ArgumentNullException(NameOf(lokalizacja))
        _blokadaZapisu.Wait()
        Try
            ZapewnijBaze()
            Using p = OtworzPolaczenie(tylkoDoOdczytu:=False)
                Using tx = p.BeginTransaction()
                    UpsertLokalizacji(p, tx, lokalizacja)
                    Using k As New SQLiteCommand("UPDATE Opracowania SET StanDostepnosci = @stan WHERE IdLokalizacji = @id;", p, tx)
                        k.Parameters.AddWithValue("@stan", CInt(lokalizacja.Stan))
                        k.Parameters.AddWithValue("@id", lokalizacja.IdLokalizacji)
                        k.ExecuteNonQuery()
                    End Using
                    tx.Commit()
                End Using
            End Using
        Finally
            _blokadaZapisu.Release()
        End Try
    End Sub

    ''' <summary>Pobiera wszystkie zindeksowane opracowania (opcjonalnie z filtrem obwiedni WGS84).</summary>
    Public Function PobierzOpracowania(Optional filtrObwiedni As ProstokatGeo? = Nothing) As List(Of RekordOpracowaniaBiblioteki)
        Dim wynik As New List(Of RekordOpracowaniaBiblioteki)()
        If Not File.Exists(_sciezkaBazy) Then Return wynik

        Using p = OtworzPolaczenie(tylkoDoOdczytu:=True)
            Dim sql = "SELECT o.*, l.OstatniaSciezka " &
                      "FROM Opracowania o LEFT JOIN Lokalizacje l ON o.IdLokalizacji = l.IdLokalizacji "
            If filtrObwiedni.HasValue AndAlso filtrObwiedni.Value.Poprawny Then
                sql &= "WHERE o.MaxLat >= @minLat AND o.MinLat <= @maxLat AND o.MaxLon >= @minLon AND o.MinLon <= @maxLon "
            End If
            sql &= "ORDER BY o.ModyfikacjaUtc DESC;"

            Using k As New SQLiteCommand(sql, p)
                If filtrObwiedni.HasValue AndAlso filtrObwiedni.Value.Poprawny Then
                    Dim f = filtrObwiedni.Value
                    k.Parameters.AddWithValue("@minLat", f.Poludnie)
                    k.Parameters.AddWithValue("@maxLat", f.Polnoc)
                    k.Parameters.AddWithValue("@minLon", f.Zachod)
                    k.Parameters.AddWithValue("@maxLon", f.Wschod)
                End If
                Using r = k.ExecuteReader()
                    While r.Read()
                        wynik.Add(CzytajRekord(r))
                    End While
                End Using
            End Using
        End Using

        Return wynik
    End Function

    Private Function OtworzPolaczenie(tylkoDoOdczytu As Boolean) As SQLiteConnection
        Dim builder As New SQLiteConnectionStringBuilder With {
            .DataSource = _sciezkaBazy,
            .ReadOnly = tylkoDoOdczytu,
            .FailIfMissing = tylkoDoOdczytu,
            .Pooling = False,
            .DefaultTimeout = 3
        }
        Dim p As New SQLiteConnection(builder.ToString())
        Try
            p.Open()
            If Not tylkoDoOdczytu Then
                Using k As New SQLiteCommand("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;", p)
                    k.ExecuteNonQuery()
                End Using
            End If
            Return p
        Catch
            p.Dispose()
            Throw
        End Try
    End Function

    Private Shared Sub UtworzSchematJesliBrak(p As SQLiteConnection)
        Const sql As String =
            "CREATE TABLE IF NOT EXISTS MetadaneIndeksu (Klucz TEXT PRIMARY KEY, Wartosc TEXT NOT NULL);" &
            "INSERT OR IGNORE INTO MetadaneIndeksu (Klucz, Wartosc) VALUES ('wersja_schematu', '1');" &
            "CREATE TABLE IF NOT EXISTS Lokalizacje (" &
            "  IdLokalizacji TEXT PRIMARY KEY," &
            "  IdWoluminu TEXT NOT NULL," &
            "  NumerSeryjny INTEGER NULL," &
            "  NazwaWoluminu TEXT NOT NULL," &
            "  SciezkaWzgledna TEXT NOT NULL," &
            "  OstatniaSciezka TEXT NOT NULL," &
            "  OstatniSkanUtc TEXT NULL," &
            "  Stan INTEGER NOT NULL" &
            ");" &
            "CREATE TABLE IF NOT EXISTS Skanowania (" &
            "  IdSkanowania INTEGER PRIMARY KEY AUTOINCREMENT," &
            "  RozpoczetoUtc TEXT NOT NULL," &
            "  ZakonczonoUtc TEXT NOT NULL," &
            "  WynikCzesciowy INTEGER NOT NULL," &
            "  LiczbaPominietych INTEGER NOT NULL" &
            ");" &
            "CREATE TABLE IF NOT EXISTS Pliki (" &
            "  IdPliku TEXT PRIMARY KEY," &
            "  IdLokalizacji TEXT NOT NULL," &
            "  SciezkaWzgledna TEXT NOT NULL," &
            "  Kategoria INTEGER NOT NULL," &
            "  KategoriaZajetosci INTEGER NOT NULL," &
            "  RozmiarBajty INTEGER NOT NULL," &
            "  ModyfikacjaUtc TEXT NOT NULL," &
            "  CzyChroniony INTEGER NOT NULL," &
            "  CzySporny INTEGER NOT NULL," &
            "  GeneracjaId INTEGER NOT NULL" &
            ");" &
            "CREATE INDEX IF NOT EXISTS IX_Pliki_Lokalizacja ON Pliki (IdLokalizacji, SciezkaWzgledna);" &
            "CREATE TABLE IF NOT EXISTS Opracowania (" &
            "  IdOpracowania TEXT PRIMARY KEY," &
            "  IdLokalizacji TEXT NOT NULL," &
            "  SciezkaWzgledna TEXT NOT NULL," &
            "  Rodzaj INTEGER NOT NULL," &
            "  Format TEXT NOT NULL," &
            "  Nazwa TEXT NOT NULL," &
            "  RozmiarBajty INTEGER NOT NULL," &
            "  ModyfikacjaUtc TEXT NOT NULL," &
            "  DataPobrania TEXT NOT NULL," &
            "  KodEpsg INTEGER NULL," &
            "  CzyCrsObslugiwany INTEGER NOT NULL," &
            "  CzyNmt INTEGER NOT NULL," &
            "  MinLat REAL NULL," &
            "  MaxLat REAL NULL," &
            "  MinLon REAL NULL," &
            "  MaxLon REAL NULL," &
            "  ZrodloZasiegu INTEGER NOT NULL," &
            "  ZoomMin INTEGER NULL," &
            "  ZoomMax INTEGER NULL," &
            "  SzerokoscPx INTEGER NULL," &
            "  WysokoscPx INTEGER NULL," &
            "  WarstwyTekst TEXT NOT NULL," &
            "  Uwaga TEXT NOT NULL," &
            "  StanDostepnosci INTEGER NOT NULL," &
            "  StanKompletnosci INTEGER NOT NULL," &
            "  DataKontroliKompletnosciUtc TEXT NULL," &
            "  CzyArchiwalne INTEGER NOT NULL," &
            "  GeneracjaId INTEGER NOT NULL" &
            ");" &
            "CREATE INDEX IF NOT EXISTS IX_Opracowania_Lokalizacja ON Opracowania (IdLokalizacji, Rodzaj, SciezkaWzgledna);" &
            "CREATE INDEX IF NOT EXISTS IX_Opracowania_Granice ON Opracowania (MinLat, MaxLat, MinLon, MaxLon);" &
            "CREATE TABLE IF NOT EXISTS Skladniki (" &
            "  IdOpracowania TEXT NOT NULL," &
            "  IdPliku TEXT NOT NULL," &
            "  Rola TEXT NOT NULL," &
            "  PRIMARY KEY (IdOpracowania, IdPliku)" &
            ");" &
            "CREATE TABLE IF NOT EXISTS Powiazania (" &
            "  IdPowiazania TEXT PRIMARY KEY," &
            "  IdSesji TEXT NOT NULL," &
            "  IdOpracowania TEXT NOT NULL," &
            "  Status INTEGER NOT NULL," &
            "  DataUtworzeniaUtc TEXT NOT NULL" &
            ");"

        Using k As New SQLiteCommand(sql, p)
            k.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Function WczytajIstniejaceOpracowaniaDlaLokalizacji(p As SQLiteConnection, idLokalizacji As String) As Dictionary(Of String, RekordOpracowaniaBiblioteki)
        Dim wynik As New Dictionary(Of String, RekordOpracowaniaBiblioteki)(StringComparer.OrdinalIgnoreCase)
        Using k As New SQLiteCommand(
            "SELECT o.*, l.OstatniaSciezka FROM Opracowania o LEFT JOIN Lokalizacje l ON o.IdLokalizacji = l.IdLokalizacji WHERE o.IdLokalizacji = @id;", p)
            k.Parameters.AddWithValue("@id", idLokalizacji)
            Using r = k.ExecuteReader()
                While r.Read()
                    Dim rek = CzytajRekord(r)
                    wynik(KluczOpracowania(rek.Rodzaj, rek.SciezkaWzgledna)) = rek
                End While
            End Using
        End Using
        Return wynik
    End Function

    ''' <summary>
    ''' Wpis po nieudanym odczycie (plik zajęty lub dostępny tylko w chmurze) ma tę samą datę i rozmiar co plik,
    ''' więc bez ponowienia błąd zostawałby w bibliotece na stałe.
    ''' </summary>
    Private Shared Function CzyOdczytDoPowtorzenia(r As RekordOpracowaniaBiblioteki) As Boolean
        If String.IsNullOrEmpty(r.Uwaga) Then Return False
        If r.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja Then Return Not r.ZasiegWgs84.Poprawny
        Return Not r.SzerokoscPx.HasValue AndAlso Not r.ZoomMin.HasValue
    End Function

    Private Shared Function CzyTiff(sciezka As String) As Boolean
        Dim rozsz = Path.GetExtension(sciezka)
        Return rozsz.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozsz.Equals(".tiff", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Shared Function WczytajZapamietanePlikiGeoreferencji(p As SQLiteConnection, idLokalizacji As String) As Dictionary(Of String, String)
        Dim wynik As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        Using k As New SQLiteCommand("SELECT SciezkaWzgledna, RozmiarBajty, ModyfikacjaUtc FROM Pliki WHERE IdLokalizacji = @id AND Kategoria = @kat;", p)
            k.Parameters.AddWithValue("@id", idLokalizacji)
            k.Parameters.AddWithValue("@kat", CInt(KategoriaPlikuMapy.Georeferencja))
            Using r = k.ExecuteReader()
                While r.Read()
                    wynik(r.GetString(0)) = r.GetInt64(1).ToString(CultureInfo.InvariantCulture) & "|" & r.GetString(2)
                End While
            End Using
        End Using
        Return wynik
    End Function

    Private Shared Function OpiszPlikiGeoreferencji(lokalizacja As LokalizacjaBiblioteki, pliki As IEnumerable(Of WpisZeskanowanegoPliku)) As Dictionary(Of String, String)
        Dim wynik As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        For Each f In pliki
            If f.Klasyfikacja.Kategoria <> KategoriaPlikuMapy.Georeferencja Then Continue For
            wynik(ZarzadcaLokalizacji.SciezkaWzglednaDlaPliku(lokalizacja, f.PelnaSciezka)) =
                f.RozmiarBajty.ToString(CultureInfo.InvariantCulture) & "|" & f.OstatniaModyfikacjaUtc.ToString("O", CultureInfo.InvariantCulture)
        Next
        Return wynik
    End Function

    ''' <summary>Rozmiary i daty plików georeferencji rastra. Sama najnowsza data nie wykrywa dodania ani podmiany na plik starszy od rastra.</summary>
    Private Shared Function PodpisGeoreferencji(wzglednaTiff As String, pliki As Dictionary(Of String, String)) As String
        Return String.Join(";", {".tfw", ".tifw", ".tiffw", ".wld", ".prj"}.Select(
            Function(ext)
                Dim opis As String = Nothing
                Return If(pliki.TryGetValue(Path.ChangeExtension(wzglednaTiff, ext), opis), opis, "")
            End Function))
    End Function

    Private Shared Function KluczOpracowania(rodzaj As RodzajOpracowaniaBiblioteki, sciezkaWzgledna As String) As String
        Return CInt(rodzaj).ToString(CultureInfo.InvariantCulture) & "|" & sciezkaWzgledna
    End Function

    Private Shared Function ZbudujRekordZMetadanych(lok As LokalizacjaBiblioteki,
                                                    wzgledna As String,
                                                    pelnaSciezka As String,
                                                    rozmiar As Long,
                                                    modyfikacjaUtc As DateTime,
                                                    meta As MetadaneOpracowaniaBiblioteki,
                                                    poprzedni As RekordOpracowaniaBiblioteki) As RekordOpracowaniaBiblioteki
        Dim stanKompl = If(poprzedni IsNot Nothing, poprzedni.StanKompletnosci, StanKompletnosciOpracowania.NieSprawdzono)
        Dim dataKompl = poprzedni?.DataKontroliKompletnosciUtc
        If meta.Rodzaj = RodzajOpracowaniaBiblioteki.Sesja AndAlso Not meta.CzyBladOdczytu AndAlso lok.Stan = StanLokalizacji.Dostepna Then
            Try
                Dim scConf = Path.Combine(pelnaSciezka, "conf.txt")
                If File.Exists(scConf) Then
                    Dim conf = KonfiguracjaSesji.Wczytaj(scConf, NarzedziaTekstu.KodowanieSystemowe())
                    Dim styl = Siatka.StylZTekstu(If(conf.Numeracja = "", UstawieniaSilnika.NumeracjaDomyslna.Invoke(), conf.Numeracja))
                    Dim rap = KontrolaKompletnosciSesji.Sprawdz(pelnaSciezka, conf, styl)
                    If rap IsNot Nothing AndAlso rap.Wymagane > 0 Then
                        If rap.Brakujace > 0 Then
                            stanKompl = StanKompletnosciOpracowania.Niepelna
                        ElseIf rap.ZProblememWarstwy > 0 Then
                            stanKompl = StanKompletnosciOpracowania.ZProblemami
                        Else
                            stanKompl = StanKompletnosciOpracowania.Poprawna
                        End If
                        dataKompl = DateTime.UtcNow
                    End If
                End If
            Catch
            End Try
        End If
        Return New RekordOpracowaniaBiblioteki With {
            .IdOpracowania = If(poprzedni IsNot Nothing, poprzedni.IdOpracowania, Guid.NewGuid().ToString("N")),
            .IdLokalizacji = lok.IdLokalizacji,
            .SciezkaWzgledna = wzgledna,
            .PelnaSciezka = pelnaSciezka,
            .Rodzaj = meta.Rodzaj,
            .Format = meta.Format,
            .Nazwa = meta.Nazwa,
            .RozmiarBajty = rozmiar,
            .ModyfikacjaUtc = modyfikacjaUtc,
            .DataPobrania = meta.DataPobrania,
            .KodEpsg = meta.KodEpsg,
            .CzyCrsObslugiwany = meta.CzyCrsObslugiwany,
            .CzyNmt = meta.CzyWysokosciowyNmt,
            .ZasiegWgs84 = meta.ZasiegWgs84,
            .ZrodloZasiegu = meta.ZrodloZasiegu,
            .ZoomMin = meta.ZoomMin,
            .ZoomMax = meta.ZoomMax,
            .SzerokoscPx = meta.SzerokoscPx,
            .WysokoscPx = meta.WysokoscPx,
            .Warstwy = meta.Warstwy,
            .Uwaga = meta.Uwaga,
            .StanDostepnosci = lok.Stan,
            .StanKompletnosci = stanKompl,
            .DataKontroliKompletnosciUtc = dataKompl,
            .CzyArchiwalne = If(poprzedni IsNot Nothing, poprzedni.CzyArchiwalne, False)
        }
    End Function

    Private Shared Sub UpsertLokalizacji(p As SQLiteConnection, tx As SQLiteTransaction, lok As LokalizacjaBiblioteki)
        Using k As New SQLiteCommand(
            "INSERT INTO Lokalizacje (IdLokalizacji, IdWoluminu, NumerSeryjny, NazwaWoluminu, SciezkaWzgledna, OstatniaSciezka, OstatniSkanUtc, Stan) " &
            "VALUES (@id, @vol, @ser, @naz, @wzg, @ost, @skan, @stan) " &
            "ON CONFLICT(IdLokalizacji) DO UPDATE SET " &
            "IdWoluminu = excluded.IdWoluminu, NumerSeryjny = excluded.NumerSeryjny, NazwaWoluminu = excluded.NazwaWoluminu, " &
            "SciezkaWzgledna = excluded.SciezkaWzgledna, OstatniaSciezka = excluded.OstatniaSciezka, OstatniSkanUtc = excluded.OstatniSkanUtc, Stan = excluded.Stan;", p, tx)
            k.Parameters.AddWithValue("@id", lok.IdLokalizacji)
            k.Parameters.AddWithValue("@vol", If(lok.IdWoluminu, ""))
            k.Parameters.AddWithValue("@ser", If(lok.NumerSeryjny.HasValue, CObj(lok.NumerSeryjny.Value), DBNull.Value))
            k.Parameters.AddWithValue("@naz", If(lok.NazwaWoluminu, ""))
            k.Parameters.AddWithValue("@wzg", If(lok.SciezkaWzgledna, ""))
            k.Parameters.AddWithValue("@ost", If(lok.OstatniaSciezka, ""))
            k.Parameters.AddWithValue("@skan", If(lok.OstatniSkanUtc.HasValue, CObj(lok.OstatniSkanUtc.Value.ToString("O", CultureInfo.InvariantCulture)), DBNull.Value))
            k.Parameters.AddWithValue("@stan", CInt(lok.Stan))
            k.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub ZapiszPrzebiegSkanowania(p As SQLiteConnection, tx As SQLiteTransaction, raport As RaportSkanowaniaMap)
        Using k As New SQLiteCommand(
            "INSERT INTO Skanowania (RozpoczetoUtc, ZakonczonoUtc, WynikCzesciowy, LiczbaPominietych) VALUES (@start, @stop, @czesc, @pom);", p, tx)
            k.Parameters.AddWithValue("@start", raport.RozpoczetoUtc.ToString("O", CultureInfo.InvariantCulture))
            k.Parameters.AddWithValue("@stop", raport.ZakonczonoUtc.ToString("O", CultureInfo.InvariantCulture))
            k.Parameters.AddWithValue("@czesc", If(raport.WynikCzesciowy, 1, 0))
            k.Parameters.AddWithValue("@pom", raport.LiczbaPominietychFolderow)
            k.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Sub WstawOpracowanie(p As SQLiteConnection, tx As SQLiteTransaction, r As RekordOpracowaniaBiblioteki, generacjaId As Long)
        Using k As New SQLiteCommand(
            "INSERT INTO Opracowania (IdOpracowania, IdLokalizacji, SciezkaWzgledna, Rodzaj, Format, Nazwa, RozmiarBajty, ModyfikacjaUtc, DataPobrania, " &
            "KodEpsg, CzyCrsObslugiwany, CzyNmt, MinLat, MaxLat, MinLon, MaxLon, ZrodloZasiegu, ZoomMin, ZoomMax, SzerokoscPx, WysokoscPx, " &
            "WarstwyTekst, Uwaga, StanDostepnosci, StanKompletnosci, DataKontroliKompletnosciUtc, CzyArchiwalne, GeneracjaId) " &
            "VALUES (@id, @lok, @sciezka, @rodz, @fmt, @naz, @rozm, @mod, @pob, @epsg, @crsOk, @nmt, @minLat, @maxLat, @minLon, @maxLon, @zrodlo, " &
            "@zMin, @zMax, @szer, @wys, @warstwy, @uwaga, @dost, @kompl, @dataKontr, @arch, @gen);", p, tx)
            k.Parameters.AddWithValue("@id", r.IdOpracowania)
            k.Parameters.AddWithValue("@lok", r.IdLokalizacji)
            k.Parameters.AddWithValue("@sciezka", r.SciezkaWzgledna)
            k.Parameters.AddWithValue("@rodz", CInt(r.Rodzaj))
            k.Parameters.AddWithValue("@fmt", r.Format)
            k.Parameters.AddWithValue("@naz", r.Nazwa)
            k.Parameters.AddWithValue("@rozm", r.RozmiarBajty)
            k.Parameters.AddWithValue("@mod", r.ModyfikacjaUtc.ToString("O", CultureInfo.InvariantCulture))
            k.Parameters.AddWithValue("@pob", If(r.DataPobrania, ""))
            k.Parameters.AddWithValue("@epsg", If(r.KodEpsg.HasValue, CObj(r.KodEpsg.Value), DBNull.Value))
            k.Parameters.AddWithValue("@crsOk", If(r.CzyCrsObslugiwany, 1, 0))
            k.Parameters.AddWithValue("@nmt", If(r.CzyNmt, 1, 0))
            If r.ZasiegWgs84.Poprawny Then
                k.Parameters.AddWithValue("@minLat", r.ZasiegWgs84.Poludnie)
                k.Parameters.AddWithValue("@maxLat", r.ZasiegWgs84.Polnoc)
                k.Parameters.AddWithValue("@minLon", r.ZasiegWgs84.Zachod)
                k.Parameters.AddWithValue("@maxLon", r.ZasiegWgs84.Wschod)
            Else
                k.Parameters.AddWithValue("@minLat", DBNull.Value)
                k.Parameters.AddWithValue("@maxLat", DBNull.Value)
                k.Parameters.AddWithValue("@minLon", DBNull.Value)
                k.Parameters.AddWithValue("@maxLon", DBNull.Value)
            End If
            k.Parameters.AddWithValue("@zrodlo", CInt(r.ZrodloZasiegu))
            k.Parameters.AddWithValue("@zMin", If(r.ZoomMin.HasValue, CObj(r.ZoomMin.Value), DBNull.Value))
            k.Parameters.AddWithValue("@zMax", If(r.ZoomMax.HasValue, CObj(r.ZoomMax.Value), DBNull.Value))
            k.Parameters.AddWithValue("@szer", If(r.SzerokoscPx.HasValue, CObj(r.SzerokoscPx.Value), DBNull.Value))
            k.Parameters.AddWithValue("@wys", If(r.WysokoscPx.HasValue, CObj(r.WysokoscPx.Value), DBNull.Value))
            k.Parameters.AddWithValue("@warstwy", String.Join("|", If(r.Warstwy, Array.Empty(Of String)())))
            k.Parameters.AddWithValue("@uwaga", If(r.Uwaga, ""))
            k.Parameters.AddWithValue("@dost", CInt(r.StanDostepnosci))
            k.Parameters.AddWithValue("@kompl", CInt(r.StanKompletnosci))
            k.Parameters.AddWithValue("@dataKontr", If(r.DataKontroliKompletnosciUtc.HasValue, CObj(r.DataKontroliKompletnosciUtc.Value.ToString("O", CultureInfo.InvariantCulture)), DBNull.Value))
            k.Parameters.AddWithValue("@arch", If(r.CzyArchiwalne, 1, 0))
            k.Parameters.AddWithValue("@gen", generacjaId)
            k.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Function CzytajRekord(r As SQLiteDataReader) As RekordOpracowaniaBiblioteki
        Dim wzgledna = Convert.ToString(r("SciezkaWzgledna"), CultureInfo.InvariantCulture)
        Dim ostatniaLok = If(r("OstatniaSciezka") Is DBNull.Value, "", Convert.ToString(r("OstatniaSciezka"), CultureInfo.InvariantCulture))
        Dim pelna = If(String.IsNullOrEmpty(ostatniaLok), "",
                       If(wzgledna = "." OrElse String.IsNullOrEmpty(wzgledna), ostatniaLok, Path.Combine(ostatniaLok, wzgledna)))

        Dim zasieg As ProstokatGeo
        If r("MinLat") IsNot DBNull.Value AndAlso r("MaxLat") IsNot DBNull.Value AndAlso
           r("MinLon") IsNot DBNull.Value AndAlso r("MaxLon") IsNot DBNull.Value Then
            zasieg = New ProstokatGeo(
                Convert.ToDouble(r("MaxLat"), CultureInfo.InvariantCulture),
                Convert.ToDouble(r("MinLat"), CultureInfo.InvariantCulture),
                Convert.ToDouble(r("MaxLon"), CultureInfo.InvariantCulture),
                Convert.ToDouble(r("MinLon"), CultureInfo.InvariantCulture))
        End If

        Dim warstwyTekst = Convert.ToString(r("WarstwyTekst"), CultureInfo.InvariantCulture)
        Dim warstwy = If(String.IsNullOrEmpty(warstwyTekst),
                         Array.Empty(Of String)(),
                         warstwyTekst.Split("|"c, StringSplitOptions.RemoveEmptyEntries))

        Dim dataKontr As DateTime? = Nothing
        If r("DataKontroliKompletnosciUtc") IsNot DBNull.Value Then
            Dim dt As DateTime
            If DateTime.TryParse(Convert.ToString(r("DataKontroliKompletnosciUtc"), CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, dt) Then
                dataKontr = dt
            End If
        End If

        Dim modyfikacjaUtc As DateTime
        If Not DateTime.TryParse(Convert.ToString(r("ModyfikacjaUtc"), CultureInfo.InvariantCulture), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, modyfikacjaUtc) Then
            modyfikacjaUtc = DateTime.MinValue
        End If

        Return New RekordOpracowaniaBiblioteki With {
            .IdOpracowania = Convert.ToString(r("IdOpracowania"), CultureInfo.InvariantCulture),
            .IdLokalizacji = Convert.ToString(r("IdLokalizacji"), CultureInfo.InvariantCulture),
            .SciezkaWzgledna = wzgledna,
            .PelnaSciezka = pelna,
            .Rodzaj = CType(Convert.ToInt32(r("Rodzaj"), CultureInfo.InvariantCulture), RodzajOpracowaniaBiblioteki),
            .Format = Convert.ToString(r("Format"), CultureInfo.InvariantCulture),
            .Nazwa = Convert.ToString(r("Nazwa"), CultureInfo.InvariantCulture),
            .RozmiarBajty = Convert.ToInt64(r("RozmiarBajty"), CultureInfo.InvariantCulture),
            .ModyfikacjaUtc = modyfikacjaUtc,
            .DataPobrania = Convert.ToString(r("DataPobrania"), CultureInfo.InvariantCulture),
            .KodEpsg = If(r("KodEpsg") Is DBNull.Value, CType(Nothing, Integer?), Convert.ToInt32(r("KodEpsg"), CultureInfo.InvariantCulture)),
            .CzyCrsObslugiwany = Convert.ToInt32(r("CzyCrsObslugiwany"), CultureInfo.InvariantCulture) <> 0,
            .CzyNmt = Convert.ToInt32(r("CzyNmt"), CultureInfo.InvariantCulture) <> 0,
            .ZasiegWgs84 = zasieg,
            .ZrodloZasiegu = CType(Convert.ToInt32(r("ZrodloZasiegu"), CultureInfo.InvariantCulture), ZrodloZasieguBiblioteki),
            .ZoomMin = If(r("ZoomMin") Is DBNull.Value, CType(Nothing, Integer?), Convert.ToInt32(r("ZoomMin"), CultureInfo.InvariantCulture)),
            .ZoomMax = If(r("ZoomMax") Is DBNull.Value, CType(Nothing, Integer?), Convert.ToInt32(r("ZoomMax"), CultureInfo.InvariantCulture)),
            .SzerokoscPx = If(r("SzerokoscPx") Is DBNull.Value, CType(Nothing, Integer?), Convert.ToInt32(r("SzerokoscPx"), CultureInfo.InvariantCulture)),
            .WysokoscPx = If(r("WysokoscPx") Is DBNull.Value, CType(Nothing, Integer?), Convert.ToInt32(r("WysokoscPx"), CultureInfo.InvariantCulture)),
            .Warstwy = warstwy,
            .Uwaga = Convert.ToString(r("Uwaga"), CultureInfo.InvariantCulture),
            .StanDostepnosci = CType(Convert.ToInt32(r("StanDostepnosci"), CultureInfo.InvariantCulture), StanLokalizacji),
            .StanKompletnosci = CType(Convert.ToInt32(r("StanKompletnosci"), CultureInfo.InvariantCulture), StanKompletnosciOpracowania),
            .DataKontroliKompletnosciUtc = dataKontr,
            .CzyArchiwalne = Convert.ToInt32(r("CzyArchiwalne"), CultureInfo.InvariantCulture) <> 0
        }
    End Function

    ''' <summary>
    ''' Usuwa z indeksu foldery, których nie ma już na liście. Zostawały po odbudowie uszkodzonej listy i po skanie,
    ''' który skończył się po odłączeniu folderu.
    ''' </summary>
    Public Sub UsunWpisySpozaListy(lokalizacje As IEnumerable(Of LokalizacjaBiblioteki))
        If lokalizacje Is Nothing OrElse Not File.Exists(_sciezkaBazy) Then Return
        Dim znane As New HashSet(Of String)(lokalizacje.Select(Function(l) l.IdLokalizacji), StringComparer.OrdinalIgnoreCase)
        Dim zbedne As New List(Of String)()
        Using p = OtworzPolaczenie(tylkoDoOdczytu:=True)
            Using k As New SQLiteCommand("SELECT IdLokalizacji FROM Lokalizacje UNION SELECT IdLokalizacji FROM Opracowania;", p)
                Using r = k.ExecuteReader()
                    While r.Read()
                        If Not znane.Contains(r.GetString(0)) Then zbedne.Add(r.GetString(0))
                    End While
                End Using
            End Using
        End Using
        For Each id In zbedne
            UsunLokalizacje(id)
        Next
    End Sub

    ''' <summary>
    ''' Pomija powtórzenia tej samej mapy, gdy użytkownik obserwuje folder i jego podfolder. Kolejność listy się nie zmienia,
    ''' a z powtórzeń zostaje wpis dostępny, przy równym stanie - z folderu nadrzędnego.
    ''' </summary>
    Public Shared Function BezPowtorzen(rekordy As IEnumerable(Of RekordOpracowaniaBiblioteki)) As List(Of RekordOpracowaniaBiblioteki)
        Dim wynik As New List(Of RekordOpracowaniaBiblioteki)()
        Dim pozycje As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
        For Each r In rekordy
            Dim klucz = KluczOpracowania(r.Rodzaj, r.PelnaSciezka)
            Dim indeks As Integer
            If String.IsNullOrEmpty(r.PelnaSciezka) Then
                wynik.Add(r)
            ElseIf Not pozycje.TryGetValue(klucz, indeks) Then
                pozycje(klucz) = wynik.Count
                wynik.Add(r)
            Else
                Dim dotychczasowy = wynik(indeks)
                Dim lepszaDostepnosc = (r.StanDostepnosci = StanLokalizacji.Dostepna).CompareTo(dotychczasowy.StanDostepnosci = StanLokalizacji.Dostepna)
                If lepszaDostepnosc > 0 OrElse
                   (lepszaDostepnosc = 0 AndAlso r.SciezkaWzgledna.Length > dotychczasowy.SciezkaWzgledna.Length) Then
                    wynik(indeks) = r
                End If
            End If
        Next
        Return wynik
    End Function

    Public Sub UsunLokalizacje(idLokalizacji As String)
        If String.IsNullOrWhiteSpace(idLokalizacji) Then Return
        _blokadaZapisu.Wait()
        Try
            Using p = OtworzPolaczenie(tylkoDoOdczytu:=False)
                Using tx = p.BeginTransaction()
                    For Each sql In {
                        "DELETE FROM Opracowania WHERE IdLokalizacji = @id;",
                        "DELETE FROM Pliki WHERE IdLokalizacji = @id;",
                        "DELETE FROM Lokalizacje WHERE IdLokalizacji = @id;"
                    }
                        Using k As New SQLiteCommand(sql, p, tx)
                            k.Parameters.AddWithValue("@id", idLokalizacji)
                            k.ExecuteNonQuery()
                        End Using
                    Next
                    tx.Commit()
                End Using
            End Using
        Finally
            _blokadaZapisu.Release()
        End Try
    End Sub

    Private Shared Function ObliczNajnowszeCzasySesjiUtc(sesje As IReadOnlyList(Of WpisZeskanowanejSesji),
                                                         pliki As IReadOnlyList(Of WpisZeskanowanegoPliku)) As Dictionary(Of String, DateTime)
        Dim wyniki As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
        If sesje.Count = 0 Then Return wyniki
        For Each s In sesje
            wyniki(ZarzadcaLokalizacji.NormalizujSciezke(s.FolderSesji)) = DateTime.MinValue
        Next
        ' Dla każdego pliku przechodzimy w górę po katalogach (typowo 1-3 poziomy) zamiast O(S * P).
        For Each f In pliki
            Dim kat = Path.GetDirectoryName(ZarzadcaLokalizacji.NormalizujSciezke(f.PelnaSciezka))
            While Not String.IsNullOrEmpty(kat)
                Dim dotychczasowy As DateTime
                If wyniki.TryGetValue(kat, dotychczasowy) Then
                    If f.OstatniaModyfikacjaUtc > dotychczasowy Then
                        wyniki(kat) = f.OstatniaModyfikacjaUtc
                    End If
                End If
                Dim rodzic = Path.GetDirectoryName(kat)
                If String.Equals(rodzic, kat, StringComparison.OrdinalIgnoreCase) Then Exit While
                kat = rodzic
            End While
        Next
        Return wyniki
    End Function

    Private Shared Function NajnowszyCzasSesjiUtc(folderSesji As String, pliki As IReadOnlyList(Of WpisZeskanowanegoPliku)) As DateTime
        Dim maks = DateTime.MinValue
        For Each f In pliki
            If ZarzadcaLokalizacji.CzyZagniezdzona(f.PelnaSciezka, folderSesji) AndAlso f.OstatniaModyfikacjaUtc > maks Then
                maks = f.OstatniaModyfikacjaUtc
            End If
        Next
        Return maks
    End Function

    Private Shared Function NajnowszyCzasPlikuLubTowarzyszacychUtc(sciezkaPliku As String, bazowyUtc As DateTime) As DateTime
        Dim maks = bazowyUtc
        Dim rozsz = Path.GetExtension(sciezkaPliku)
        If rozsz.Equals(".tif", StringComparison.OrdinalIgnoreCase) OrElse rozsz.Equals(".tiff", StringComparison.OrdinalIgnoreCase) Then
            Dim katalog = If(Path.GetDirectoryName(sciezkaPliku), "")
            Dim baza = Path.Combine(katalog, Path.GetFileNameWithoutExtension(sciezkaPliku))
            For Each ext In {".tfw", ".tifw", ".wld", ".prj"}
                Dim kandydat = baza & ext
                If File.Exists(kandydat) Then
                    Dim dt = File.GetLastWriteTimeUtc(kandydat)
                    If dt > maks Then maks = dt
                End If
            Next
        End If
        Return maks
    End Function

End Class
