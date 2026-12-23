Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Windows.Forms
Imports Xunit

Public Class StylOkienTesty

    <Fact>
    Public Sub StylOkien_AkcentZgodnyZForm1()
        Assert.Equal(Color.FromArgb(25, 78, 128), StylOkien.Akcent)
        Assert.Equal(Global.MapoTero.Form1.KolorAkcjiOkna, StylOkien.Akcent)
    End Sub

    <Fact>
    Public Sub StylGlownegoPrzycisku_UstawiaKoloryIReagujeNaEnabled_Idempotentnie()
        Using btn As New Button With {.Text = "Zapisz", .Enabled = True, .Font = New Font("Segoe UI", 9.0!)}
            StylOkien.StylGlownegoPrzycisku(btn)
            StylOkien.StylGlownegoPrzycisku(btn)

            Assert.Equal(FlatStyle.Flat, btn.FlatStyle)
            Assert.Equal(0, btn.FlatAppearance.BorderSize)
            Assert.Equal(StylOkien.Akcent, btn.BackColor)
            Assert.Equal(Color.White, btn.ForeColor)
            Assert.True(btn.Font.Bold)

            btn.Enabled = False
            Assert.Equal(StylOkien.AkcentNieaktywny, btn.BackColor)
            Assert.Equal(StylOkien.AkcentTekstNieaktywny, btn.ForeColor)

            btn.Enabled = True
            Assert.Equal(StylOkien.Akcent, btn.BackColor)
            Assert.Equal(Color.White, btn.ForeColor)
        End Using
    End Sub

    <Fact>
    Public Sub StylDialogu_UstawiaShowIconOrazOpcjonalnyPrzycisk()
        Using frm As New Form(), btn As New Button With {.Text = "OK"}
            StylOkien.StylDialogu(frm, btn)
            Assert.False(frm.ShowIcon)
            Assert.Equal(StylOkien.Akcent, btn.BackColor)

            StylOkien.StylDialogu(frm, pokazIkone:=True)
            Assert.True(frm.ShowIcon)
        End Using
    End Sub

    <Fact>
    Public Sub StylDialogu_NadajeIkoneProgramuTakzeOknuZUkrytaIkona()
        Using domyslne As New Form(), frm As New Form(), narzedzie As New Form()
            StylOkien.StylDialogu(frm)
            StylOkien.StylDialogu(narzedzie, pokazIkone:=True)
            Assert.NotNull(StylOkien.IkonaProgramu)
            Assert.NotSame(domyslne.Icon, frm.Icon)
            Assert.Same(StylOkien.IkonaProgramu, frm.Icon)
            Assert.Same(StylOkien.IkonaProgramu, narzedzie.Icon)
        End Using
    End Sub

    <Fact>
    Public Sub StylPrzyciskow_ObejmujeZagniezdzoneIPomijaGlownyOrazProbkiKoloru()
        Using frm As New Form(), panel As New Panel(), wewnetrzny As New FlowLayoutPanel(),
              zwykly As New Button(), nieaktywny As New Button With {.Enabled = False}, glowny As New Button(),
              probka As New Button With {.BackColor = Color.Black, .ForeColor = Color.White},
              pozniejProbka As New Button()
            wewnetrzny.Controls.AddRange({zwykly, nieaktywny, glowny, probka, pozniejProbka})
            panel.Controls.Add(wewnetrzny)
            frm.Controls.Add(panel)
            StylOkien.StylGlownegoPrzycisku(glowny)
            StylOkien.StylPrzyciskow(frm)
            StylOkien.StylPrzyciskow(frm)

            Assert.Equal(FlatStyle.Flat, zwykly.FlatStyle)
            Assert.Equal(Color.White, zwykly.BackColor)
            Assert.Equal(StylOkien.Akcent, glowny.BackColor)
            Assert.Equal(Color.Black, probka.BackColor)
            Assert.Equal(StylOkien.TloNieaktywne, nieaktywny.BackColor)
            nieaktywny.Enabled = True
            Assert.Equal(Color.White, nieaktywny.BackColor)
            Assert.Equal(StylOkien.TekstGlowny, nieaktywny.ForeColor)

            'próbka koloru ustawiona po nadaniu stylu nie traci barwy przy zmianie stanu
            pozniejProbka.BackColor = Color.Red
            pozniejProbka.Enabled = False
            pozniejProbka.Enabled = True
            Assert.Equal(Color.Red, pozniejProbka.BackColor)
        End Using
    End Sub

    <Fact>
    Public Sub KolorKomunikatu_ZamieniaKoloryRodzajuNaPalete()
        Assert.Equal(StylOkien.BladTekst, StylOkien.KolorKomunikatu(Color.Red))
        Assert.Equal(StylOkien.SukcesTekst, StylOkien.KolorKomunikatu(Color.Green))
        Assert.Equal(StylOkien.OstrzezenieTekst, StylOkien.KolorKomunikatu(Color.DarkOrange))
        Assert.Equal(StylOkien.InfoTekst, StylOkien.KolorKomunikatu(StylOkien.InfoTekst))
    End Sub

    <Fact>
    Public Sub WyrownajStopke_UstawiaWysokoscTylkoWRzedzieZamykania()
        Using frm As New Form With {.ClientSize = New Size(400, 300)},
              pomoc As New Button With {.Text = "Pomoc", .Bounds = New Rectangle(10, 260, 75, 26)},
              zapisz As New Button With {.Text = "Zapisz", .Bounds = New Rectangle(200, 258, 90, 32)},
              zamknij As New Button With {.Text = "Zamknij", .Bounds = New Rectangle(300, 262, 75, 23)},
              przegladaj As New Button With {.Text = "Wybierz…", .Bounds = New Rectangle(300, 20, 75, 23)}
            frm.Controls.AddRange({pomoc, zapisz, zamknij, przegladaj})
            StylOkien.WyrownajStopke(frm)
            Dim wysokosc = frm.LogicalToDeviceUnits(StylOkien.WysokoscPrzyciskuStopki)
            For Each b In {pomoc, zapisz, zamknij}
                Assert.Equal(wysokosc, b.Height)
            Next
            Assert.Equal(23, przegladaj.Height)
        End Using
    End Sub

End Class
