Imports System.IO
Imports System.Text
Imports System.Text.Json
Imports GMap.NET
Imports MapoTero.Core

Partial Public Class Form1

    Private NotInheritable Class WpisMojejGeometrii
        Public Property Nazwa As String = ""
        Public Property GeometriaJson As String = ""
    End Class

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
        Dim plik = Program.SciezkaPlikuStanu("moje_obszary.json")
        Dim plikGeom = Program.SciezkaPlikuStanu("moje_geometrie.json")
        Dim obszary As List(Of ZapisanyObszar)
        Dim geometrie As List(Of WpisMojejGeometrii)
        Try
            obszary = MojeObszary.Wczytaj(plik)
        Catch ex As Exception
            menu.DropDownItems.Add("Błąd odczytu zapisanych obszarów", Nothing,
                                   Sub() MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary"))
            Return
        End Try
        Try
            geometrie = WczytajMojeGeometrie(plikGeom)
        Catch ex As Exception
            geometrie = New List(Of WpisMojejGeometrii)()
            menu.DropDownItems.Add("Błąd odczytu zapisanych obrysów", Nothing,
                                   Sub() MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary"))
        End Try
        Dim biezacy = BiezacyObszarPobierania()
        Dim zapisz As New ToolStripMenuItem("Zapisz bieżący zasięg…", Nothing, Sub() ZapiszMojObszarLubGeometrie(plik, obszary, plikGeom, geometrie, biezacy))
        zapisz.Enabled = ZasiegPolXY().Poprawny OrElse (biezacy IsNot Nothing AndAlso biezacy.Poprawny)
        menu.DropDownItems.Add(zapisz)
        If obszary.Count = 0 AndAlso geometrie.Count = 0 Then Return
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
        For Each geom In geometrie.OrderBy(Function(g) g.Nazwa, StringComparer.CurrentCultureIgnoreCase)
            Dim etykieta = (geom.Nazwa & " (obrys)").Replace("&", "&&")
            menu.DropDownItems.Add(etykieta, Nothing, Sub() PrzywrocMojaGeometrie(geom))
            usun.DropDownItems.Add(etykieta, Nothing,
                Sub()
                    If MessageBox.Show(Me, "Usunąć zapisany obszar " & geom.Nazwa & "?", "Moje obszary",
                                       MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
                    geometrie.Remove(geom)
                    ZapiszMojeGeometrie(plikGeom, geometrie)
                End Sub)
        Next
    End Sub

    Private Sub ZapiszMojObszarLubGeometrie(plik As String, obszary As List(Of ZapisanyObszar),
                                             plikGeom As String, geometrie As List(Of WpisMojejGeometrii),
                                             biezacy As ObszarPobierania)
        If biezacy IsNot Nothing AndAlso
           (biezacy.Rodzaj = RodzajObszaruPobierania.Poligon OrElse
            biezacy.Rodzaj = RodzajObszaruPobierania.Kolo OrElse
            biezacy.Rodzaj = RodzajObszaruPobierania.Punkty) Then
            Dim nazwa = If(StylOkien.ZapytajOTekst(Me, "Moje obszary", "Nazwa zapisywanego obszaru (obrysu):", biezacy.Nazwa), "")
            If nazwa.Length = 0 Then Return
            Dim stary = geometrie.Find(Function(g) String.Equals(g.Nazwa, nazwa, StringComparison.CurrentCultureIgnoreCase))
            If stary IsNot Nothing Then
                If MessageBox.Show(Me, "Zastąpić obszar " & stary.Nazwa & "?", "Moje obszary",
                                   MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
                geometrie.Remove(stary)
            End If
            geometrie.Add(New WpisMojejGeometrii With {.Nazwa = nazwa, .GeometriaJson = GeometriaSesji.DoJson(biezacy)})
            ZapiszMojeGeometrie(plikGeom, geometrie)
            Return
        End If
        ZapiszMojObszar(plik, obszary)
    End Sub

    Private Shared Function WczytajMojeGeometrie(plik As String) As List(Of WpisMojejGeometrii)
        If Not File.Exists(plik) Then Return New List(Of WpisMojejGeometrii)()
        Dim tekst = File.ReadAllText(plik, Encoding.UTF8)
        If String.IsNullOrWhiteSpace(tekst) Then Return New List(Of WpisMojejGeometrii)()
        Return If(JsonSerializer.Deserialize(Of List(Of WpisMojejGeometrii))(tekst), New List(Of WpisMojejGeometrii)())
    End Function

    Private Sub ZapiszMojeGeometrie(plik As String, geometrie As List(Of WpisMojejGeometrii))
        Try
            Dim json = JsonSerializer.Serialize(geometrie, New JsonSerializerOptions With {.WriteIndented = True})
            ZapisAtomowy.Tekst(plik, json, New UTF8Encoding(encoderShouldEmitUTF8Identifier:=False))
        Catch ex As Exception
            MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub PrzywrocMojaGeometrie(wpis As WpisMojejGeometrii)
        If PobieranieTrwa("Wczytywanie obszaru") Then Return
        Try
            Dim obszar = GeometriaSesji.ZJson(wpis.GeometriaJson)
            ZakonczWyborNaroznikow()
            ZastosujObszarPobierania(obszar)
        Catch ex As Exception
            MessageBox.Show(Me, OpisBledu.Z(ex), "Moje obszary", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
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
        _aktywnyObszarGeometryczny = Nothing
        _zasiegObszaruGeometrycznego = New Zasieg()
        _poligonObszaru = Nothing
        _zasiegPoligonu = New Zasieg()
        mapa.SelectedArea = RectLatLng.Empty
        UstawPolaZasiegu(z)
        _zasiegZaznaczonyMysza = ZasiegPolXY()
        PokazObszarNaMapie()
    End Sub
End Class
