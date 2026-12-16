'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Diagnostics
Imports System.Linq
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>
''' Wspólny punkt dostępu do magazynu i wykonawcy kolejki zadań w aplikacji okienkowej.
''' </summary>
Friend NotInheritable Class KolejkaSesjiService

    Private Shared ReadOnly _leniwca As New Lazy(Of KolejkaSesjiService)(Function() New KolejkaSesjiService())
    Private ReadOnly _magazyn As MagazynKolejki
    Private ReadOnly _wykonawca As WykonawcaKolejki
    Private _ostatniRaport As RaportZbiorczyKolejki

    Public Shared ReadOnly Property Instancja As KolejkaSesjiService
        Get
            Return _leniwca.Value
        End Get
    End Property

    Public Event KolejkaZmieniona As EventHandler
    Public Event PostepZmieniony As EventHandler(Of PostepKolejkiEventArgs)
    Public Event PrzebiegZakonczony As EventHandler(Of RaportZbiorczyKolejki)

    Private Sub New()
        If String.IsNullOrWhiteSpace(Program.FolderDanych) Then Program.UstalFolderyProgramu()
        Dim folderKolejki = Program.PodkatalogStanu("kolejka")
        Dim baza = System.IO.Path.Combine(folderKolejki, "kolejka.sqlite")
        _magazyn = New MagazynKolejki(baza)
        _wykonawca = New WykonawcaKolejki(_magazyn)
        AddHandler _wykonawca.PostepZmieniony, AddressOf NaPostepWykonawcy
    End Sub

    Public ReadOnly Property Magazyn As MagazynKolejki
        Get
            Return _magazyn
        End Get
    End Property

    Public ReadOnly Property Wykonawca As WykonawcaKolejki
        Get
            Return _wykonawca
        End Get
    End Property

    Public Shared ReadOnly Property CzyPracujeJesliUtworzona As Boolean
        Get
            Return _leniwca.IsValueCreated AndAlso _leniwca.Value.CzyPracuje
        End Get
    End Property

    Public ReadOnly Property CzyPracuje As Boolean
        Get
            Return _wykonawca.CzyPracuje
        End Get
    End Property

    Public ReadOnly Property OstatniRaport As RaportZbiorczyKolejki
        Get
            Return _ostatniRaport
        End Get
    End Property

    Private Sub NaPostepWykonawcy(sender As Object, e As PostepKolejkiEventArgs)
        RaiseEvent PostepZmieniony(Me, e)
    End Sub

    Public Function PobierzZadania() As List(Of DefinicjaZadaniaKolejki)
        Return _magazyn.PobierzWszystkie()
    End Function

    Public Function LiczbaDoWykonania() As Integer
        Return _magazyn.PobierzWszystkie().AsEnumerable().Count(Function(z) z.Stan = StanZadaniaKolejki.Oczekuje OrElse RegulyStanuKolejki.CzyAktywne(z.Stan))
    End Function

    Public Sub DodajZadanie(zadanie As DefinicjaZadaniaKolejki)
        _magazyn.Dodaj(zadanie)
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
    End Sub

    Public Sub ZaktualizujZadanie(zadanie As DefinicjaZadaniaKolejki)
        _magazyn.Zaktualizuj(zadanie)
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
    End Sub

    Public Sub UsunZadanie(idZadania As String)
        Dim aktualne = _magazyn.Pobierz(idZadania)
        If aktualne IsNot Nothing AndAlso RegulyStanuKolejki.CzyAktywne(aktualne.Stan) Then
            Throw New InvalidOperationException("Nie można usunąć zadania, które jest aktualnie wykonywane.")
        End If
        _magazyn.Usun(idZadania)
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
    End Sub

    Public Function WznowZadanie(idZadania As String) As Boolean
        Dim ok = _wykonawca.WznowZadanie(idZadania)
        If ok Then RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
        Return ok
    End Function

    Public Function PonowNieudane() As Integer
        Dim zadania = _magazyn.PobierzWszystkie()
        Dim licznik = 0
        For Each z In zadania
            If RegulyStanuKolejki.CzyMoznaPonowic(z.Stan) OrElse z.Stan = StanZadaniaKolejki.Wstrzymane Then
                _magazyn.ZmienStan(z.Id, StanZadaniaKolejki.Oczekuje, "Przygotowane do ponowienia.")
                licznik += 1
            End If
        Next
        If licznik > 0 Then RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
        Return licznik
    End Function

    Public Function AnulujZadanie(idZadania As String) As Boolean
        Dim ok = _wykonawca.AnulujZadanie(idZadania)
        If ok Then RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
        Return ok
    End Function

    Public Function PrzesunZadanie(idZadania As String, krok As Integer) As Boolean
        If krok = 0 Then Return False
        Dim lista = _magazyn.PobierzWszystkie()
        Dim indeks = lista.FindIndex(Function(z) String.Equals(z.Id, idZadania, StringComparison.Ordinal))
        If indeks < 0 Then Return False
        Dim cel = indeks + krok
        If cel < 0 OrElse cel >= lista.Count Then Return False

        If Not ZaleznosciZadan.CzyMoznaPrzesunac(lista, idZadania, cel) Then Return False
        Dim biezace = lista(indeks)
        Dim sasiad = lista(cel)
        If Not RegulyStanuKolejki.CzyMoznaZmienicKolejnosc(sasiad.Stan) Then
            Return False
        End If

        Dim tymczasowa = biezace.Kolejnosc
        biezace.Kolejnosc = sasiad.Kolejnosc
        sasiad.Kolejnosc = tymczasowa
        _magazyn.Zaktualizuj(biezace)
        _magazyn.Zaktualizuj(sasiad)
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
        Return True
    End Function

    Public Sub Wstrzymaj(tryb As TrybZatrzymaniaKolejki)
        _wykonawca.Wstrzymaj(tryb)
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
    End Sub

    Public Async Function UruchomKolejkeAsync() As Task(Of RaportZbiorczyKolejki)
        Dim stoper = Stopwatch.StartNew()
        Try
            Dim zadaniePrzebiegu = _wykonawca.UruchomAsync()
            RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
            Await zadaniePrzebiegu
        Finally
            stoper.Stop()
        End Try

        Dim zadania = _magazyn.PobierzWszystkie()
        Dim rozmiary As New Dictionary(Of String, Long)(StringComparer.Ordinal)
        For Each z In zadania
            Dim wyniki = _magazyn.PobierzWyniki(z.Id)
            rozmiary(z.Id) = wyniki.Sum(Function(w) w.RozmiarBajty)
        Next

        Dim raport = GeneratorRaportuKolejki.Zbuduj(zadania, rozmiary, stoper.Elapsed)
        _ostatniRaport = raport
        RaiseEvent KolejkaZmieniona(Me, EventArgs.Empty)
        RaiseEvent PrzebiegZakonczony(Me, raport)
        Return raport
    End Function

End Class
