'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports System.Text.Json.Serialization
Imports System.Threading

Public Enum StanOdczytuListyWarstw
    Ok = 0
    BrakPliku = 1
    Uszkodzony = 2
    NowszaWersja = 3
End Enum

Public NotInheritable Class WynikOdczytuUlubionych
    Public Property Lista As New UlubioneWarstwy()
    Public Property Stan As StanOdczytuListyWarstw = StanOdczytuListyWarstw.Ok
    Public Property Blad As String = ""
End Class

Public NotInheritable Class WynikZapisuUlubionych
    Public Property Lista As New UlubioneWarstwy()
    Public Property Zapisano As Boolean
    Public Property Zmieniono As Boolean
    Public Property Blad As String = ""
End Class

''' <summary>
''' Lista ulubionych warstw użytkownika (plik <c>ulubione_warstwy.json</c> w folderze danych programu).
''' Zapamiętuje unikalne odnośniki w kolejności ustalonej przez użytkownika i chroni uszkodzony/nowszy plik przed nadpisaniem.
''' </summary>
Public NotInheritable Class UlubioneWarstwy

    Public Const NazwaPliku As String = "ulubione_warstwy.json"
    Public Const AktualnaWersja As Integer = 1

    Private ReadOnly _pozycje As New List(Of OdnosnikWarstwy)()
    Private _zablokowanyZapis As Boolean

    Public ReadOnly Property Pozycje As IReadOnlyList(Of OdnosnikWarstwy)
        Get
            Return _pozycje
        End Get
    End Property

    Public ReadOnly Property Liczba As Integer
        Get
            Return _pozycje.Count
        End Get
    End Property

    Public ReadOnly Property CzyZablokowanyZapis As Boolean
        Get
            Return _zablokowanyZapis
        End Get
    End Property

    Public Function Zawiera(odn As OdnosnikWarstwy) As Boolean
        Return Indeks(odn) >= 0
    End Function

    Public Function Indeks(odn As OdnosnikWarstwy) As Integer
        If odn Is Nothing Then Return -1
        For i As Integer = 0 To _pozycje.Count - 1
            If _pozycje(i).TenSam(odn) Then Return i
        Next
        Return -1
    End Function

    Public Function Dodaj(odn As OdnosnikWarstwy) As Boolean
        If odn Is Nothing OrElse Not odn.CzyPoprawny Then Return False
        Dim ix As Integer = Indeks(odn)
        If ix >= 0 Then
            If Not String.IsNullOrWhiteSpace(odn.Etykieta) Then _pozycje(ix).Etykieta = odn.Etykieta
            Return False
        End If
        _pozycje.Add(odn.Klonuj())
        Return True
    End Function

    Public Function Usun(odn As OdnosnikWarstwy) As Boolean
        Dim ix As Integer = Indeks(odn)
        If ix < 0 Then Return False
        _pozycje.RemoveAt(ix)
        Return True
    End Function

    ''' <summary>Przesuwa warstwę o jedno miejsce: kierunek -1 (wyżej na liście) lub +1 (niżej na liście).</summary>
    Public Function Przesun(odn As OdnosnikWarstwy, kierunek As Integer) As Boolean
        If kierunek = 0 Then Return False
        Dim ix As Integer = Indeks(odn)
        If ix < 0 Then Return False
        Dim nowyIx As Integer = ix + Math.Sign(kierunek)
        If nowyIx < 0 OrElse nowyIx >= _pozycje.Count Then Return False
        Dim element = _pozycje(ix)
        _pozycje.RemoveAt(ix)
        _pozycje.Insert(nowyIx, element)
        Return True
    End Function

    Public Shared Function Wczytaj(sciezka As String) As WynikOdczytuUlubionych
        Dim wynik As New WynikOdczytuUlubionych()
        If String.IsNullOrWhiteSpace(sciezka) OrElse Not File.Exists(sciezka) Then
            wynik.Stan = StanOdczytuListyWarstw.BrakPliku
            Return wynik
        End If

        Try
            Dim tresc As String = File.ReadAllText(sciezka, Encoding.UTF8)
            If String.IsNullOrWhiteSpace(tresc) Then
                wynik.Stan = StanOdczytuListyWarstw.Uszkodzony
                wynik.Blad = "Plik ulubionych warstw jest pusty."
                wynik.Lista._zablokowanyZapis = True
                Return wynik
            End If

            Dim dane = JsonSerializer.Deserialize(Of PlikUlubionychDto)(tresc, OpcjeJson)
            If dane Is Nothing OrElse dane.Wersja <= 0 Then
                wynik.Stan = StanOdczytuListyWarstw.Uszkodzony
                wynik.Blad = "Nieprawidłowy format pliku ulubionych warstw."
                wynik.Lista._zablokowanyZapis = True
                Return wynik
            End If

            If dane.Wersja > AktualnaWersja Then
                wynik.Stan = StanOdczytuListyWarstw.NowszaWersja
                wynik.Blad = "Plik ulubionych warstw pochodzi z nowszej wersji programu (wersja schematu " & dane.Wersja & ")."
                wynik.Lista._zablokowanyZapis = True
                Return wynik
            End If

            If dane.Pozycje IsNot Nothing Then
                For Each p In dane.Pozycje
                    If p Is Nothing Then Continue For
                    Dim odn As New OdnosnikWarstwy(p.Zbior, p.Warstwa, p.Typ, p.Etykieta)
                    wynik.Lista.Dodaj(odn)
                Next
            End If
            wynik.Stan = StanOdczytuListyWarstw.Ok
            Return wynik
        Catch ex As Exception
            wynik.Stan = StanOdczytuListyWarstw.Uszkodzony
            wynik.Blad = OpisBledu.Z(ex)
            wynik.Lista._zablokowanyZapis = True
            Return wynik
        End Try
    End Function

    Public Sub Zapisz(sciezka As String)
        If _zablokowanyZapis Then
            Throw New InvalidOperationException("Zapis ulubionych warstw jest zablokowany, aby nie nadpisać uszkodzonego pliku lub pliku z nowszej wersji.")
        End If
        If String.IsNullOrWhiteSpace(sciezka) Then Throw New ArgumentException("Brak ścieżki pliku.", NameOf(sciezka))

        Dim folder = Path.GetDirectoryName(Path.GetFullPath(sciezka))
        If Not String.IsNullOrEmpty(folder) Then Directory.CreateDirectory(folder)

        Dim dto As New PlikUlubionychDto With {
            .Wersja = AktualnaWersja,
            .Pozycje = _pozycje.Select(Function(p) New PozycjaDto With {
                .Zbior = p.Zbior,
                .Warstwa = p.Warstwa,
                .Typ = p.Typ,
                .Etykieta = p.Etykieta
            }).ToList()
        }

        Dim tmp = sciezka & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            File.WriteAllText(tmp, JsonSerializer.Serialize(dto, OpcjeJson), New UTF8Encoding(False))
            File.Move(tmp, sciezka, overwrite:=True)
        Finally
            If File.Exists(tmp) Then
                Try
                    File.Delete(tmp)
                Catch
                End Try
            End If
        End Try
    End Sub

    ''' <summary>
    ''' Wykonuje pojedynczą operację na pliku pod krótką blokadą międzyprocesową:
    ''' odczytuje aktualny stan pliku, stosuje zmianę i zapisuje atomowo, dzięki czemu druga instancja programu nie nadpisze cudzych zmian.
    ''' </summary>
    Public Shared Function ZastosujZmianeNaPliku(sciezka As String, akcja As Func(Of UlubioneWarstwy, Boolean)) As WynikZapisuUlubionych
        Dim wynik As New WynikZapisuUlubionych()
        If akcja Is Nothing OrElse String.IsNullOrWhiteSpace(sciezka) Then Return wynik

        Dim nazwaMuteksu As String
        Try
            nazwaMuteksu = NazwaMuteksuDlaSciezki(sciezka)
        Catch ex As Exception
            wynik.Blad = OpisBledu.Z(ex)
            Return wynik
        End Try
        Try
            Using mtx As New Mutex(False, nazwaMuteksu)
                Dim przejeto As Boolean = False
                Try
                    Try
                        przejeto = mtx.WaitOne(TimeSpan.FromSeconds(2))
                    Catch ex As AbandonedMutexException
                        przejeto = True
                    End Try
                    If Not przejeto Then
                        wynik.Blad = "Plik ulubionych jest chwilowo zajęty przez inną instancję programu."
                        Return wynik
                    End If

                    Dim odczyt = Wczytaj(sciezka)
                    wynik.Lista = odczyt.Lista
                    If odczyt.Stan = StanOdczytuListyWarstw.Uszkodzony OrElse odczyt.Stan = StanOdczytuListyWarstw.NowszaWersja Then
                        wynik.Blad = odczyt.Blad
                        Return wynik
                    End If

                    Dim zmieniono As Boolean = akcja(odczyt.Lista)
                    wynik.Zmieniono = zmieniono
                    If zmieniono Then
                        odczyt.Lista.Zapisz(sciezka)
                    End If
                    wynik.Zapisano = True
                    Return wynik
                Catch ex As Exception
                    wynik.Blad = OpisBledu.Z(ex)
                    Return wynik
                Finally
                    If przejeto Then
                        Try
                            mtx.ReleaseMutex()
                        Catch
                        End Try
                    End If
                End Try
            End Using
        Catch ex As Exception
            wynik.Blad = OpisBledu.Z(ex)
            Return wynik
        End Try
    End Function

    Private Shared Function NazwaMuteksuDlaSciezki(sciezka As String) As String
        Dim pelna = Path.GetFullPath(sciezka).ToLowerInvariant()
        Using sha = SHA256.Create()
            Dim skrot = Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(pelna))).Substring(0, 16)
            Return "MapoTero_Ulubione_" & skrot
        End Using
    End Function

    Private Shared ReadOnly OpcjeJson As JsonSerializerOptions = UtworzOpcje()

    Private Shared Function UtworzOpcje() As JsonSerializerOptions
        Dim o As New JsonSerializerOptions With {
            .WriteIndented = True,
            .DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
            .Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}
        o.Converters.Add(New JsonStringEnumConverter())
        Return o
    End Function

    Private NotInheritable Class PlikUlubionychDto
        Public Property Wersja As Integer
        Public Property Pozycje As List(Of PozycjaDto)
    End Class

    Private NotInheritable Class PozycjaDto
        Public Property Zbior As String = ""
        Public Property Warstwa As String = ""
        Public Property Typ As TypUslugiMapowej = TypUslugiMapowej.Nieznana
        Public Property Etykieta As String = ""
    End Class
End Class
