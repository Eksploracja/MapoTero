Imports System.IO
Imports GMap.NET
Imports MapoTero.Core

Partial Public Class Form1
    Private Function UtworzMenuMoichObszarow() As ToolStripMenuItem
        Dim menu As New ToolStripMenuItem("Moje obszary")
        AddHandler menu.DropDownOpening, Sub() OdswiezMojeObszary(menu)
        OdswiezMojeObszary(menu)
        Return menu
    End Function

    Private Sub OdswiezMojeObszary(menu As ToolStripMenuItem)
        While menu.DropDownItems.Count > 0
            menu.DropDownItems(0).Dispose()
        End While
        Dim plik = Path.Combine(If(String.IsNullOrEmpty(FolderDanych), AppContext.BaseDirectory, FolderDanych), "moje_obszary.json")
        Dim obszary As List(Of ZapisanyObszar)
        Try
            obszary = MojeObszary.Wczytaj(plik)
        Catch ex As Exception
            menu.DropDownItems.Add("Błąd odczytu zapisanych obszarów", Nothing,
                                   Sub() MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary"))
            Return
        End Try
        Dim zapisz As New ToolStripMenuItem("Zapisz bieżący zasięg…", Nothing, Sub() ZapiszMojObszar(plik, obszary))
        zapisz.Enabled = ZasiegPolXY().Poprawny
        menu.DropDownItems.Add(zapisz)
        If obszary.Count = 0 Then Return
        Dim usun As New ToolStripMenuItem("Usuń zapisany obszar")
        menu.DropDownItems.Add(usun)
        menu.DropDownItems.Add(New ToolStripSeparator())
        For Each obszar In obszary.OrderBy(Function(o) o.Nazwa, StringComparer.CurrentCultureIgnoreCase)
            Dim etykieta = obszar.Nazwa.Replace("&", "&&")
            menu.DropDownItems.Add(etykieta, Nothing, Sub() PrzywrocMojObszar(obszar))
            usun.DropDownItems.Add(etykieta, Nothing,
                Sub()
                    If MessageBox.Show(Me, "Usunąć zapisany obszar " & obszar.Nazwa & "?", "Moje obszary",
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
                    obszary.Remove(obszar)
                    ZapiszMojeObszary(plik, obszary)
                End Sub)
        Next
    End Sub

    Private Sub ZapiszMojObszar(plik As String, obszary As List(Of ZapisanyObszar))
        Dim z = ZasiegPolXY()
        If Not z.Poprawny Then Return
        Dim nazwa = If(StylOkien.ZapytajOTekst(Me, "Moje obszary", "Nazwa prostokątnego zasięgu:", ""), "")
        If nazwa.Length = 0 Then Return
        Dim stary = obszary.Find(Function(o) String.Equals(o.Nazwa, nazwa, StringComparison.CurrentCultureIgnoreCase))
        If stary IsNot Nothing Then
            If MessageBox.Show(Me, "Zastąpić zasięg " & stary.Nazwa & "?", "Moje obszary",
                               MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
            obszary.Remove(stary)
        End If
        obszary.Add(New ZapisanyObszar With {.Nazwa = nazwa, .Epsg = Ustawienia.Uklad.Epsg, .Zasieg = z})
        ZapiszMojeObszary(plik, obszary)
    End Sub

    Private Sub ZapiszMojeObszary(plik As String, obszary As List(Of ZapisanyObszar))
        Try
            MojeObszary.Zapisz(plik, obszary)
        Catch ex As Exception
            MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub PrzywrocMojObszar(obszar As ZapisanyObszar)
        If PobieranieTrwa("Wczytywanie obszaru") Then Return
        Dim z = obszar.WUkladzie(Ustawienia.Uklad)
        If Not z.Poprawny Then Return
        ZakonczWyborNaroznikow()
        UsunKorytarz(False)
        _dzialkaKatastralna = Nothing
        mapa.SelectedArea = RectLatLng.Empty
        UstawPolaZasiegu(z)
        _zasiegZaznaczonyMysza = ZasiegPolXY()
        PokazObszarNaMapie()
    End Sub
End Class
