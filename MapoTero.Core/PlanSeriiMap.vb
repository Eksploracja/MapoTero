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

''' <summary>Nazwany obszar wejściowy wykorzystywany przy tworzeniu serii map.</summary>
Public NotInheritable Class PozycjaObszaruSerii
    Public Property Nazwa As String = ""
    Public Property Obszar As New ParametryObszaruKolejki()

    Public Function Kopia() As PozycjaObszaruSerii
        Return New PozycjaObszaruSerii With {
            .Nazwa = Nazwa,
            .Obszar = If(Obszar IsNot Nothing, Obszar.Kopia(), New ParametryObszaruKolejki())
        }
    End Function
End Class

''' <summary>Nazwany styl/wariant mapy wykorzystywany przy tworzeniu serii map.</summary>
Public NotInheritable Class PozycjaStyluSerii
    Public Property Nazwa As String = ""
    Public Property SkalaOpis As String = ""
    Public Property PikselMetry As Double?
    Public Property Warstwy As New List(Of WarstwaZadaniaKolejki)
    Public Property Pobieranie As New ParametryPobieraniaKolejki()
    Public Property Eksport As New ParametryEksportuKolejki()

    Public Function Kopia() As PozycjaStyluSerii
        Dim k As New PozycjaStyluSerii With {
            .Nazwa = Nazwa,
            .SkalaOpis = SkalaOpis,
            .PikselMetry = PikselMetry,
            .Pobieranie = If(Pobieranie IsNot Nothing, Pobieranie.Kopia(), New ParametryPobieraniaKolejki()),
            .Eksport = If(Eksport IsNot Nothing, Eksport.Kopia(), New ParametryEksportuKolejki())
        }
        If Warstwy IsNot Nothing Then
            For Each w In Warstwy
                If w IsNot Nothing Then k.Warstwy.Add(w.Kopia())
            Next
        End If
        Return k
    End Function
End Class

''' <summary>
''' Tworzy niezależne listy zadań kolejki dla serii opracowań (4D.1–4D.3):
''' jeden obszar w wielu stylach, jeden styl dla wielu obszarów oraz jedno pobranie i wiele formatów.
''' </summary>
Public NotInheritable Class PlanSeriiMap

    ''' <summary>
    ''' Parametry zapisanego obszaru ze skalą i numeracją bieżącego zadania. Zapisany obszar jest prostokątem, więc obrys bieżącej
    ''' mapy (wielobok, koło, trasa) nie przechodzi na niego - inaczej odrzuciłby segmenty leżące w innym miejscu.
    ''' </summary>
    Public Shared Function ObszarZapisany(biezacy As ParametryObszaruKolejki, zapisany As ZapisanyObszar) As ParametryObszaruKolejki
        If biezacy Is Nothing Then Throw New ArgumentNullException(NameOf(biezacy))
        If zapisany Is Nothing Then Throw New ArgumentNullException(NameOf(zapisany))
        Dim par = biezacy.Kopia()
        If zapisany.Epsg > 0 Then par.KodEpsg = zapisany.Epsg
        par.XDol = zapisany.Zasieg.XDol
        par.XGora = zapisany.Zasieg.XGora
        par.YLewy = zapisany.Zasieg.YLewy
        par.YPrawy = zapisany.Zasieg.YPrawy
        par.GeometriaObszaru = ""
        par.IdentyfikatorPlanu = ""
        Return par
    End Function

    ''' <summary>
    ''' Warstwy gotowego stylu z adresami i parametrami usług ze zbiorów map. Nothing, gdy dla którejś warstwy brakuje zbioru
    ''' i adresu - takiego stylu nie da się pobrać.
    ''' </summary>
    Public Shared Function WarstwySzablonu(szablon As SzablonMapy, zrodlo As Func(Of String, PlikWarstw)) As List(Of WarstwaZadaniaKolejki)
        If szablon Is Nothing Then Throw New ArgumentNullException(NameOf(szablon))
        Dim wynik As New List(Of WarstwaZadaniaKolejki)
        For Each ws In szablon.Warstwy
            Dim plik = zrodlo?.Invoke(ws.Zbior)
            Dim w = WarstwaZadaniaKolejki.ZeZrodla(ws.Zbior, ws.Warstwa, If(plik Is Nothing, ws.Adres, ""), ws.Krycie, ws.TrybMieszania, plik)
            If plik Is Nothing Then w.TypUslugi = ws.TypZrodla
            If String.IsNullOrWhiteSpace(w.Adres) Then Return Nothing
            wynik.Add(w)
        Next
        Return wynik
    End Function

    Private Sub New()
    End Sub

    ''' <summary>4D.1: Jeden obszar w wielu wariantach/stylach map (każdy styl dostaje osobną sesję i własną kopię obszaru).</summary>
    Public Shared Function BudujWieleStylowDlaObszaru(obszar As PozycjaObszaruSerii,
                                                     style As IEnumerable(Of PozycjaStyluSerii),
                                                     folderSesjiBazowy As String,
                                                     folderWyniku As String,
                                                     Optional zastepujIstniejace As Boolean = False) As List(Of DefinicjaZadaniaKolejki)
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        If style Is Nothing Then Throw New ArgumentNullException(NameOf(style))

        Dim lista As New List(Of DefinicjaZadaniaKolejki)
        Dim zajeteSciezki As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim zajeteSesje As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For Each styl In style
            If styl Is Nothing Then Continue For
            Dim zad = UtworzZadanieDlaPary(obszar, styl, folderSesjiBazowy, folderWyniku, zajeteSesje, zajeteSciezki, zastepujIstniejace)
            lista.Add(zad)
        Next
        Return lista
    End Function

    ''' <summary>4D.2: Jeden styl dla wielu zapisanych obszarów (każdy obszar dostaje własną kopię stylu i geometrii).</summary>
    Public Shared Function BudujJedenStylDlaWieluObszarow(styl As PozycjaStyluSerii,
                                                          obszary As IEnumerable(Of PozycjaObszaruSerii),
                                                          folderSesjiBazowy As String,
                                                          folderWyniku As String) As List(Of DefinicjaZadaniaKolejki)
        If styl Is Nothing Then Throw New ArgumentNullException(NameOf(styl))
        If obszary Is Nothing Then Throw New ArgumentNullException(NameOf(obszary))

        Dim lista As New List(Of DefinicjaZadaniaKolejki)
        Dim zajeteSciezki As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim zajeteSesje As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)

        For Each obszar In obszary
            If obszar Is Nothing Then Continue For
            Dim zad = UtworzZadanieDlaPary(obszar, styl, folderSesjiBazowy, folderWyniku, zajeteSesje, zajeteSciezki)
            lista.Add(zad)
        Next
        Return lista
    End Function

    ''' <summary>
    ''' 4D.3: Jedno pobranie segmentów oraz N niezależnych eksportów zależnych wyłącznie od zadania pobierania.
    ''' </summary>
    Public Shared Function BudujJednoPobranieWieleFormatow(obszar As PozycjaObszaruSerii,
                                                           styl As PozycjaStyluSerii,
                                                           formaty As IEnumerable(Of ParametryEksportuKolejki),
                                                           folderSesji As String,
                                                           folderWyniku As String,
                                                           Optional zastepujIstniejace As Boolean = False) As List(Of DefinicjaZadaniaKolejki)
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        If styl Is Nothing Then Throw New ArgumentNullException(NameOf(styl))
        If formaty Is Nothing Then Throw New ArgumentNullException(NameOf(formaty))

        Dim listaFormatow = formaty.Where(Function(f) f IsNot Nothing).ToList()
        If listaFormatow.Count = 0 Then Return New List(Of DefinicjaZadaniaKolejki)()

        Dim kopiaObszaru = obszar.Obszar.Kopia()
        If styl.PikselMetry.HasValue AndAlso styl.PikselMetry.Value > 0 Then
            kopiaObszaru.PikselMetry = styl.PikselMetry.Value
        End If

        Dim pobieranie As New DefinicjaZadaniaKolejki With {
            .Nazwa = $"{obszar.Nazwa} – {styl.Nazwa} (Pobieranie)",
            .RodzajOperacji = RodzajOperacjiKolejki.PobierzSegmenty,
            .FolderSesji = Path.GetFullPath(folderSesji),
            .Obszar = kopiaObszaru,
            .Pobieranie = styl.Pobieranie.Kopia()
        }
        For Each w In styl.Warstwy
            If w IsNot Nothing Then pobieranie.Warstwy.Add(w.Kopia())
        Next

        Dim wynik As New List(Of DefinicjaZadaniaKolejki) From {pobieranie}
        Dim zajeteSciezki As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim bazaNazwy = NazwyWynikowSerii.ProponujNazweWyniku(obszar.Nazwa, styl.Nazwa, styl.SkalaOpis)

        For Each fmt In listaFormatow
            Dim eksportOpcje = fmt.Kopia()
            eksportOpcje.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
            Dim roz = NazwyWynikowSerii.RozszerzenieDlaFormatu(eksportOpcje.Rodzaj)
            If String.IsNullOrWhiteSpace(eksportOpcje.PlikDocelowy) Then
                eksportOpcje.PlikDocelowy = NazwyWynikowSerii.UnikalnaSciezka(folderWyniku, bazaNazwy, roz, zajeteSciezki, zastepujIstniejace)
            Else
                zajeteSciezki.Add(Path.GetFullPath(eksportOpcje.PlikDocelowy))
            End If
            If String.IsNullOrWhiteSpace(eksportOpcje.NazwaMapy) Then
                eksportOpcje.NazwaMapy = $"{obszar.Nazwa} – {styl.Nazwa}"
            End If

            Dim zadEksport As New DefinicjaZadaniaKolejki With {
                .Nazwa = $"{obszar.Nazwa} – {styl.Nazwa} ({eksportOpcje.Rodzaj})",
                .RodzajOperacji = RodzajOperacjiKolejki.EksportujSesje,
                .FolderSesji = Path.GetFullPath(folderSesji),
                .IdZadaniaNadrzednego = pobieranie.Id,
                .Obszar = kopiaObszaru.Kopia(),
                .Pobieranie = styl.Pobieranie.Kopia(),
                .Eksport = eksportOpcje
            }
            For Each w In styl.Warstwy
                If w IsNot Nothing Then zadEksport.Warstwy.Add(w.Kopia())
            Next
            wynik.Add(zadEksport)
        Next

        Return wynik
    End Function

    Private Shared Function UtworzZadanieDlaPary(obszar As PozycjaObszaruSerii,
                                                 styl As PozycjaStyluSerii,
                                                 folderSesjiBazowy As String,
                                                 folderWyniku As String,
                                                 zajeteSesje As ISet(Of String),
                                                 zajeteSciezki As ISet(Of String),
                                                 Optional zastepujIstniejace As Boolean = False) As DefinicjaZadaniaKolejki
        Dim kopiaObszaru = obszar.Obszar.Kopia()
        If styl.PikselMetry.HasValue AndAlso styl.PikselMetry.Value > 0 Then
            kopiaObszaru.PikselMetry = styl.PikselMetry.Value
        End If

        Dim bazaNazwy = NazwyWynikowSerii.ProponujNazweWyniku(obszar.Nazwa, styl.Nazwa, styl.SkalaOpis)
        Dim folderSesji = NazwyWynikowSerii.UnikalnaSciezka(folderSesjiBazowy, bazaNazwy, "", zajeteSesje)

        Dim eksportOpcje = styl.Eksport.Kopia()
        eksportOpcje.PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
        Dim roz = NazwyWynikowSerii.RozszerzenieDlaFormatu(eksportOpcje.Rodzaj)
        eksportOpcje.PlikDocelowy = NazwyWynikowSerii.UnikalnaSciezka(folderWyniku, bazaNazwy, roz, zajeteSciezki, zastepujIstniejace)
        If String.IsNullOrWhiteSpace(eksportOpcje.NazwaMapy) Then
            eksportOpcje.NazwaMapy = $"{obszar.Nazwa} – {styl.Nazwa}"
        End If

        Dim zad As New DefinicjaZadaniaKolejki With {
            .Nazwa = $"{obszar.Nazwa} – {styl.Nazwa}",
            .RodzajOperacji = RodzajOperacjiKolejki.PobierzIEksportuj,
            .FolderSesji = folderSesji,
            .Obszar = kopiaObszaru,
            .Pobieranie = styl.Pobieranie.Kopia(),
            .Eksport = eksportOpcje
        }
        For Each w In styl.Warstwy
            If w IsNot Nothing Then zad.Warstwy.Add(w.Kopia())
        Next
        Return zad
    End Function

End Class
