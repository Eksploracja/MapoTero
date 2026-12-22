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
Imports System.Text.Json
Imports MapoTero.Core

''' <summary>Wpis historii pojedynczej próby wykonania zadania kolejki.</summary>
Public NotInheritable Class RekordProbyKolejki
    Public Property Id As Long
    Public Property IdZadania As String = ""
    Public Property RozpoczecieUtc As DateTime
    Public Property ZakonczenieUtc As DateTime
    Public Property StanKoncowy As StanZadaniaKolejki
    Public Property Komunikat As String = ""
End Class

''' <summary>Zapisany wynik pliku utworzonego przez zadanie kolejki.</summary>
Public NotInheritable Class RekordWynikuKolejki
    Public Property Id As Long
    Public Property IdZadania As String = ""
    Public Property SciezkaPliku As String = ""
    Public Property RozmiarBajty As Long
    Public Property UtworzonoUtc As DateTime
End Class

''' <summary>
''' Trwały magazyn kolejki zadań w bazie SQLite (<c>kolejka.sqlite</c>).
''' Zapisuje definicje zadań w krótkich transakcjach i bezpiecznie przełącza przerwane stany aktywne po restarcie.
''' </summary>
Public NotInheritable Class MagazynKolejki

    Private ReadOnly _sciezkaBazy As String
    Private ReadOnly _blokada As New Object()

    Public ReadOnly Property SciezkaBazy As String
        Get
            Return _sciezkaBazy
        End Get
    End Property

    Public Sub New(sciezkaBazy As String)
        If String.IsNullOrWhiteSpace(sciezkaBazy) Then
            Throw New ArgumentException("Podaj ścieżkę bazy kolejki.", NameOf(sciezkaBazy))
        End If
        _sciezkaBazy = Path.GetFullPath(sciezkaBazy)
        Inicjalizuj()

        ' Zadania w stanie aktywnym są przerwane tylko wtedy, gdy nikt nie wykonuje kolejki. Druga instancja programu nie może
        ' ich przestawić na „Wstrzymane”, bo pierwsza nadal nad nimi pracuje.
        Using blokada = BlokadyZasobow.SprobujUzyskacSzczegolowo(Path.GetDirectoryName(_sciezkaBazy), TrybBlokadyZasobu.Wylaczny)
            If blokada.Stan <> StanUzyskaniaBlokady.ZasobZajety Then NaprawPrzerwaneZadania()
        End Using
    End Sub

    Private Function OpisUszkodzonejBazy() As String
        Return $"Plik kolejki zadań jest uszkodzony i program go nie zmieni: {_sciezkaBazy}. " &
               "Aby korzystać z nowej, pustej kolejki, zmień nazwę tego pliku."
    End Function

    Public Shared Function DomyslnaSciezka(folderDanych As String) As String
        Return Path.Combine(folderDanych, "kolejka", "kolejka.sqlite")
    End Function

    Private Function Polacz() As SQLiteConnection
        Dim folder = Path.GetDirectoryName(_sciezkaBazy)
        If Not String.IsNullOrEmpty(folder) Then Directory.CreateDirectory(folder)
        Dim pol As New SQLiteConnection($"Data Source={_sciezkaBazy};Version=3;Pooling=False;BusyTimeout=5000;")
        pol.Open()
        Return pol
    End Function

    Private Const AktualnaWersjaSchematu As Integer = 1
    Private Const PorzadekListy As String = "ORDER BY kolejnosc ASC, utworzono_utc ASC, rowid ASC"

    Private Sub Inicjalizuj()
        SyncLock _blokada
            If File.Exists(_sciezkaBazy) AndAlso New FileInfo(_sciezkaBazy).Length > 0 Then
                Try
                    Using polCheck = Polacz()
                        Using cmdCheck = polCheck.CreateCommand()
                            cmdCheck.CommandText = "PRAGMA quick_check;"
                            Dim wynik = Convert.ToString(cmdCheck.ExecuteScalar())
                            If Not String.Equals(wynik, "ok", StringComparison.OrdinalIgnoreCase) Then
                                Throw New InvalidDataException(OpisUszkodzonejBazy())
                            End If
                            cmdCheck.CommandText = "PRAGMA user_version;"
                            Dim wersja = Convert.ToInt32(cmdCheck.ExecuteScalar())
                            If wersja > AktualnaWersjaSchematu Then
                                Throw New InvalidDataException($"Baza kolejki zadań pochodzi z nowszej wersji programu (schemat {wersja}).")
                            End If
                        End Using
                    End Using
                Catch ex As SQLiteException When ex.ResultCode = SQLiteErrorCode.NotADb OrElse ex.ResultCode = SQLiteErrorCode.Corrupt
                    Throw New InvalidDataException(OpisUszkodzonejBazy(), ex)
                End Try
                Dim kopia = _sciezkaBazy & ".bak"
                If Not File.Exists(kopia) Then
                    File.Copy(_sciezkaBazy, kopia, overwrite:=True)
                End If
            End If
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = $"PRAGMA user_version = {AktualnaWersjaSchematu};
CREATE TABLE IF NOT EXISTS Zadania (
    id TEXT PRIMARY KEY,
    kolejnosc INTEGER NOT NULL,
    stan INTEGER NOT NULL,
    komunikat_stanu TEXT NOT NULL,
    konfiguracja_json TEXT NOT NULL,
    utworzono_utc TEXT NOT NULL,
    zaktualizowano_utc TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Proby (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    id_zadania TEXT NOT NULL,
    rozpoczecie_utc TEXT NOT NULL,
    zakonczenie_utc TEXT NOT NULL,
    stan_koncowy INTEGER NOT NULL,
    komunikat TEXT NOT NULL
);
CREATE TABLE IF NOT EXISTS Wyniki (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    id_zadania TEXT NOT NULL,
    sciezka_pliku TEXT NOT NULL,
    rozmiar_bajty INTEGER NOT NULL,
    utworzono_utc TEXT NOT NULL
);"
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    ''' <summary>
    ''' Przestawia zadania pozostawione w stanie aktywnym (awaria programu lub błąd zapisu stanu) na „Wstrzymane” albo
    ''' „Wymaga decyzji”. Wywołujący musi mieć blokadę folderu kolejki albo pewność, że nikt jej nie wykonuje.
    ''' </summary>
    Friend Sub NaprawPrzerwaneZadania()
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim doNaprawy As New List(Of (Id As String, Stan As StanZadaniaKolejki, Json As String))
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "SELECT id, stan, konfiguracja_json FROM Zadania"
                        Using r = cmd.ExecuteReader()
                            While r.Read()
                                Dim stan = CType(r.GetInt32(1), StanZadaniaKolejki)
                                If RegulyStanuKolejki.CzyAktywne(stan) Then doNaprawy.Add((r.GetString(0), stan, r.GetString(2)))
                            End While
                        End Using
                    End Using

                    For Each pozycja In doNaprawy
                        ZapiszStan(pol, tr, pozycja.Id, pozycja.Json, RegulyStanuKolejki.StanPoRestarcie(pozycja.Stan),
                                   If(pozycja.Stan = StanZadaniaKolejki.Zatwierdzanie,
                                      "Przerwane podczas zatwierdzania wyniku – przed ponownym uruchomieniem sprawdź plik docelowy.",
                                      "Przerwane podczas poprzedniej pracy programu – gotowe do wznowienia."))
                    Next
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    ''' <summary>Definicja zadania albo Nothing, gdy zapis jest nieczytelny (uszkodzony lub z nowszej wersji programu).</summary>
    Private Shared Function OdczytajDefinicje(json As String) As DefinicjaZadaniaKolejki
        Try
            Return DefinicjaZadaniaKolejki.ZJson(json)
        Catch ex As Exception When TypeOf ex Is JsonException OrElse TypeOf ex Is ArgumentException OrElse
                                   TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is NotSupportedException
            Return Nothing
        End Try
    End Function

    ''' <summary>
    ''' Zadanie z wiersza (id, kolejnosc, stan, komunikat_stanu, konfiguracja_json). Nieczytelna definicja daje wpis, który
    ''' można tylko usunąć - dawniej jeden taki wiersz uniemożliwiał otwarcie całej kolejki.
    ''' </summary>
    Private Shared Function OdczytajWiersz(r As SQLiteDataReader) As DefinicjaZadaniaKolejki
        Dim def = OdczytajDefinicje(r.GetString(4))
        If def Is Nothing Then
            Return New DefinicjaZadaniaKolejki With {
                .Id = r.GetString(0),
                .Nazwa = "Nieczytelne zadanie",
                .Kolejnosc = r.GetInt32(1),
                .Stan = StanZadaniaKolejki.Anulowane,
                .KomunikatStanu = "Nie można odczytać parametrów zadania. Usuń je z listy i dodaj ponownie."
            }
        End If
        def.Id = r.GetString(0)
        def.Kolejnosc = r.GetInt32(1)
        def.Stan = CType(r.GetInt32(2), StanZadaniaKolejki)
        def.KomunikatStanu = r.GetString(3)
        Return def
    End Function

    Private Shared Sub ZapiszStan(pol As SQLiteConnection, tr As SQLiteTransaction, idZadania As String, json As String,
                                  nowyStan As StanZadaniaKolejki, komunikat As String)
        Dim def = OdczytajDefinicje(json)
        If def IsNot Nothing Then
            def.Stan = nowyStan
            def.KomunikatStanu = If(komunikat, "")
            json = def.DoJson()
        End If
        Using upd = pol.CreateCommand()
            upd.Transaction = tr
            upd.CommandText = "UPDATE Zadania SET stan = @s, komunikat_stanu = @k, konfiguracja_json = @j, zaktualizowano_utc = @u WHERE id = @id"
            upd.Parameters.AddWithValue("@s", CInt(nowyStan))
            upd.Parameters.AddWithValue("@k", If(komunikat, ""))
            upd.Parameters.AddWithValue("@j", json)
            upd.Parameters.AddWithValue("@u", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture))
            upd.Parameters.AddWithValue("@id", idZadania)
            upd.ExecuteNonQuery()
        End Using
    End Sub

    Private Shared Function OdczytajStanIJson(pol As SQLiteConnection, tr As SQLiteTransaction,
                                              idZadania As String) As (Istnieje As Boolean, Stan As StanZadaniaKolejki, Json As String)
        Using sel = pol.CreateCommand()
            sel.Transaction = tr
            sel.CommandText = "SELECT stan, konfiguracja_json FROM Zadania WHERE id = @id"
            sel.Parameters.AddWithValue("@id", idZadania)
            Using r = sel.ExecuteReader()
                If Not r.Read() Then Return (False, StanZadaniaKolejki.Anulowane, "")
                Return (True, CType(r.GetInt32(0), StanZadaniaKolejki), r.GetString(1))
            End Using
        End Using
    End Function

    Public Sub Dodaj(zadanie As DefinicjaZadaniaKolejki)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim kopia = zadanie.Kopia()
        Dim teraz = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)

        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    If kopia.Kolejnosc <= 0 Then
                        Using cmdMax = pol.CreateCommand()
                            cmdMax.Transaction = tr
                            cmdMax.CommandText = "SELECT COALESCE(MAX(kolejnosc), 0) + 1 FROM Zadania"
                            kopia.Kolejnosc = Convert.ToInt32(cmdMax.ExecuteScalar(), CultureInfo.InvariantCulture)
                        End Using
                    End If

                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "
INSERT INTO Zadania (id, kolejnosc, stan, komunikat_stanu, konfiguracja_json, utworzono_utc, zaktualizowano_utc)
VALUES (@id, @kol, @stan, @kom, @json, @utw, @zakt)"
                        cmd.Parameters.AddWithValue("@id", kopia.Id)
                        cmd.Parameters.AddWithValue("@kol", kopia.Kolejnosc)
                        cmd.Parameters.AddWithValue("@stan", CInt(kopia.Stan))
                        cmd.Parameters.AddWithValue("@kom", If(kopia.KomunikatStanu, ""))
                        cmd.Parameters.AddWithValue("@json", kopia.DoJson())
                        cmd.Parameters.AddWithValue("@utw", kopia.UtworzonoUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))
                        cmd.Parameters.AddWithValue("@zakt", teraz)
                        cmd.ExecuteNonQuery()
                    End Using

                    tr.Commit()
                End Using
            End Using
        End SyncLock
        zadanie.Kolejnosc = kopia.Kolejnosc
    End Sub

    ''' <summary>
    ''' Zapisuje zmienione parametry zadania. Stan i kolejność pozostają takie jak w bazie, bo od odczytu definicji zadanie
    ''' mogło zostać uruchomione lub ukończone. Zwraca False, gdy zadania nie wolno już zmieniać.
    ''' </summary>
    Public Function Zaktualizuj(zadanie As DefinicjaZadaniaKolejki) As Boolean
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim kopia = zadanie.Kopia()

        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim zapisane = OdczytajStanIJson(pol, tr, kopia.Id)
                    If Not zapisane.Istnieje OrElse Not RegulyStanuKolejki.CzyMoznaEdytowac(zapisane.Stan) Then Return False
                    Dim poprzednie = OdczytajDefinicje(zapisane.Json)
                    If poprzednie Is Nothing Then Return False
                    kopia.Stan = zapisane.Stan
                    kopia.KomunikatStanu = poprzednie.KomunikatStanu
                    kopia.Kolejnosc = poprzednie.Kolejnosc
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "UPDATE Zadania SET konfiguracja_json = @json, zaktualizowano_utc = @zakt WHERE id = @id"
                        cmd.Parameters.AddWithValue("@json", kopia.DoJson())
                        cmd.Parameters.AddWithValue("@zakt", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture))
                        cmd.Parameters.AddWithValue("@id", kopia.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
        Return True
    End Function

    Public Sub ZmienStan(idZadania As String, nowyStan As StanZadaniaKolejki, Optional komunikat As String = "")
        If String.IsNullOrWhiteSpace(idZadania) Then Throw New ArgumentException("Podaj identyfikator zadania.", NameOf(idZadania))
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim zapisane = OdczytajStanIJson(pol, tr, idZadania)
                    If Not zapisane.Istnieje Then Throw New KeyNotFoundException($"Nie znaleziono zadania kolejki: {idZadania}")
                    ZapiszStan(pol, tr, idZadania, zapisane.Json, nowyStan, komunikat)
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    ''' <summary>
    ''' Zmienia stan tylko wtedy, gdy bieżący stan w bazie spełnia warunek. Sprawdzenie i zapis są w jednej transakcji, więc
    ''' zmiana nie zastąpi stanu ustawionego w tym czasie przez wykonawcę lub drugą instancję programu.
    ''' </summary>
    Public Function SprobujZmienicStan(idZadania As String, warunek As Func(Of StanZadaniaKolejki, Boolean),
                                       nowyStan As StanZadaniaKolejki, Optional komunikat As String = "") As Boolean
        If warunek Is Nothing Then Throw New ArgumentNullException(NameOf(warunek))
        If String.IsNullOrWhiteSpace(idZadania) Then Return False
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim zapisane = OdczytajStanIJson(pol, tr, idZadania)
                    If Not zapisane.Istnieje OrElse Not warunek(zapisane.Stan) Then Return False
                    If OdczytajDefinicje(zapisane.Json) Is Nothing Then Return False
                    ZapiszStan(pol, tr, idZadania, zapisane.Json, nowyStan, komunikat)
                    tr.Commit()
                End Using
            End Using
        End SyncLock
        Return True
    End Function

    ''' <summary>Zamienia miejscami dwa zadania na liście. Zwraca False, gdy któregoś nie wolno już przesuwać.</summary>
    Public Function ZamienKolejnosc(idPierwszego As String, idDrugiego As String) As Boolean
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim lista As New List(Of (Id As String, Kolejnosc As Integer, Stan As StanZadaniaKolejki))
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "SELECT id, kolejnosc, stan FROM Zadania " & PorzadekListy
                        Using r = cmd.ExecuteReader()
                            While r.Read()
                                lista.Add((r.GetString(0), r.GetInt32(1), CType(r.GetInt32(2), StanZadaniaKolejki)))
                            End While
                        End Using
                    End Using

                    Dim a = lista.FindIndex(Function(p) String.Equals(p.Id, idPierwszego, StringComparison.Ordinal))
                    Dim b = lista.FindIndex(Function(p) String.Equals(p.Id, idDrugiego, StringComparison.Ordinal))
                    If a < 0 OrElse b < 0 OrElse a = b Then Return False
                    If Not RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(lista(a).Stan) OrElse
                       Not RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(lista(b).Stan) Then Return False
                    Dim tymczasowa = lista(a)
                    lista(a) = lista(b)
                    lista(b) = tymczasowa

                    ' Numery od nowa, bo powielone zadania mogły mieć ten sam numer i sama zamiana niczego by nie przesunęła.
                    For i = 0 To lista.Count - 1
                        If lista(i).Kolejnosc = i + 1 Then Continue For
                        Using upd = pol.CreateCommand()
                            upd.Transaction = tr
                            upd.CommandText = "UPDATE Zadania SET kolejnosc = @kol WHERE id = @id"
                            upd.Parameters.AddWithValue("@kol", i + 1)
                            upd.Parameters.AddWithValue("@id", lista(i).Id)
                            upd.ExecuteNonQuery()
                        End Using
                    Next
                    tr.Commit()
                End Using
            End Using
        End SyncLock
        Return True
    End Function

    ''' <summary>
    ''' Usuwa zadanie z listy (bez plików). Zwraca False, gdy zadania nie ma albo jest wykonywane. Zadania zależne od ukończonego
    ''' zadania stają się samodzielne - dawniej po usunięciu gotowego pobrania nie dało się uruchomić jego eksportów.
    ''' </summary>
    Public Function Usun(idZadania As String) As Boolean
        If String.IsNullOrWhiteSpace(idZadania) Then Return False
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim zapisane = OdczytajStanIJson(pol, tr, idZadania)
                    If Not zapisane.Istnieje OrElse RegulyStanuKolejki.CzyAktywne(zapisane.Stan) Then Return False
                    If zapisane.Stan = StanZadaniaKolejki.Gotowe OrElse zapisane.Stan = StanZadaniaKolejki.GotoweZOstrzezeniem Then
                        UsunZaleznoscOd(pol, tr, idZadania)
                    End If
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "DELETE FROM Proby WHERE id_zadania = @id; DELETE FROM Wyniki WHERE id_zadania = @id; DELETE FROM Zadania WHERE id = @id;"
                        cmd.Parameters.AddWithValue("@id", idZadania)
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
        Return True
    End Function

    Private Shared Sub UsunZaleznoscOd(pol As SQLiteConnection, tr As SQLiteTransaction, idRodzica As String)
        Dim zalezne As New List(Of (Id As String, Definicja As DefinicjaZadaniaKolejki))
        Using cmd = pol.CreateCommand()
            cmd.Transaction = tr
            cmd.CommandText = "SELECT id, konfiguracja_json FROM Zadania"
            Using r = cmd.ExecuteReader()
                While r.Read()
                    Dim def = OdczytajDefinicje(r.GetString(1))
                    If def IsNot Nothing AndAlso String.Equals(def.IdZadaniaNadrzednego, idRodzica, StringComparison.Ordinal) Then
                        zalezne.Add((r.GetString(0), def))
                    End If
                End While
            End Using
        End Using
        For Each z In zalezne
            z.Definicja.IdZadaniaNadrzednego = ""
            Using upd = pol.CreateCommand()
                upd.Transaction = tr
                upd.CommandText = "UPDATE Zadania SET konfiguracja_json = @j WHERE id = @id"
                upd.Parameters.AddWithValue("@j", z.Definicja.DoJson())
                upd.Parameters.AddWithValue("@id", z.Id)
                upd.ExecuteNonQuery()
            End Using
        Next
    End Sub

    Public Function Pobierz(idZadania As String) As DefinicjaZadaniaKolejki
        If String.IsNullOrWhiteSpace(idZadania) Then Return Nothing
        SyncLock _blokada
            Using pol = Polacz()
                Using cmd = pol.CreateCommand()
                    cmd.CommandText = "SELECT id, kolejnosc, stan, komunikat_stanu, konfiguracja_json FROM Zadania WHERE id = @id"
                    cmd.Parameters.AddWithValue("@id", idZadania)
                    Using r = cmd.ExecuteReader()
                        If Not r.Read() Then Return Nothing
                        Return OdczytajWiersz(r)
                    End Using
                End Using
            End Using
        End SyncLock
    End Function

    Public Function PobierzWszystkie() As List(Of DefinicjaZadaniaKolejki)
        Dim lista As New List(Of DefinicjaZadaniaKolejki)
        SyncLock _blokada
            Using pol = Polacz()
                Using cmd = pol.CreateCommand()
                    cmd.CommandText = "SELECT id, kolejnosc, stan, komunikat_stanu, konfiguracja_json FROM Zadania " & PorzadekListy
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            lista.Add(OdczytajWiersz(r))
                        End While
                    End Using
                End Using
            End Using
        End SyncLock
        Return lista
    End Function

    Public Sub ZapiszProbe(idZadania As String, rozpoczecieUtc As DateTime, zakonczenieUtc As DateTime,
                           stanKoncowy As StanZadaniaKolejki, Optional komunikat As String = "")
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "
INSERT INTO Proby (id_zadania, rozpoczecie_utc, zakonczenie_utc, stan_koncowy, komunikat)
VALUES (@id, @rozp, @zak, @stan, @kom)"
                        cmd.Parameters.AddWithValue("@id", idZadania)
                        cmd.Parameters.AddWithValue("@rozp", rozpoczecieUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))
                        cmd.Parameters.AddWithValue("@zak", zakonczenieUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture))
                        cmd.Parameters.AddWithValue("@stan", CInt(stanKoncowy))
                        cmd.Parameters.AddWithValue("@kom", If(komunikat, ""))
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    Public Function PobierzProby(idZadania As String) As List(Of RekordProbyKolejki)
        Dim lista As New List(Of RekordProbyKolejki)
        SyncLock _blokada
            Using pol = Polacz()
                Using cmd = pol.CreateCommand()
                    cmd.CommandText = "SELECT id, id_zadania, rozpoczecie_utc, zakonczenie_utc, stan_koncowy, komunikat FROM Proby WHERE id_zadania = @id ORDER BY id ASC"
                    cmd.Parameters.AddWithValue("@id", idZadania)
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            lista.Add(New RekordProbyKolejki With {
                                .Id = r.GetInt64(0),
                                .IdZadania = r.GetString(1),
                                .RozpoczecieUtc = DateTime.Parse(r.GetString(2), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                                .ZakonczenieUtc = DateTime.Parse(r.GetString(3), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                                .StanKoncowy = CType(r.GetInt32(4), StanZadaniaKolejki),
                                .Komunikat = r.GetString(5)
                            })
                        End While
                    End Using
                End Using
            End Using
        End SyncLock
        Return lista
    End Function

    Public Sub ZapiszWynik(idZadania As String, sciezkaPliku As String, rozmiarBajty As Long)
        Dim teraz = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "
INSERT INTO Wyniki (id_zadania, sciezka_pliku, rozmiar_bajty, utworzono_utc)
VALUES (@id, @plik, @rozm, @utw)"
                        cmd.Parameters.AddWithValue("@id", idZadania)
                        cmd.Parameters.AddWithValue("@plik", sciezkaPliku)
                        cmd.Parameters.AddWithValue("@rozm", rozmiarBajty)
                        cmd.Parameters.AddWithValue("@utw", teraz)
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    Public Function PobierzWyniki(idZadania As String) As List(Of RekordWynikuKolejki)
        Dim lista As New List(Of RekordWynikuKolejki)
        SyncLock _blokada
            Using pol = Polacz()
                Using cmd = pol.CreateCommand()
                    cmd.CommandText = "SELECT id, id_zadania, sciezka_pliku, rozmiar_bajty, utworzono_utc FROM Wyniki WHERE id_zadania = @id ORDER BY id ASC"
                    cmd.Parameters.AddWithValue("@id", idZadania)
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            lista.Add(New RekordWynikuKolejki With {
                                .Id = r.GetInt64(0),
                                .IdZadania = r.GetString(1),
                                .SciezkaPliku = r.GetString(2),
                                .RozmiarBajty = r.GetInt64(3),
                                .UtworzonoUtc = DateTime.Parse(r.GetString(4), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                            })
                        End While
                    End Using
                End Using
            End Using
        End SyncLock
        Return lista
    End Function

End Class
