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
Imports MapoTero.Core

''' <summary>
''' Buduje obiekty wykonawcze Silnika (<see cref="ZadaniePobierania"/>, <see cref="ZadanieEksportu"/>)
''' wyłącznie z trwałej definicji zadania kolejki, bez odczytywania bieżących ustawień formularza ani globalnej numeracji domyślnej.
''' </summary>
Public NotInheritable Class PrzygotowanieZadania

    Private Sub New()
    End Sub

    Public Shared Function UtworzSiatke(obszar As ParametryObszaruKolejki) As Siatka
        If obszar Is Nothing Then Throw New ArgumentNullException(NameOf(obszar))
        Dim zasieg As New Zasieg(obszar.XDol, obszar.YLewy, obszar.XGora, obszar.YPrawy)
        Return New Siatka(zasieg, obszar.PikselMetry, obszar.BokSegmentuPiksele)
    End Function

    Public Shared Function UtworzZadaniePobierania(zadanie As DefinicjaZadaniaKolejki) As ZadaniePobierania
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Pobieranie Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów pobierania.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)

        Dim folderSesji = Path.GetFullPath(zadanie.FolderSesji)
        If Not folderSesji.EndsWith(Path.DirectorySeparatorChar) Then
            folderSesji &= Path.DirectorySeparatorChar
        End If

        Dim warstwy As New List(Of String)
        Dim krycia As New List(Of Integer)
        Dim adresy As New List(Of String)
        Dim zbiory As New List(Of String)
        Dim trybyMieszania As New List(Of String)
        Dim zrodlaMap As New Dictionary(Of String, PlikWarstw)(StringComparer.OrdinalIgnoreCase)

        If zadanie.Warstwy IsNot Nothing Then
            For i = 0 To zadanie.Warstwy.Count - 1
                Dim w = zadanie.Warstwy(i)
                If w Is Nothing Then Continue For
                Dim nazwaZbioru = If(String.IsNullOrWhiteSpace(w.Zbior), $"zbior_{i + 1}", w.Zbior)
                warstwy.Add(If(w.Nazwa, ""))
                krycia.Add(w.Krycie)
                adresy.Add(If(w.Adres, ""))
                zbiory.Add(nazwaZbioru)
                trybyMieszania.Add(If(w.TrybMieszania, ""))

                If Not zrodlaMap.ContainsKey(nazwaZbioru) Then
                    Dim pw As New PlikWarstw With {
                        .Adres = If(w.Adres, ""),
                        .FormatObrazu = If(String.IsNullOrWhiteSpace(w.FormatObrazu), zadanie.Pobieranie.FormatObrazu, w.FormatObrazu),
                        .IgnorujSsl = zadanie.Pobieranie.IgnorujSsl OrElse w.IgnorujSsl,
                        .Typ = w.TypUslugi,
                        .ZMin = w.ZMin,
                        .ZMax = w.ZMax,
                        .RozmiarKafla = w.RozmiarKafla,
                        .Nakladka = w.Nakladka,
                        .OdstepMs = w.OdstepMs,
                        .MaksWatkow = w.MaksWatkow,
                        .Referer = If(w.Referer, ""),
                        .Atrybucja = If(w.Atrybucja, ""),
                        .MaksRozmiarSegmentu = w.MaksRozmiarSegmentu
                    }
                    If Not String.IsNullOrWhiteSpace(w.Subdomeny) Then
                        For Each sd In w.Subdomeny.Split({","c, ";"c}, StringSplitOptions.RemoveEmptyEntries)
                            Dim t = sd.Trim()
                            If t <> "" Then pw.Subdomeny.Add(t)
                        Next
                    End If
                    pw.Warstwy.Add(New WarstwaMapy With {.Nazwa = If(w.Nazwa, "")})
                    zrodlaMap(nazwaZbioru) = pw
                Else
                    zrodlaMap(nazwaZbioru).Warstwy.Add(New WarstwaMapy With {.Nazwa = If(w.Nazwa, "")})
                End If
            Next
        End If

        Dim trybyTekst = If(trybyMieszania.Any(Function(t) Not String.IsNullOrWhiteSpace(t)),
                            String.Join(";", trybyMieszania), "")

        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        Dim wynik As New ZadaniePobierania With {
            .Folder = folderSesji,
            .Uklad = uklad,
            .Siatka = siatka,
            .Warstwy = warstwy,
            .Krycia = krycia,
            .Adresy = adresy,
            .Zbiory = zbiory,
            .TrybyMieszania = trybyTekst,
            .ZrodlaMap = zrodlaMap,
            .AdresSerwera = If(adresy.Count > 0, adresy(0), ""),
            .Format = If(String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu), "jpeg", zadanie.Pobieranie.FormatObrazu),
            .Prefiks = If(zadanie.Pobieranie.Prefiks, "_"),
            .Numeracja = styl,
            .LiczbaWatkow = Math.Max(1, zadanie.Pobieranie.LiczbaWatkow),
            .LimitCzasuSekundy = Math.Max(5, zadanie.Pobieranie.LimitCzasuSekundy),
            .IloscProb = Math.Max(1, zadanie.Pobieranie.IloscProb),
            .PrzerwaSekundy = Math.Max(0, zadanie.Pobieranie.PrzerwaSekundy),
            .Przezroczystosc = zadanie.Pobieranie.Przezroczystosc,
            .PonawiajBialeSegmenty = zadanie.Pobieranie.PonawiajBialeSegmenty,
            .ZachowajKafleWmts = zadanie.Pobieranie.ZachowajKafleWmts,
            .JakoscJpegWmts = zadanie.Pobieranie.JakoscJpegWmts,
            .IgnorujSsl = zadanie.Pobieranie.IgnorujSsl,
            .Odswiez = zadanie.Pobieranie.Odswiez,
            .ZapisujStanSegmentow = True,
            .PlanObszaru = planObszaru
        }
        If planObszaru IsNot Nothing AndAlso planObszaru.Obszar.Rodzaj <> RodzajObszaruPobierania.Prostokat Then
            wynik.PominSegment = planObszaru.FiltrPominieciaSegmentow()
        End If
        Return wynik
    End Function

    Public Shared Function UtworzPlanObszaru(obszar As ParametryObszaruKolejki, siatka As Siatka, uklad As UkladWspolrzednych) As PlanSegmentowObszaru
        If obszar Is Nothing OrElse String.IsNullOrWhiteSpace(obszar.GeometriaObszaru) Then Return Nothing
        Try
            Dim geom = GeometriaSesji.ZJson(obszar.GeometriaObszaru)
            If geom IsNot Nothing AndAlso geom.Poprawny AndAlso geom.Rodzaj <> RodzajObszaruPobierania.Prostokat Then
                Return PlanSegmentowObszaru.Utworz(geom, siatka, uklad)
            End If
        Catch
        End Try
        Return Nothing
    End Function

    Public Shared Function SprawdzKompletnosc(zadanie As DefinicjaZadaniaKolejki) As RaportKompletnosciSesji
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)
        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        Return KontrolaKompletnosciSesji.Sprawdz(zadanie.FolderSesji, siatka, uklad, rozszerzenie, prefiks, styl, False, planObszaru)
    End Function

    Public Shared Function UtworzZadanieEksportu(zadanie As DefinicjaZadaniaKolejki) As ZadanieEksportu
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Eksport Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów eksportu.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim siatka = UtworzSiatke(zadanie.Obszar)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)

        Dim folderSesji = Path.GetFullPath(zadanie.FolderSesji)
        If Not folderSesji.EndsWith(Path.DirectorySeparatorChar) Then
            folderSesji &= Path.DirectorySeparatorChar
        End If

        Dim zrodlo As New ZrodloSegmentow(folderSesji, prefiks, styl, rozszerzenie, siatka)
        Dim planObszaru = UtworzPlanObszaru(zadanie.Obszar, siatka, uklad)
        If planObszaru IsNot Nothing Then
            zrodlo.OgraniczDoPlanu(planObszaru)
        End If
        Dim nazwaMapy = If(String.IsNullOrWhiteSpace(zadanie.Eksport.NazwaMapy),
                           Path.GetFileNameWithoutExtension(zadanie.Eksport.PlikDocelowy),
                           zadanie.Eksport.NazwaMapy)

        Dim meta As New MetadaneMapy With {
            .Tytul = nazwaMapy,
            .DataPobrania = zadanie.UtworzonoUtc.ToLocalTime().Date
        }
        If zadanie.Warstwy IsNot Nothing Then
            For Each w In zadanie.Warstwy
                If w IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(w.Nazwa) Then
                    meta.Warstwy.Add(w.Nazwa)
                End If
            Next
        End If

        Dim wynikEksport As New ZadanieEksportu With {
            .Rodzaj = zadanie.Eksport.Rodzaj,
            .Zrodlo = zrodlo,
            .Uklad = uklad,
            .Plik = Path.GetFullPath(zadanie.Eksport.PlikDocelowy),
            .Nazwa = nazwaMapy,
            .PoziomMin = zadanie.Eksport.PoziomMin,
            .PoziomMax = zadanie.Eksport.PoziomMax,
            .KaflePng = zadanie.Eksport.KaflePng,
            .Nakladka = zadanie.Eksport.Nakladka,
            .JakoscJpeg = zadanie.Eksport.JakoscJpeg,
            .KorekcjaMip = If(zadanie.Eksport.Korekcja IsNot Nothing, zadanie.Eksport.Korekcja.Kopia(), New OpcjeKorekcjiMip()),
            .Metadane = meta
        }

        If zadanie.Eksport.TrybWykonania = RodzajWykonaniaEksportu.WieloskalowyZeZrodelPoziomow AndAlso
           zadanie.StopnieSkali IsNot Nothing AndAlso zadanie.StopnieSkali.Count > 0 Then
            For Each st In zadanie.StopnieSkali
                If st Is Nothing Then Continue For
                Dim siatkaStopnia = New Siatka(New Zasieg(zadanie.Obszar.XDol, zadanie.Obszar.YLewy, zadanie.Obszar.XGora, zadanie.Obszar.YPrawy),
                                               st.PikselMetry, zadanie.Obszar.BokSegmentuPiksele)
                Dim folderStopnia = Path.GetFullPath(st.FolderSesji)
                If Not folderStopnia.EndsWith(Path.DirectorySeparatorChar) Then folderStopnia &= Path.DirectorySeparatorChar
                Dim zrStopnia As New ZrodloSegmentow(folderStopnia, prefiks, styl, rozszerzenie, siatkaStopnia)
                wynikEksport.ZrodlaPoziomow.Add(New ZrodloPoziomow With {
                    .PoziomMin = st.PoziomMin,
                    .PoziomMax = st.PoziomMax,
                    .Zrodlo = zrStopnia
                })
            Next
        End If

        Return wynikEksport
    End Function

    Public Shared Function UtworzKompilacjeMbtiles(zadanie As DefinicjaZadaniaKolejki) _
        As (Warstwy As List(Of WarstwaWielowarstwowa), Opcje As OpcjeKompilatoraMbtiles)
        If zadanie Is Nothing Then Throw New ArgumentNullException(NameOf(zadanie))
        If zadanie.Obszar Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów obszaru.")
        If zadanie.Eksport Is Nothing Then Throw New InvalidOperationException("Zadanie nie ma parametrów eksportu.")

        Dim uklad = UkladWspolrzednych.ZKodu(zadanie.Obszar.KodEpsg)
        Dim numeracjaTekst = If(String.IsNullOrWhiteSpace(zadanie.Obszar.NumeracjaTekst), "y_x", zadanie.Obszar.NumeracjaTekst)
        Dim styl = Siatka.StylZTekstu(numeracjaTekst)
        Dim prefiks = If(zadanie.Pobieranie IsNot Nothing AndAlso zadanie.Pobieranie.Prefiks IsNot Nothing,
                         zadanie.Pobieranie.Prefiks, "_")
        Dim formatObrazu = If(zadanie.Pobieranie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(zadanie.Pobieranie.FormatObrazu),
                              zadanie.Pobieranie.FormatObrazu, "jpeg")
        Dim rozszerzenie = Wms.RozszerzeniePliku(formatObrazu)

        Dim warstwy As New List(Of WarstwaWielowarstwowa)
        Dim stopnie = If(zadanie.StopnieSkali, New List(Of StopienSkaliKolejki)())
        For i = 0 To stopnie.Count - 1
            Dim st = stopnie(i)
            If st Is Nothing Then Continue For
            Dim siatkaStopnia = New Siatka(New Zasieg(zadanie.Obszar.XDol, zadanie.Obszar.YLewy, zadanie.Obszar.XGora, zadanie.Obszar.YPrawy),
                                           st.PikselMetry, zadanie.Obszar.BokSegmentuPiksele)
            Dim folderStopnia = Path.GetFullPath(st.FolderSesji)
            If Not folderStopnia.EndsWith(Path.DirectorySeparatorChar) Then folderStopnia &= Path.DirectorySeparatorChar
            Dim zrStopnia As New ZrodloSegmentow(folderStopnia, prefiks, styl, rozszerzenie, siatkaStopnia)

            warstwy.Add(New WarstwaWielowarstwowa With {
                .Folder = folderStopnia,
                .Tytul = If(String.IsNullOrWhiteSpace(st.NazwaStopnia), $"Stopień {i + 1}", st.NazwaStopnia),
                .PoziomMin = st.PoziomMin,
                .PoziomMax = st.PoziomMax,
                .Krycie = 1.0,
                .Kolejnosc = i,
                .Wlaczona = True,
                .Siatka = siatkaStopnia,
                .Uklad = uklad,
                .Zrodlo = zrStopnia
            })
        Next

        Dim nazwaMapy = If(String.IsNullOrWhiteSpace(zadanie.Eksport.NazwaMapy),
                           Path.GetFileNameWithoutExtension(zadanie.Eksport.PlikDocelowy),
                           zadanie.Eksport.NazwaMapy)
        Dim opcje As New OpcjeKompilatoraMbtiles With {
            .PlikDocelowy = Path.GetFullPath(zadanie.Eksport.PlikDocelowy),
            .Format = zadanie.Eksport.Rodzaj,
            .NazwaMapy = nazwaMapy,
            .FormatKafli = If(zadanie.Eksport.KaflePng, FormatKafliMbtiles.TylkoPng, FormatKafliMbtiles.SmartHybrid),
            .JakoscJpeg = zadanie.Eksport.JakoscJpeg,
            .PoziomMin = zadanie.Eksport.PoziomMin,
            .PoziomMax = zadanie.Eksport.PoziomMax,
            .Korekta = If(zadanie.Eksport.Korekcja IsNot Nothing, zadanie.Eksport.Korekcja.Kopia(), New OpcjeKorekcjiMip())
        }
        Return (warstwy, opcje)
    End Function

End Class
