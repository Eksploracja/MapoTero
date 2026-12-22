Option Strict On
Option Explicit On
Option Infer On

Imports System.IO
Imports System.Linq
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>Testy UI dla Etapu III: okno biblioteki map, mapy zasięgów, miejsca na dysku i czyszczenia buforów (GitHub Actions).</summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class BibliotekaUiTesty

    <Fact>
    Public Sub FormBibliotekaMapICzyszczenieBuforow_OtwierajaSieZTrzemaZakladkami()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Using f As New MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    Assert.Equal(-1, f.MenuStrip1.Items.IndexOfKey("MojeMapyMenuToolStripMenuItem"))
                    Dim idxMojeMapy = f.NarzedziaToolStripMenuItem.DropDownItems.IndexOfKey("MojeMapyToolStripMenuItem")
                    Dim idxMiejsceNaDysku = f.NarzedziaToolStripMenuItem.DropDownItems.IndexOfKey("MiejsceNaDyskuToolStripMenuItem")
                    Assert.True(idxMojeMapy >= 0 AndAlso idxMiejsceNaDysku = idxMojeMapy + 1)

                    Using bib As New MapoTero.FormBibliotekaMap(f, 0, Nothing)
                        OknoTestowe.Pokaz(bib)
                        Application.DoEvents()
                        Assert.Equal("Moje mapy", bib.Text)
                        Dim zakladki = bib.Controls.OfType(Of TabControl)().FirstOrDefault()
                        Assert.NotNull(zakladki)
                        Assert.Equal(3, zakladki.TabPages.Count)
                    End Using
                End Using

                Dim temp = Path.Combine(Path.GetTempPath(), "mapotero_bib_ui_" & System.Guid.NewGuid().ToString("N"))
                Directory.CreateDirectory(temp)
                Try
                    Dim raport = (New MapoTero.SkanerZasobowMap()).SkanujAsync(New MapoTero.OpcjeSkanowaniaMap With {.SciezkiKorzeni = {temp}}).GetAwaiter().GetResult()
                    Using czysc As New MapoTero.FormCzyszczenieBuforow(raport, temp, temp, temp, temp, "")
                        OknoTestowe.Pokaz(czysc)
                        Application.DoEvents()
                        Assert.Contains("Zwalnianie miejsca", czysc.Text)
                    End Using
                Finally
                    If Directory.Exists(temp) Then Directory.Delete(temp, recursive:=True)
                End Try
            End Sub)
    End Sub

End Class
