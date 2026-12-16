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
        InicjalizujINaprawPoRestarcie()
    End Sub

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

    Private Sub InicjalizujINaprawPoRestarcie()
        SyncLock _blokada
            If File.Exists(_sciezkaBazy) AndAlso New FileInfo(_sciezkaBazy).Length > 0 Then
                Using polCheck = Polacz()
                    Using cmdCheck = polCheck.CreateCommand()
                        cmdCheck.CommandText = "PRAGMA quick_check;"
                        Dim wynik = Convert.ToString(cmdCheck.ExecuteScalar())
                        If Not String.Equals(wynik, "ok", StringComparison.OrdinalIgnoreCase) Then
                            Throw New InvalidDataException("Baza kolejki zadań (kolejka.sqlite) jest uszkodzona i nie zostanie nadpisana.")
                        End If
                        cmdCheck.CommandText = "PRAGMA user_version;"
                        Dim wersja = Convert.ToInt32(cmdCheck.ExecuteScalar())
                        If wersja > AktualnaWersjaSchematu Then
                            Throw New InvalidDataException($"Baza kolejki zadań pochodzi z nowszej wersji programu (schemat {wersja}).")
                        End If
                    End Using
                End Using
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

                    Dim doNaprawy As New List(Of (Id As String, Stan As StanZadaniaKolejki, Json As String))
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "SELECT id, stan, konfiguracja_json FROM Zadania"
                        Using r = cmd.ExecuteReader()
                            While r.Read()
                                Dim stan = CType(r.GetInt32(1), StanZadaniaKolejki)
                                If RegulyStanuKolejki.CzyAktywne(stan) Then
                                    doNaprawy.Add((r.GetString(0), stan, r.GetString(2)))
                                End If
                            End While
                        End Using
                    End Using

                    Dim teraz = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
                    For Each pozycja In doNaprawy
                        Dim nowyStan = RegulyStanuKolejki.StanPoRestarcie(pozycja.Stan)
                        Dim komunikat = If(pozycja.Stan = StanZadaniaKolejki.Zatwierdzanie,
                            "Przerwane podczas zatwierdzania wyniku – przed ponownym uruchomieniem sprawdź plik docelowy.",
                            "Przerwane podczas poprzedniej pracy programu – gotowe do wznowienia.")
                        Dim def = DefinicjaZadaniaKolejki.ZJson(pozycja.Json)
                        def.Stan = nowyStan
                        def.KomunikatStanu = komunikat

                        Using upd = pol.CreateCommand()
                            upd.Transaction = tr
                            upd.CommandText = "UPDATE Zadania SET stan = @s, komunikat_stanu = @k, konfiguracja_json = @j, zaktualizowano_utc = @u WHERE id = @id"
                            upd.Parameters.AddWithValue("@s", CInt(nowyStan))
                            upd.Parameters.AddWithValue("@k", komunikat)
                            upd.Parameters.AddWithValue("@j", def.DoJson())
                            upd.Parameters.AddWithValue("@u", teraz)
                            upd.Parameters.AddWithValue("@id", pozycja.Id)
                            upd.ExecuteNonQuery()
                        End Using
                    Next

                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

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

    Public Sub Zaktualizuj(zadanie As DefinicjaZadaniaKolejki)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim kopia = zadanie.Kopia()
        Dim teraz = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)

        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Using cmd = pol.CreateCommand()
                        cmd.Transaction = tr
                        cmd.CommandText = "
UPDATE Zadania
SET kolejnosc = @kol, stan = @stan, komunikat_stanu = @kom, konfiguracja_json = @json, zaktualizowano_utc = @zakt
WHERE id = @id"
                        cmd.Parameters.AddWithValue("@kol", kopia.Kolejnosc)
                        cmd.Parameters.AddWithValue("@stan", CInt(kopia.Stan))
                        cmd.Parameters.AddWithValue("@kom", If(kopia.KomunikatStanu, ""))
                        cmd.Parameters.AddWithValue("@json", kopia.DoJson())
                        cmd.Parameters.AddWithValue("@zakt", teraz)
                        cmd.Parameters.AddWithValue("@id", kopia.Id)
                        cmd.ExecuteNonQuery()
                    End Using
                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    Public Sub ZmienStan(idZadania As String, nowyStan As StanZadaniaKolejki, Optional komunikat As String = "")
        If String.IsNullOrWhiteSpace(idZadania) Then Throw New ArgumentException("Podaj identyfikator zadania.", NameOf(idZadania))
        Dim teraz = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)

        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
                    Dim json As String = Nothing
                    Using sel = pol.CreateCommand()
                        sel.Transaction = tr
                        sel.CommandText = "SELECT konfiguracja_json FROM Zadania WHERE id = @id"
                        sel.Parameters.AddWithValue("@id", idZadania)
                        Dim wynik = sel.ExecuteScalar()
                        If wynik IsNot Nothing AndAlso wynik IsNot DBNull.Value Then
                            json = Convert.ToString(wynik, CultureInfo.InvariantCulture)
                        End If
                    End Using

                    If json Is Nothing Then
                        Throw New KeyNotFoundException($"Nie znaleziono zadania kolejki: {idZadania}")
                    End If

                    Dim def = DefinicjaZadaniaKolejki.ZJson(json)
                    def.Stan = nowyStan
                    def.KomunikatStanu = If(komunikat, "")

                    Using upd = pol.CreateCommand()
                        upd.Transaction = tr
                        upd.CommandText = "UPDATE Zadania SET stan = @s, komunikat_stanu = @k, konfiguracja_json = @j, zaktualizowano_utc = @u WHERE id = @id"
                        upd.Parameters.AddWithValue("@s", CInt(nowyStan))
                        upd.Parameters.AddWithValue("@k", def.KomunikatStanu)
                        upd.Parameters.AddWithValue("@j", def.DoJson())
                        upd.Parameters.AddWithValue("@u", teraz)
                        upd.Parameters.AddWithValue("@id", idZadania)
                        upd.ExecuteNonQuery()
                    End Using

                    tr.Commit()
                End Using
            End Using
        End SyncLock
    End Sub

    Public Sub Usun(idZadania As String)
        If String.IsNullOrWhiteSpace(idZadania) Then Return
        SyncLock _blokada
            Using pol = Polacz()
                Using tr = pol.BeginTransaction()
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
    End Sub

    Public Function Pobierz(idZadania As String) As DefinicjaZadaniaKolejki
        If String.IsNullOrWhiteSpace(idZadania) Then Return Nothing
        SyncLock _blokada
            Using pol = Polacz()
                Using cmd = pol.CreateCommand()
                    cmd.CommandText = "SELECT kolejnosc, stan, komunikat_stanu, konfiguracja_json FROM Zadania WHERE id = @id"
                    cmd.Parameters.AddWithValue("@id", idZadania)
                    Using r = cmd.ExecuteReader()
                        If Not r.Read() Then Return Nothing
                        Dim def = DefinicjaZadaniaKolejki.ZJson(r.GetString(3))
                        def.Kolejnosc = r.GetInt32(0)
                        def.Stan = CType(r.GetInt32(1), StanZadaniaKolejki)
                        def.KomunikatStanu = r.GetString(2)
                        Return def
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
                    cmd.CommandText = "SELECT kolejnosc, stan, komunikat_stanu, konfiguracja_json FROM Zadania ORDER BY kolejnosc ASC, utworzono_utc ASC"
                    Using r = cmd.ExecuteReader()
                        While r.Read()
                            Dim def = DefinicjaZadaniaKolejki.ZJson(r.GetString(3))
                            def.Kolejnosc = r.GetInt32(0)
                            def.Stan = CType(r.GetInt32(1), StanZadaniaKolejki)
                            def.KomunikatStanu = r.GetString(2)
                            lista.Add(def)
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
