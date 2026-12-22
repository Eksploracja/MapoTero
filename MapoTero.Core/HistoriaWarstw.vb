'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text.Json
Imports System.Text.Json.Serialization

Public NotInheritable Class WpisHistoriiWarstwy
    Public Property Odnosnik As New OdnosnikWarstwy()
    Public Property OstatnieUzycieUtc As DateTime
End Class

Public NotInheritable Class WynikOdczytuHistorii
    Public Property Historia As New HistoriaWarstw()
    Public Property Stan As StanOdczytuListyWarstw = StanOdczytuListyWarstw.Ok
    Public Property Blad As String = ""
End Class

Public NotInheritable Class WynikZapisuHistorii
    Public Property Historia As New HistoriaWarstw()
    Public Property Zapisano As Boolean
    Public Property Zmieniono As Boolean
    Public Property Blad As String = ""
End Class

''' <summary>
''' Historia ostatnio używanych warstw (plik <c>historia_warstw.json</c> w folderze danych programu).
''' Przechowuje do 30 unikalnych warstw w kolejności od najnowszego użycia oraz trwałe ustawienie włączenia rejestrowania.
''' </summary>
Public NotInheritable Class HistoriaWarstw

    Public Const NazwaPliku As String = "historia_warstw.json"
    Public Const AktualnaWersja As Integer = 1
    Public Const DomyslnyLimit As Integer = 30

    Private ReadOnly _wpisy As New List(Of WpisHistoriiWarstwy)()
    Private _zablokowanyZapis As Boolean

    Public Property Wlaczona As Boolean = True
    Public Property Limit As Integer = DomyslnyLimit

    Public ReadOnly Property Wpisy As IReadOnlyList(Of WpisHistoriiWarstwy)
        Get
            Return _wpisy
        End Get
    End Property

    Public ReadOnly Property Liczba As Integer
        Get
            Return _wpisy.Count
        End Get
    End Property

    Public ReadOnly Property CzyZablokowanyZapis As Boolean
        Get
            Return _zablokowanyZapis
        End Get
    End Property

    ''' <summary>Rejestruje pojedyncze użycie warstwy; zwraca True, jeśli lista lub czas się zmieniły.</summary>
    Public Function Zarejestruj(odn As OdnosnikWarstwy, Optional czasUtc As DateTime? = Nothing) As Boolean
        If Not Wlaczona OrElse odn Is Nothing OrElse Not odn.CzyPoprawny Then Return False
        Dim kiedy As DateTime = NormalizujUtc(czasUtc)
        UsunWewnetrznie(odn)
        _wpisy.Insert(0, New WpisHistoriiWarstwy With {
            .Odnosnik = odn.Klonuj(),
            .OstatnieUzycieUtc = kiedy
        })
        PrzytnijDoLimitu()
        Return True
    End Function

    ''' <summary>
    ''' Rejestruje równoczesne użycie grupy warstw (np. zestawu z galerii lub pobierania) w kolejności od góry,
    ''' z jednym wspólnym czasem użycia dla całej grupy.
    ''' </summary>
    Public Function ZarejestrujGrupe(odnosniki As IEnumerable(Of OdnosnikWarstwy), Optional czasUtc As DateTime? = Nothing) As Boolean
        If Not Wlaczona OrElse odnosniki Is Nothing Then Return False
        Dim unikalne As New List(Of OdnosnikWarstwy)()
        For Each odn In odnosniki
            If odn Is Nothing OrElse Not odn.CzyPoprawny Then Continue For
            If Not unikalne.Any(Function(x) x.TenSam(odn)) Then
                unikalne.Add(odn)
            End If
        Next
        If unikalne.Count = 0 Then Return False

        Dim kiedy As DateTime = NormalizujUtc(czasUtc)
        For Each odn In unikalne
            UsunWewnetrznie(odn)
        Next
        For i As Integer = unikalne.Count - 1 To 0 Step -1
            _wpisy.Insert(0, New WpisHistoriiWarstwy With {
                .Odnosnik = unikalne(i).Klonuj(),
                .OstatnieUzycieUtc = kiedy
            })
        Next
        PrzytnijDoLimitu()
        Return True
    End Function

    ''' <summary>
    ''' Rejestruje cały zestaw warstw. <see cref="ZestawWarstw"/> trzyma warstwy od spodu (indeks 0 to podkład),
    ''' a historia pokazuje grupę od góry, więc kolejność trzeba odwrócić.
    ''' </summary>
    Public Function ZarejestrujZestaw(warstwyOdSpodu As IEnumerable(Of WarstwaWybrana),
                                      utworzOdnosnik As Func(Of WarstwaWybrana, OdnosnikWarstwy),
                                      Optional czasUtc As DateTime? = Nothing) As Boolean
        If warstwyOdSpodu Is Nothing OrElse utworzOdnosnik Is Nothing Then Return False
        Return ZarejestrujGrupe(warstwyOdSpodu.Reverse().Select(utworzOdnosnik).ToList(), czasUtc)
    End Function

    Public Function Usun(odn As OdnosnikWarstwy) As Boolean
        Return UsunWewnetrznie(odn)
    End Function

    ''' <summary>Czyści wszystkie wpisy historii, pozostawiając ustawienie <see cref="Wlaczona"/> bez zmian.</summary>
    Public Function Wyczysc() As Boolean
        If _wpisy.Count = 0 Then Return False
        _wpisy.Clear()
        Return True
    End Function

    Public Shared Function Wczytaj(sciezka As String) As WynikOdczytuHistorii
        Dim wynik As New WynikOdczytuHistorii()
        If String.IsNullOrWhiteSpace(sciezka) OrElse Not File.Exists(sciezka) Then
            wynik.Stan = StanOdczytuListyWarstw.BrakPliku
            Return wynik
        End If

        Try
            Dim tresc As String = PlikListyWarstw.Czytaj(sciezka)
            If String.IsNullOrWhiteSpace(tresc) Then
                wynik.Stan = StanOdczytuListyWarstw.Uszkodzony
                wynik.Blad = "Plik historii warstw jest pusty."
                wynik.Historia._zablokowanyZapis = True
                Return wynik
            End If

            Dim dane = JsonSerializer.Deserialize(Of PlikHistoriiDto)(tresc, OpcjeJson)
            If dane Is Nothing OrElse dane.Wersja <= 0 Then
                wynik.Stan = StanOdczytuListyWarstw.Uszkodzony
                wynik.Blad = "Nieprawidłowy format pliku historii warstw."
                wynik.Historia._zablokowanyZapis = True
                Return wynik
            End If

            If dane.Wersja > AktualnaWersja Then
                wynik.Stan = StanOdczytuListyWarstw.NowszaWersja
                wynik.Blad = "Plik historii warstw pochodzi z nowszej wersji programu (wersja schematu " & dane.Wersja & ")."
                wynik.Historia._zablokowanyZapis = True
                Return wynik
            End If

            wynik.Historia.Wlaczona = dane.Wlaczona
            If dane.Wpisy IsNot Nothing Then
                For Each w In dane.Wpisy
                    If w Is Nothing Then Continue For
                    Dim odn As New OdnosnikWarstwy(w.Zbior, w.Warstwa, w.Typ, w.Etykieta)
                    If Not odn.CzyPoprawny Then Continue For
                    If wynik.Historia._wpisy.Any(Function(x) x.Odnosnik.TenSam(odn)) Then Continue For
                    wynik.Historia._wpisy.Add(New WpisHistoriiWarstwy With {
                        .Odnosnik = odn,
                        .OstatnieUzycieUtc = NormalizujUtc(w.OstatnieUzycieUtc)
                    })
                Next
            End If
            wynik.Historia.PrzytnijDoLimitu()
            wynik.Stan = StanOdczytuListyWarstw.Ok
            Return wynik
        Catch ex As Exception
            Dim brakDostepu = PlikListyWarstw.CzyBrakDostepu(ex)
            wynik.Stan = If(brakDostepu, StanOdczytuListyWarstw.Niedostepny, StanOdczytuListyWarstw.Uszkodzony)
            wynik.Blad = If(brakDostepu, "Nie można odczytać pliku historii warstw: " & OpisBledu.Z(ex) & ".",
                            "Plik historii warstw jest uszkodzony.")
            wynik.Historia._zablokowanyZapis = True
            Return wynik
        End Try
    End Function

    Public Sub Zapisz(sciezka As String)
        If _zablokowanyZapis Then
            Throw New InvalidOperationException("Zapis historii warstw jest zablokowany, aby nie nadpisać uszkodzonego pliku lub pliku z nowszej wersji.")
        End If
        If String.IsNullOrWhiteSpace(sciezka) Then Throw New ArgumentException("Brak ścieżki pliku.", NameOf(sciezka))

        Dim dto As New PlikHistoriiDto With {
            .Wersja = AktualnaWersja,
            .Wlaczona = Wlaczona,
            .Wpisy = _wpisy.Select(Function(w) New WpisHistoriiDto With {
                .Zbior = w.Odnosnik.Zbior,
                .Warstwa = w.Odnosnik.Warstwa,
                .Typ = w.Odnosnik.Typ,
                .Etykieta = w.Odnosnik.Etykieta,
                .OstatnieUzycieUtc = w.OstatnieUzycieUtc
            }).ToList()
        }

        PlikListyWarstw.Zapisz(sciezka, JsonSerializer.Serialize(dto, OpcjeJson))
    End Sub

    ''' <summary>
    ''' Wykonuje jedną zmianę na aktualnej treści pliku pod blokadą międzyprocesową. Dawniej każda kopia programu
    ''' zapisywała całą historię z własnej pamięci, więc kasowała wpisy i ustawienie zapisane przez drugą kopię.
    ''' </summary>
    Public Shared Function ZastosujZmianeNaPliku(sciezka As String, akcja As Func(Of HistoriaWarstw, Boolean)) As WynikZapisuHistorii
        Dim wynik As New WynikZapisuHistorii()
        If akcja Is Nothing OrElse String.IsNullOrWhiteSpace(sciezka) Then Return wynik
        wynik.Blad = PlikListyWarstw.PodBlokada(sciezka, "MapoTero_Historia_", "historii warstw",
            Function()
                Dim odczyt = Wczytaj(sciezka)
                wynik.Historia = odczyt.Historia
                If odczyt.Historia.CzyZablokowanyZapis Then Return odczyt.Blad
                wynik.Zmieniono = akcja(odczyt.Historia)
                If wynik.Zmieniono Then odczyt.Historia.Zapisz(sciezka)
                wynik.Zapisano = True
                Return ""
            End Function)
        Return wynik
    End Function

    Private Function UsunWewnetrznie(odn As OdnosnikWarstwy) As Boolean
        If odn Is Nothing Then Return False
        For i As Integer = _wpisy.Count - 1 To 0 Step -1
            If _wpisy(i).Odnosnik.TenSam(odn) Then
                _wpisy.RemoveAt(i)
                Return True
            End If
        Next
        Return False
    End Function

    Private Sub PrzytnijDoLimitu()
        Dim maks As Integer = Math.Max(1, Limit)
        While _wpisy.Count > maks
            _wpisy.RemoveAt(_wpisy.Count - 1)
        End While
    End Sub

    Private Shared Function NormalizujUtc(czas As DateTime?) As DateTime
        If Not czas.HasValue OrElse czas.Value = DateTime.MinValue Then Return DateTime.UtcNow
        Dim dt = czas.Value
        If dt.Kind = DateTimeKind.Unspecified Then Return DateTime.SpecifyKind(dt, DateTimeKind.Utc)
        Return dt.ToUniversalTime()
    End Function

    Private Shared ReadOnly OpcjeJson As JsonSerializerOptions = UtworzOpcje()

    Private Shared Function UtworzOpcje() As JsonSerializerOptions
        Dim o As New JsonSerializerOptions With {
            .WriteIndented = True,
            .Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}
        o.Converters.Add(New JsonStringEnumConverter())
        Return o
    End Function

    Private NotInheritable Class PlikHistoriiDto
        Public Property Wersja As Integer
        Public Property Wlaczona As Boolean = True
        Public Property Wpisy As List(Of WpisHistoriiDto)
    End Class

    Private NotInheritable Class WpisHistoriiDto
        Public Property Zbior As String = ""
        Public Property Warstwa As String = ""
        Public Property Typ As TypUslugiMapowej = TypUslugiMapowej.Nieznana
        Public Property Etykieta As String = ""
        Public Property OstatnieUzycieUtc As DateTime
    End Class
End Class
