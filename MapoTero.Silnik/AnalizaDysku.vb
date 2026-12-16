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

''' <summary>Podsumowanie zajętości miejsca na jednym woluminie.</summary>
Public NotInheritable Class PodsumowanieWoluminu
    Public Property KorzenWoluminu As String = ""
    Public Property WolneMiejsceBajty As Long?
    Public Property CalkowityRozmiarDyskuBajty As Long?
    Public Property RozpoznaneZasobyMapoTeroBajty As Long
    Public Property PozostalePlikiWBadanychFolderachBajty As Long
    Public Property RozmiaryKategorii As IReadOnlyDictionary(Of KategoriaZajetosciDysku, Long)
    Public Property NajwiekszeMapy As IReadOnlyList(Of WpisZeskanowanegoPliku) = Array.Empty(Of WpisZeskanowanegoPliku)()
    Public Property NajwiekszeSesje As IReadOnlyList(Of WpisZeskanowanejSesji) = Array.Empty(Of WpisZeskanowanejSesji)()
End Class

''' <summary>Analiza zajętości dysku pogrupowana według woluminów i kategorii MapoTero.</summary>
Public NotInheritable Class AnalizaDysku

    Private Sub New()
    End Sub

    Public Shared Function ZbudujRaportWoluminow(raport As RaportSkanowaniaMap,
                                                Optional pobierzInfoWoluminu As Func(Of String, (Wolne As Long?, Calkowite As Long?)) = Nothing) As List(Of PodsumowanieWoluminu)
        If raport Is Nothing Then Throw New ArgumentNullException(NameOf(raport))
        Dim czytajDysk = If(pobierzInfoWoluminu, New Func(Of String, (Wolne As Long?, Calkowite As Long?))(AddressOf PobierzMiejsceZDysku))

        Dim grupyPlikow = raport.Pliki.GroupBy(Function(p) WyznaczKorzen(p.PelnaSciezka), StringComparer.OrdinalIgnoreCase)
        Dim wyniki As New List(Of PodsumowanieWoluminu)()

        For Each grupa In grupyPlikow
            Dim korzen = grupa.Key
            If String.IsNullOrEmpty(korzen) Then Continue For

            Dim kategorie As New Dictionary(Of KategoriaZajetosciDysku, Long)()
            For Each k As KategoriaZajetosciDysku In [Enum].GetValues(GetType(KategoriaZajetosciDysku))
                kategorie(k) = 0L
            Next

            For Each plik In grupa
                kategorie(plik.Klasyfikacja.KategoriaZajetosci) += plik.RozmiarBajty
            Next

            Dim rozpoznane = kategorie(KategoriaZajetosciDysku.GotoweMapy) +
                             kategorie(KategoriaZajetosciDysku.SegmentySesji) +
                             kategorie(KategoriaZajetosciDysku.KaflePomocnicze) +
                             kategorie(KategoriaZajetosciDysku.PodkladMapy) +
                             kategorie(KategoriaZajetosciDysku.Galeria) +
                             kategorie(KategoriaZajetosciDysku.Tymczasowe) +
                             kategorie(KategoriaZajetosciDysku.KonfiguracjaIGeoreferencja)

            Dim najwiekszeMapy = grupa _
                .Where(Function(p) p.Klasyfikacja.Kategoria = KategoriaPlikuMapy.GotoweOpracowanie) _
                .OrderByDescending(Function(p) p.RozmiarBajty) _
                .Take(20) _
                .ToList()

            Dim najwiekszeSesje = raport.Sesje _
                .Where(Function(s) String.Equals(WyznaczKorzen(s.FolderSesji), korzen, StringComparison.OrdinalIgnoreCase)) _
                .OrderByDescending(Function(s) s.RozmiarSegmentowBajty + s.RozmiarKafliPomocniczychBajty) _
                .Take(20) _
                .ToList()

            Dim info = czytajDysk(korzen)
            wyniki.Add(New PodsumowanieWoluminu With {
                .KorzenWoluminu = korzen,
                .WolneMiejsceBajty = info.Wolne,
                .CalkowityRozmiarDyskuBajty = info.Calkowite,
                .RozpoznaneZasobyMapoTeroBajty = rozpoznane,
                .PozostalePlikiWBadanychFolderachBajty = kategorie(KategoriaZajetosciDysku.Pozostale),
                .RozmiaryKategorii = kategorie,
                .NajwiekszeMapy = najwiekszeMapy,
                .NajwiekszeSesje = najwiekszeSesje
            })
        Next

        Return wyniki.OrderBy(Function(w) w.KorzenWoluminu, StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    Private Shared Function WyznaczKorzen(sciezka As String) As String
        If String.IsNullOrWhiteSpace(sciezka) Then Return ""
        Try
            Return If(Path.GetPathRoot(Path.GetFullPath(sciezka)), "")
        Catch
            Return ""
        End Try
    End Function

    Private Shared Function PobierzMiejsceZDysku(korzen As String) As (Wolne As Long?, Calkowite As Long?)
        Try
            Dim di As New DriveInfo(korzen)
            If Not di.IsReady Then Return (Nothing, Nothing)
            Return (di.AvailableFreeSpace, di.TotalSize)
        Catch
            Return (Nothing, Nothing)
        End Try
    End Function

End Class
