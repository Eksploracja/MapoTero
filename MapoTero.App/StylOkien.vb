'Copyright (C) <2015-2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.
'
'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.
'
'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Option Strict On
Option Explicit On
Option Infer On

Imports System.Drawing
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms

''' <summary>
''' Centralna paleta kartograficzna i pomocniki spójnego wyglądu wszystkich okien narzędzi MapoTero.
''' </summary>
Public Module StylOkien

    ' Kolor przewodni (kartograficzny granat zgodny z oknem głównym Form1)
    Public ReadOnly Akcent As Color = Color.FromArgb(25, 78, 128)
    Public ReadOnly AkcentHover As Color = Color.FromArgb(19, 62, 102)
    Public ReadOnly AkcentDown As Color = Color.FromArgb(14, 48, 80)
    Public ReadOnly AkcentNieaktywny As Color = Color.FromArgb(184, 198, 212)
    Public ReadOnly AkcentTekstNieaktywny As Color = Color.FromArgb(95, 110, 126)

    ' Powierzchnie, linie i typografia
    Public ReadOnly TloDialogu As Color = SystemColors.Control
    Public ReadOnly TloPanelu As Color = Color.FromArgb(242, 245, 249)
    Public ReadOnly TloStopki As Color = Color.FromArgb(242, 245, 249)
    Public ReadOnly TloNaglowka As Color = Color.FromArgb(236, 241, 247)
    Public ReadOnly TloBelki As Color = Color.FromArgb(225, 232, 240)
    Public ReadOnly TloObszaruPodgladu As Color = Color.FromArgb(228, 234, 240)
    Public ReadOnly LiniaSeparatora As Color = Color.FromArgb(207, 218, 229)
    Public ReadOnly RamkaKarty As Color = Color.FromArgb(184, 198, 212)

    Public ReadOnly TekstGlowny As Color = Color.FromArgb(24, 39, 54)
    Public ReadOnly TekstNaglowka As Color = Color.FromArgb(20, 56, 94)
    Public ReadOnly TekstPomocniczy As Color = Color.FromArgb(75, 94, 113)

    ' Spójne kolory komunikatów i stanów
    Public ReadOnly SukcesTekst As Color = Color.FromArgb(22, 101, 52)
    Public ReadOnly SukcesTlo As Color = Color.FromArgb(238, 250, 242)
    Public ReadOnly OstrzezenieTekst As Color = Color.FromArgb(146, 82, 0)
    Public ReadOnly OstrzezenieTlo As Color = Color.FromArgb(255, 248, 225)
    Public ReadOnly BladTekst As Color = Color.FromArgb(165, 28, 28)
    Public ReadOnly BladTlo As Color = Color.FromArgb(254, 242, 242)
    Public ReadOnly InfoTekst As Color = Color.FromArgb(25, 78, 128)
    Public ReadOnly InfoTlo As Color = Color.FromArgb(234, 242, 251)

    Private ReadOnly _ostylowanePrzyciski As New ConditionalWeakTable(Of Button, Object)()

    ''' <summary>Wygląd zwykłych przycisków bez zmiany ich rozmiaru i kroju pisma.</summary>
    Public Sub StylZwyklegoPrzycisku(przycisk As Button)
        przycisk.FlatStyle = FlatStyle.Flat
        przycisk.FlatAppearance.BorderColor = LiniaSeparatora
        przycisk.FlatAppearance.MouseOverBackColor = TloNaglowka
        przycisk.FlatAppearance.MouseDownBackColor = TloBelki
        przycisk.BackColor = Color.White
        przycisk.ForeColor = TekstGlowny
        przycisk.Cursor = Cursors.Hand
        przycisk.UseVisualStyleBackColor = False
    End Sub

    ''' <summary>
    ''' Nadaje przyciskowi głównej akcji spójny styl kartograficznego granatu z obsługą stanu nieaktywnego.
    ''' Bezpieczne przy wielokrotnym wywołaniu dla tej samej kontrolki.
    ''' </summary>
    Public Sub StylGlownegoPrzycisku(btn As Button)
        If btn Is Nothing Then Return
        btn.FlatStyle = FlatStyle.Flat
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = AkcentHover
        btn.FlatAppearance.MouseDownBackColor = AkcentDown
        btn.UseVisualStyleBackColor = False

        Dim znacznik As Object = Nothing
        If Not _ostylowanePrzyciski.TryGetValue(btn, znacznik) Then
            _ostylowanePrzyciski.Add(btn, New Object())
            If btn.Font IsNot Nothing AndAlso Not btn.Font.Bold Then
                btn.Font = New Font(btn.Font, FontStyle.Bold)
            End If
            AddHandler btn.EnabledChanged, Sub() AktualizujKolorGlownegoPrzycisku(btn)
        End If
        AktualizujKolorGlownegoPrzycisku(btn)
    End Sub

    Private Sub AktualizujKolorGlownegoPrzycisku(btn As Button)
        If btn Is Nothing OrElse btn.IsDisposed Then Return
        If btn.Enabled Then
            btn.BackColor = Akcent
            btn.ForeColor = Color.White
        Else
            btn.BackColor = AkcentNieaktywny
            btn.ForeColor = AkcentTekstNieaktywny
        End If
    End Sub

    Private ReadOnly _ikonaProgramu As New Lazy(Of Icon)(
        Function() TryCast(New System.ComponentModel.ComponentResourceManager(GetType(Form1)).GetObject("$this.Icon"), Icon))

    ''' <summary>Ikona programu (ta sama co w oknie głównym), wspólna dla wszystkich okien.</summary>
    Public ReadOnly Property IkonaProgramu As Icon
        Get
            Return _ikonaProgramu.Value
        End Get
    End Property

    ''' <summary>
    ''' Ujednolica okno dialogowe: ikona paska tytułu oraz opcjonalny przycisk głównej akcji.
    ''' Ikonę programu dostaje każde okno, także z ukrytą ikoną paska tytułu, bo Windows pokazuje ją na pasku zadań.
    ''' </summary>
    Public Sub StylDialogu(form As Form, Optional glownyPrzycisk As Button = Nothing, Optional pokazIkone As Boolean = False)
        If form Is Nothing Then Return
        If IkonaProgramu IsNot Nothing Then form.Icon = IkonaProgramu
        form.ShowIcon = pokazIkone
        If glownyPrzycisk IsNot Nothing Then StylGlownegoPrzycisku(glownyPrzycisk)
    End Sub

    ''' <summary>Spójne okno wprowadzania krótkiego tekstu (zastępuje archaiczny Microsoft.VisualBasic.Interaction.InputBox).</summary>
    Public Function ZapytajOTekst(rodzic As IWin32Window, tytul As String, opis As String, Optional domyslnaWartosc As String = "") As String
        Using dlg As New Form With {
            .Text = tytul,
            .FormBorderStyle = FormBorderStyle.FixedDialog,
            .MaximizeBox = False,
            .MinimizeBox = False,
            .ShowInTaskbar = False,
            .StartPosition = If(rodzic IsNot Nothing, FormStartPosition.CenterParent, FormStartPosition.CenterScreen),
            .ClientSize = New Size(400, 134),
            .AutoScaleMode = AutoScaleMode.Font,
            .Font = New Font("Segoe UI", 9.0F)
        }
            Dim lbl As New Label With {
                .Text = opis,
                .Location = New Point(14, 14),
                .Size = New Size(372, 34)
            }
            Dim txt As New TextBox With {
                .Name = "txtWartosc",
                .Text = If(domyslnaWartosc, ""),
                .Location = New Point(14, 52),
                .Size = New Size(372, 23)
            }
            Dim btnOk As New Button With {
                .Name = "btnOK",
                .Text = "OK",
                .DialogResult = DialogResult.OK,
                .Location = New Point(216, 90),
                .Size = New Size(82, 28)
            }
            Dim btnAnuluj As New Button With {
                .Name = "btnAnuluj",
                .Text = "Anuluj",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(304, 90),
                .Size = New Size(82, 28),
                .UseVisualStyleBackColor = True
            }
            StylDialogu(dlg, btnOk)
            dlg.Controls.AddRange({lbl, txt, btnOk, btnAnuluj})
            dlg.AcceptButton = btnOk
            dlg.CancelButton = btnAnuluj
            AddHandler dlg.Shown, Sub()
                                      txt.Focus()
                                      txt.SelectAll()
                                  End Sub
            If dlg.ShowDialog(rodzic) <> DialogResult.OK Then Return Nothing
            Return txt.Text.Trim()
        End Using
    End Function

End Module
