Option Strict On
Option Explicit On
Option Infer On

Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>Testy UI dla Etapu II: tryb rysowania i szkicowania obszarów na mapie (uruchamiane w GitHub Actions).</summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class RysowanieObszaruUiTesty

    <Fact>
    Public Sub Form1_RozpocznijRysowanieObszaru_WlaczaiWylaczaTrybSzkicu()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Using f As New MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()
                    Assert.False(f.CzyTrybSzkicuObszaru)

                    f.RozpocznijRysowanieObszaru(TypSzkicuObszaru.Wielobok)
                    Application.DoEvents()
                    Assert.True(f.CzyTrybSzkicuObszaru)

                    f.RozpocznijRysowanieObszaru(TypSzkicuObszaru.Punkty)
                    Application.DoEvents()
                    Assert.True(f.CzyTrybSzkicuObszaru)
                End Using
            End Sub)
    End Sub

End Class
