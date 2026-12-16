Option Strict On
Option Explicit On
Option Infer On

Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>Testy UI dla Etapu I: diagnostyka pojedynczej warstwy i katalog warstw (uruchamiane w GitHub Actions).</summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class KatalogWarstwUiTesty

    <Fact>
    Public Sub FormDiagnostykaWarstwy_OtwieraSieWTrybieBezSieci()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Dim plik As New PlikWarstw With {
                    .Adres = "http://127.0.0.1/wms"
                }
                Dim pobierz As Func(Of Boolean, ParametryDiagnostykiWarstwy) =
                    Function(srodekWidoku As Boolean)
                        Return New ParametryDiagnostykiWarstwy With {
                            .NazwaWyswietlana = "Ortofotomapa test",
                            .NazwaZbioru = "Test",
                            .NazwaWarstwy = "orto",
                            .Plik = plik,
                            .Uklad = UkladWspolrzednych.PL1992,
                            .PunktTestowy = New PunktXY(500000, 500000),
                            .RozmiarPiksela = 1.0,
                            .FormatObrazu = "png",
                            .OpisMiejsca = If(srodekWidoku, "Środek widoku mapy", "Zaznaczony obszar"),
                            .JestWewnatrzObszaru = Not srodekWidoku,
                            .WersjaProgramu = "3.16"
                        }
                    End Function

                Using okno As New MapoTero.FormDiagnostykaWarstwy(pobierz, maZaznaczonyObszar:=True, trybBezSieci:=True)
                    OknoTestowe.Pokaz(okno)
                    Application.DoEvents()
                    Assert.Contains("Sprawdź działanie warstwy", okno.Text)
                End Using
            End Sub)
    End Sub

End Class
