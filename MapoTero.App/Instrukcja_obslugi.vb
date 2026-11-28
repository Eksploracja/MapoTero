Public Class Instrukcja_Obslugi

    Private Sub Instrukcja_Obslugi_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        StylOkien.StylDialogu(Me)
        PomocProgramu.ZamykanieKlawiszemEsc(Me, rozmiarMinimalny:=True)
    End Sub

End Class
