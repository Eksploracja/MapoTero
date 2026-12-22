'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic

''' <summary>
''' Jednoznaczna identyfikacja warstwy w ulubionych i historii.
''' Klucz tworzą trzy pola: nazwa zbioru (bez rozróżniania wielkości liter), techniczna nazwa warstwy na serwerze
''' (z zachowaniem wielkości liter) oraz efektywny typ usługi. Adres URL, krycie, identyfikator i ścieżka grupy nie należą do klucza.
''' </summary>
Public NotInheritable Class OdnosnikWarstwy
    Implements IEquatable(Of OdnosnikWarstwy)

    Public Property Zbior As String = ""
    Public Property Warstwa As String = ""
    Public Property Typ As TypUslugiMapowej = TypUslugiMapowej.Nieznana
    Public Property Etykieta As String = ""

    Public Sub New()
    End Sub

    Public Sub New(zbior As String, warstwa As String, typ As TypUslugiMapowej, Optional etykieta As String = "")
        Me.Zbior = If(zbior, "").Trim()
        Me.Warstwa = If(warstwa, "").Trim()
        Me.Typ = typ
        Me.Etykieta = If(etykieta, "").Trim()
    End Sub

    Public ReadOnly Property CzyPoprawny As Boolean
        Get
            Return Not String.IsNullOrWhiteSpace(Zbior) AndAlso Not String.IsNullOrWhiteSpace(Warstwa)
        End Get
    End Property

    ''' <summary>Czy oba odnośniki wskazują tę samą warstwę (zbiór + nazwa techniczna + typ usługi).</summary>
    Public Function TenSam(inny As OdnosnikWarstwy) As Boolean
        If inny Is Nothing Then Return False
        Return String.Equals(Zbior, inny.Zbior, StringComparison.OrdinalIgnoreCase) AndAlso
               String.Equals(Warstwa, inny.Warstwa, StringComparison.Ordinal) AndAlso
               Typ = inny.Typ
    End Function

    Public Function Klonuj() As OdnosnikWarstwy
        Return New OdnosnikWarstwy(Zbior, Warstwa, Typ, Etykieta)
    End Function

    Public Overloads Function Equals(other As OdnosnikWarstwy) As Boolean Implements IEquatable(Of OdnosnikWarstwy).Equals
        Return TenSam(other)
    End Function

    Public Overrides Function Equals(obj As Object) As Boolean
        Return TenSam(TryCast(obj, OdnosnikWarstwy))
    End Function

    Public Overrides Function GetHashCode() As Integer
        Dim h1 = StringComparer.OrdinalIgnoreCase.GetHashCode(If(Zbior, ""))
        Dim h2 = StringComparer.Ordinal.GetHashCode(If(Warstwa, ""))
        Return HashCode.Combine(h1, h2, CInt(Typ))
    End Function

    Public Overrides Function ToString() As String
        Return If(Not String.IsNullOrWhiteSpace(Etykieta), Etykieta, Warstwa) & " (" & Zbior & ")"
    End Function
End Class

''' <summary>Wynik dopasowania odnośnika do aktualnie wczytanych zbiorów map.</summary>
Public NotInheritable Class DopasowanaWarstwa
    Public Property Odnosnik As OdnosnikWarstwy
    Public Property Dostepna As Boolean
    Public Property NazwaZbioru As String = ""
    Public Property Plik As PlikWarstw
    Public Property Warstwa As WarstwaMapy
    Public Property EtykietaWyswietlana As String = ""
End Class

''' <summary>
''' Indeks aktualnie wczytanych definicji zbiorów map (wbudowanych i własnych serwerów użytkownika).
''' Rozstrzyga, czy zapisany odnośnik nadal istnieje w bieżącej konfiguracji i zwraca jego aktualną definicję.
''' </summary>
Public NotInheritable Class IndeksWarstwZbiorow

    Private NotInheritable Class WpisZbioru
        Public Nazwa As String
        Public Plik As PlikWarstw
        Public Warstwy As Dictionary(Of String, WarstwaMapy)
    End Class

    Private ReadOnly _zbiory As New Dictionary(Of String, WpisZbioru)(StringComparer.OrdinalIgnoreCase)

    Public Sub DodajZbior(nazwaZbioru As String, plik As PlikWarstw)
        If String.IsNullOrWhiteSpace(nazwaZbioru) OrElse plik Is Nothing Then Exit Sub
        Dim mapa As New Dictionary(Of String, WarstwaMapy)(StringComparer.Ordinal)
        For Each w In plik.Warstwy
            If String.IsNullOrWhiteSpace(w?.Nazwa) Then Continue For
            ' OdnosnikWarstwy obcina spacje z nazwy, więc klucz indeksu też musi być bez nich
            mapa.TryAdd(w.Nazwa.Trim(), w)
        Next
        _zbiory(nazwaZbioru.Trim()) = New WpisZbioru With {
            .Nazwa = nazwaZbioru.Trim(),
            .Plik = plik,
            .Warstwy = mapa}
    End Sub

    Public Function Dopasuj(odn As OdnosnikWarstwy, Optional etykietaZKatalogu As String = "") As DopasowanaWarstwa
        If odn Is Nothing OrElse Not odn.CzyPoprawny Then
            Return New DopasowanaWarstwa With {.Odnosnik = odn, .Dostepna = False, .EtykietaWyswietlana = If(odn?.Etykieta, "")}
        End If

        Dim z As WpisZbioru = Nothing
        If Not _zbiory.TryGetValue(odn.Zbior, z) Then
            Return Niedostepna(odn)
        End If

        If z.Plik.EfektywnyTyp <> odn.Typ Then
            Return Niedostepna(odn)
        End If

        Dim wm As WarstwaMapy = Nothing
        If Not z.Warstwy.TryGetValue(odn.Warstwa, wm) Then
            Return Niedostepna(odn)
        End If

        Dim etykieta As String = If(Not String.IsNullOrWhiteSpace(etykietaZKatalogu), etykietaZKatalogu,
                                    If(Not String.IsNullOrWhiteSpace(wm.Tytul), wm.Tytul,
                                       If(Not String.IsNullOrWhiteSpace(odn.Etykieta), odn.Etykieta, wm.Nazwa)))

        Return New DopasowanaWarstwa With {
            .Odnosnik = odn,
            .Dostepna = True,
            .NazwaZbioru = z.Nazwa,
            .Plik = z.Plik,
            .Warstwa = wm,
            .EtykietaWyswietlana = etykieta}
    End Function

    Private Shared Function Niedostepna(odn As OdnosnikWarstwy) As DopasowanaWarstwa
        Dim nazwa As String = If(Not String.IsNullOrWhiteSpace(odn.Etykieta), odn.Etykieta, odn.Warstwa)
        Return New DopasowanaWarstwa With {
            .Odnosnik = odn,
            .Dostepna = False,
            .NazwaZbioru = odn.Zbior,
            .EtykietaWyswietlana = nazwa}
    End Function
End Class
