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

End Class
