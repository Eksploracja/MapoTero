'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Collections.Generic
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>Testy integracyjne formularzy kolejki zadań (uruchamiane na ukrytym pulpicie / w GitHub Actions).</summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class KolejkaUiTesty

    <Fact>
    Public Sub FormKolejkaIDodajZadanieIRaport_OtwierajaSieBezWyjatkow()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Dim zadanie As New DefinicjaZadaniaKolejki With {
                    .Nazwa = "Test UI",
                    .FolderSesji = "D:\Sesje\Test"
                }
                zadanie.Obszar = New ParametryObszaruKolejki With {
                    .XDol = 487000,
                    .XGora = 487512,
                    .YLewy = 637000,
                    .YPrawy = 637512,
                    .PikselMetry = 1.0,
                    .BokSegmentuPiksele = 256
                }
                zadanie.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Ortofotomapa"})
                zadanie.Eksport.PlikDocelowy = "D:\Mapy\test_ui.mbtiles"

                Using fDodaj As New MapoTero.FormDodajZadanie(zadanie)
                    OknoTestowe.Pokaz(fDodaj)
                    Application.DoEvents()
                    Assert.Equal("Dodaj zadanie do kolejki", fDodaj.Text)
                End Using

                Dim raport = GeneratorRaportuKolejki.Zbuduj(
                    {zadanie},
                    New Dictionary(Of String, Long)(),
                    TimeSpan.FromSeconds(15))
                Using fRaport As New MapoTero.FormRaportKolejki(raport)
                    OknoTestowe.Pokaz(fRaport)
                    Application.DoEvents()
                    Assert.Equal("Podsumowanie kolejki zadań", fRaport.Text)
                End Using

                Using fKolejka As New MapoTero.FormKolejka(MapoTero.KolejkaSesjiService.Instancja)
                    OknoTestowe.Pokaz(fKolejka)
                    Application.DoEvents()
                    Assert.Equal("Kolejka zadań", fKolejka.Text)
                End Using
            End Sub)
    End Sub

    ''' <summary>Seria domyślnie obejmuje tylko bieżącą kompozycję, a wczytana z pliku - wszystkie zapisane style.</summary>
    <Fact>
    Public Sub FormSeriaMap_DomyslnieJedenStylAPoWczytaniuWszystkieZapisane()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Dim zadanie As New DefinicjaZadaniaKolejki With {.Nazwa = "Seria", .FolderSesji = "D:\Sesje\Seria"}
                zadanie.Obszar = New ParametryObszaruKolejki With {
                    .XDol = 487000, .XGora = 487512, .YLewy = 637000, .YPrawy = 637512, .PikselMetry = 1.0, .BokSegmentuPiksele = 256
                }
                zadanie.Warstwy.Add(New WarstwaZadaniaKolejki With {.Zbior = "Orto", .Nazwa = "Ortofotomapa"})
                Using f As New MapoTero.FormSeriaMap(zadanie, New List(Of ZapisanyObszar)())
                    OknoTestowe.Pokaz(f)
                    Application.DoEvents()
                    Dim styl = Assert.Single(f.StyleDoZapisu())
                    Assert.Equal("Bieżąca kompozycja", styl.Nazwa)

                    Dim drugi = styl.Kopia()
                    drugi.Nazwa = "Drugi"
                    f.ZastosujSerie(New ZapisanaSeriaMap With {
                        .TrybSerii = "WieleStylow",
                        .Style = New List(Of PozycjaStyluSerii) From {styl, drugi}
                    })
                    Application.DoEvents()
                    Assert.Equal(2, f.StyleDoZapisu().Count)
                End Using
            End Sub)
    End Sub

End Class
