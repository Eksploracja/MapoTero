Public Class Instrukcja_Obslugi

    Private Sub Instrukcja_Obslugi_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        StylOkien.StylDialogu(Me)
        Dim zamknij As New Button With {.Text = "Zamknij", .DialogResult = DialogResult.Cancel, .AutoSize = True}
        Dim stopka As New FlowLayoutPanel With {
            .Dock = DockStyle.Bottom, .FlowDirection = FlowDirection.RightToLeft, .AutoSize = True,
            .Padding = New Padding(0, 6, 0, 0)
        }
        stopka.Controls.Add(zamknij)
        Controls.Add(stopka)
        CancelButton = zamknij
        ActiveControl = RichTextBox1
        RichTextBox1.Select(0, 0)
        RichTextBox1.ScrollToCaret()
        PomocProgramu.ZamykanieKlawiszemEsc(Me, rozmiarMinimalny:=True)
    End Sub

End Class
