'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core

Partial Public Class Form1

    Private _menuDodajDoKolejki As ToolStripMenuItem
    Private _menuSeriaMap As ToolStripMenuItem
    Private _menuKolejkaZadan As ToolStripMenuItem
    Private _oknoKolejki As FormKolejka

    Private Sub InicjalizujKolejke()
        _menuDodajDoKolejki = New ToolStripMenuItem("Dodaj do kolejki…") With {.Name = "DodajDoKolejkiToolStripMenuItem"}
        _menuSeriaMap = New ToolStripMenuItem("Przygotuj serię map…") With {.Name = "PrzygotujSerieMapToolStripMenuItem"}
        _menuKolejkaZadan = New ToolStripMenuItem("Kolejka zadań…") With {.Name = "KolejkaZadanToolStripMenuItem"}

        AddHandler _menuDodajDoKolejki.Click, Sub() DodajBiezaceDoKolejki()
        AddHandler _menuSeriaMap.Click, Sub() PrzygotujSerieMap()
        AddHandler _menuKolejkaZadan.Click, Sub() OtworzKolejkeZadan()
        AddHandler SesjaToolStripMenuItem.DropDownOpening, AddressOf OdswiezEtykieteKolejki

        Dim indeksWstawienia = Math.Min(2, SesjaToolStripMenuItem.DropDownItems.Count)
        SesjaToolStripMenuItem.DropDownItems.Insert(indeksWstawienia, _menuDodajDoKolejki)
        SesjaToolStripMenuItem.DropDownItems.Insert(indeksWstawienia + 1, _menuSeriaMap)
        SesjaToolStripMenuItem.DropDownItems.Insert(indeksWstawienia + 2, _menuKolejkaZadan)
        SesjaToolStripMenuItem.DropDownItems.Insert(indeksWstawienia + 3, New ToolStripSeparator())
    End Sub

    Private Sub OdswiezEtykieteKolejki(sender As Object, e As EventArgs)
        If _menuKolejkaZadan Is Nothing Then Return
        Try
            Dim liczba = KolejkaSesjiService.Instancja.LiczbaDoWykonania()
            _menuKolejkaZadan.Text = If(liczba > 0, $"Kolejka zadań… ({liczba})", "Kolejka zadań…")
        Catch
            _menuKolejkaZadan.Text = "Kolejka zadań…"
        End Try
    End Sub

    Private Function CzyKolejkaBlokujeRecznePobieranie() As Boolean
        If Not KolejkaSesjiService.CzyPracujeJesliUtworzona Then Return False
        Dim odp = MessageBox.Show(Me,
                                  "Trwa wykonywanie kolejki zadań w tle." & Environment.NewLine & Environment.NewLine &
                                  "W pierwszym wydaniu nie uruchamia się równolegle drugiego pobierania." & Environment.NewLine &
                                  "Tak – dodaj bieżącą mapę do kolejki" & Environment.NewLine &
                                  "Nie – otwórz okno kolejki",
                                  "Trwa wykonywanie kolejki",
                                  MessageBoxButtons.YesNoCancel,
                                  MessageBoxIcon.Information)
        If odp = DialogResult.Yes Then
            DodajBiezaceDoKolejki()
        ElseIf odp = DialogResult.No Then
            OtworzKolejkeZadan()
        End If
        Return True
    End Function

    Private Sub OtworzKolejkeZadan()
        If _oknoKolejki Is Nothing OrElse _oknoKolejki.IsDisposed Then
            _oknoKolejki = New FormKolejka(KolejkaSesjiService.Instancja,
                                           Function() BudujDefinicjeZadaniaZBiezacegoWidoku(RodzajOperacjiKolejki.PobierzIEksportuj))
        End If
        If Not _oknoKolejki.Visible Then
            _oknoKolejki.Show(Me)
        Else
            _oknoKolejki.Activate()
        End If
    End Sub

    Private Sub DodajBiezaceDoKolejki()
        Dim def = BudujDefinicjeZadaniaZBiezacegoWidoku(RodzajOperacjiKolejki.PobierzIEksportuj)
        If def Is Nothing Then Return
        Using dlg As New FormDodajZadanie(def, trybEdycjiNazwy:=False)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                KolejkaSesjiService.Instancja.DodajZadanie(dlg.Zadanie)
                OtworzKolejkeZadan()
            End If
        End Using
    End Sub

    Private Sub PrzygotujSerieMap()
        Dim def = BudujDefinicjeZadaniaZBiezacegoWidoku(RodzajOperacjiKolejki.PobierzIEksportuj)
        If def Is Nothing Then Return
        Dim sciezkaObszarow = Program.SciezkaPlikuStanu("moje_obszary.json")
        Dim zapisane = If(File.Exists(sciezkaObszarow), MojeObszary.Wczytaj(sciezkaObszarow), New System.Collections.Generic.List(Of ZapisanyObszar)())
        Using dlg As New FormSeriaMap(def, zapisane)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                For Each zad In dlg.PlanowaneZadania
                    KolejkaSesjiService.Instancja.DodajZadanie(zad)
                Next
                OtworzKolejkeZadan()
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Tworzy niezależną definicję zadania kolejki z bieżącego stanu okna głównego (bez modyfikowania sesji na dysku).
    ''' </summary>
    Friend Function BudujDefinicjeZadaniaZBiezacegoWidoku(rodzaj As RodzajOperacjiKolejki) As DefinicjaZadaniaKolejki
        Dim siatka = BiezacaSiatka()
        If Not siatka.Poprawna Then
            PokazBladSesji("Niepoprawny zasięg pobierania: " & siatka.PowodNiepoprawnosci & ".")
            Return Nothing
        End If
        If _zestaw.Liczba = 0 Then
            PokazBladSesji("Nie wybrano żadnej warstwy. Aby dodać zadanie do kolejki, wybierz co najmniej jedną warstwę.")
            Return Nothing
        End If

        Dim zrodlaSesji = ZrodlaMapSesji()
        Dim folderSesji = If(String.IsNullOrWhiteSpace(Ustawienia.FolderSegmentow),
                             Path.Combine(Program.FolderDownload(), "kolejka_" & DateTime.Now.ToString("yyyyMMdd_HHmmss")),
                             Ustawienia.FolderSegmentow)
        Dim folderWyniku = If(String.IsNullOrWhiteSpace(Ustawienia.FolderWynikowy),
                              Program.FolderDownload(),
                              Ustawienia.FolderWynikowy)

        Dim nazwaGlowna = String.Join(" + ", _zestaw.Warstwy.Take(2).Select(Function(w) NazwaWarstwy(w)))
        If String.IsNullOrWhiteSpace(nazwaGlowna) Then nazwaGlowna = "Mapa_MapoTero"
        Dim bezpiecznaNazwa = String.Concat(nazwaGlowna.Select(Function(c) If(Path.GetInvalidFileNameChars().Contains(c), "_"c, c))).Trim()
        If String.IsNullOrWhiteSpace(bezpiecznaNazwa) Then bezpiecznaNazwa = "Mapa_MapoTero"

        Dim def As New DefinicjaZadaniaKolejki With {
            .Nazwa = $"{nazwaGlowna} ({DateTime.Now:HH:mm})",
            .RodzajOperacji = rodzaj,
            .FolderSesji = Path.GetFullPath(folderSesji)
        }
        Dim biezacyObszar = BiezacyObszarPobierania()
        Dim geometriaJson As String = ""
        Dim identyfikatorPlanu As String = ""
        If biezacyObszar IsNot Nothing AndAlso biezacyObszar.Poprawny Then
            Dim plan = PlanSegmentowObszaru.Utworz(biezacyObszar, siatka, Ustawienia.Uklad)
            identyfikatorPlanu = plan.IdentyfikatorPlanu
            If biezacyObszar.Rodzaj = RodzajObszaruPobierania.Poligon OrElse
               biezacyObszar.Rodzaj = RodzajObszaruPobierania.Kolo OrElse
               biezacyObszar.Rodzaj = RodzajObszaruPobierania.Punkty Then
                geometriaJson = GeometriaSesji.DoJson(biezacyObszar)
            End If
        End If

        def.Obszar = New ParametryObszaruKolejki With {
            .KodEpsg = Ustawienia.Uklad.Epsg,
            .XDol = siatka.Obszar.XDol,
            .XGora = siatka.Obszar.XGora,
            .YLewy = siatka.Obszar.YLewy,
            .YPrawy = siatka.Obszar.YPrawy,
            .PikselMetry = siatka.RozmiarPiksela,
            .BokSegmentuPiksele = siatka.BokSegmentuPx,
            .NumeracjaTekst = If(String.IsNullOrWhiteSpace(Ustawienia.Numeracja), "y_x", Ustawienia.Numeracja),
            .IdentyfikatorPlanu = identyfikatorPlanu,
            .GeometriaObszaru = geometriaJson
        }
        def.Pobieranie = New ParametryPobieraniaKolejki With {
            .FormatObrazu = If(String.IsNullOrWhiteSpace(Ustawienia.Format), "jpeg", Ustawienia.Format),
            .Prefiks = If(Ustawienia.Prefiks, "_"),
            .LiczbaWatkow = Math.Max(1, Ustawienia.LiczbaWatkow),
            .LimitCzasuSekundy = Math.Max(30, Ustawienia.LimitCzasuSekundy),
            .IloscProb = Math.Max(1, Ustawienia.IloscProbPobrania),
            .PrzerwaSekundy = Math.Max(0, Ustawienia.PrzerwaMiedzyProbami),
            .Przezroczystosc = EfektywnaPrzezroczystosc(),
            .ZachowajKafleWmts = Ustawienia.ZachowajKafleWmts,
            .JakoscJpegWmts = Ustawienia.JakoscJpegWmts,
            .IgnorujSsl = zrodlaSesji.Values.Any(Function(p) p IsNot Nothing AndAlso p.IgnorujSsl),
            .Odswiez = False
        }

        For Each w In _zestaw.Warstwy
            Dim src As PlikWarstw = Nothing
            If Not String.IsNullOrWhiteSpace(w.Zbior) Then zrodlaSesji.TryGetValue(w.Zbior, src)
            def.Warstwy.Add(New WarstwaZadaniaKolejki With {
                .Zbior = If(w.Zbior, ""),
                .Nazwa = If(w.Nazwa, ""),
                .Adres = If(w.Adres, ""),
                .Krycie = w.Krycie,
                .TrybMieszania = w.TrybMieszania.ToString(),
                .FormatObrazu = If(src IsNot Nothing, src.FormatObrazu, def.Pobieranie.FormatObrazu),
                .TypUslugi = If(src IsNot Nothing, src.Typ, TypUslugiMapowej.Nieznana),
                .Subdomeny = If(src IsNot Nothing AndAlso src.Subdomeny.Count > 0, String.Join(",", src.Subdomeny), ""),
                .ZMin = If(src IsNot Nothing, src.ZMin, 0),
                .ZMax = If(src IsNot Nothing, src.ZMax, 0),
                .RozmiarKafla = If(src IsNot Nothing, src.RozmiarKafla, 0),
                .Nakladka = src IsNot Nothing AndAlso src.Nakladka,
                .OdstepMs = If(src IsNot Nothing, src.OdstepMs, 0),
                .MaksWatkow = If(src IsNot Nothing, src.MaksWatkow, 0),
                .Referer = If(src?.Referer, ""),
                .Atrybucja = If(src?.Atrybucja, ""),
                .MaksRozmiarSegmentu = If(src IsNot Nothing, src.MaksRozmiarSegmentu, 0),
                .IgnorujSsl = src IsNot Nothing AndAlso src.IgnorujSsl
            })
        Next

        def.Eksport = New ParametryEksportuKolejki With {
            .Rodzaj = RodzajEksportu.MBTiles,
            .TrybWykonania = RodzajWykonaniaEksportu.Standardowy,
            .NazwaMapy = nazwaGlowna,
            .PlikDocelowy = Path.Combine(folderWyniku, $"{bezpiecznaNazwa}_{DateTime.Now:yyyyMMdd_HHmmss}.mbtiles"),
            .PoziomMin = 10,
            .PoziomMax = 16,
            .JakoscJpeg = 85,
            .PolitykaZapisu = PolitykaZapisuWyniku.TylkoNowePliki
        }

        Return def
    End Function

End Class
