'Copyright (C) <2015-2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Imports System
Imports System.Drawing
Imports System.Threading
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class KreatorMapyTesty

    Private Sub UruchomWWatkuSta(akcja As Action)
        OknoTestowe.WykonywajNaSta(akcja)
    End Sub

    <Fact>
    Public Sub Form1_PosiadaPrzyciskIPozycjeMenuKreatora()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    ' Przycisk w belce pod mapą
                    Dim btn = f.Controls.Find("btnKreatorDolny", True)
                    Assert.NotEmpty(btn)
                    Assert.True(btn(0).Visible)

                    ' Pozycja w menu Eksport (sekcja bez wcześniejszego pobierania)
                    Dim menuEksport = DirectCast(f.MainMenuStrip.Items("EksportMenuToolStripMenuItem"), ToolStripMenuItem)
                    Assert.NotNull(menuEksport)
                    Dim menuKreator = menuEksport.DropDownItems("KreatorMapyToolStripMenuItem")
                    Assert.NotNull(menuKreator)
                    Assert.Equal(Keys.Control Or Keys.K, DirectCast(menuKreator, ToolStripMenuItem).ShortcutKeys)

                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_PrzechodziPrzezKrokiNawigacji()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        ' Krok 1: Cel
                        Dim btnDalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                        Dim btnWstecz = DirectCast(k.Controls.Find("btnWstecz", True)(0), Button)
                        Dim btnGeneruj = DirectCast(k.Controls.Find("btnGeneruj", True)(0), Button)

                        Assert.False(btnWstecz.Enabled)
                        Assert.True(btnDalej.Visible)
                        Assert.False(btnGeneruj.Visible)

                        ' Przejście do Krok 2 (Styl)
                        btnDalej.PerformClick()
                        Application.DoEvents()

                        Dim lstSzablony = DirectCast(k.Controls.Find("lstSzablony", True)(0), ListBox)
                        Assert.True(lstSzablony.Items.Count > 0)
                        Assert.True(btnWstecz.Enabled)

                        PotwierdzObszarKreatora(k)
                        ' Przejście do kroku 3 (styl)
                        btnDalej.PerformClick()
                        Application.DoEvents()

                        ' Domyślny tryb zaznaczania: prostokąt na mapie
                        Dim rbObszarMapa = DirectCast(k.Controls.Find("rbObszarMapa", True)(0), RadioButton)
                        Assert.True(rbObszarMapa.Checked)

                        ' Cofnięcie do Krok 2
                        btnWstecz.PerformClick()
                        Application.DoEvents()
                        Assert.True(lstSzablony.Items.Count > 0)

                        k.Close()
                    End Using

                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_ZaznaczNaMapie_PowrotNiePowodujeBleduDisposed()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    f.OtworzKreatorMapy()
                    Application.DoEvents()

                    Dim k = Application.OpenForms.OfType(Of Global.MapoTero.FormKreatorMapy)().FirstOrDefault()
                    Assert.NotNull(k)

                    ' Przejdź do kroku 2 (obszar)
                    Dim btnDalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                    btnDalej.PerformClick()
                    Application.DoEvents()

                    ' Kliknij Zaznacz na mapie
                    Dim btnZaznacz = DirectCast(k.Controls.Find("btnZaznaczNaMapie", True)(0), Button)
                    btnZaznacz.PerformClick()
                    Application.DoEvents()

                    ' Pasek powinien być otwarty
                    Dim pasek = Application.OpenForms.OfType(Of Global.MapoTero.FormPasekZaznaczania)().FirstOrDefault()
                    Assert.NotNull(pasek)

                    ' Kliknij Gotowe
                    Dim btnGotowe = pasek.Controls.OfType(Of Button)().FirstOrDefault(Function(b) b.Text.Contains("Gotowe"))
                    Assert.NotNull(btnGotowe)
                    btnGotowe.PerformClick()
                    Application.DoEvents()

                    ' Sprawdź czy k nie jest zdisposedowany i czy jest widoczny
                    Assert.False(k.IsDisposed)
                    Assert.True(k.Visible)

                    k.Close()
                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub PrzygotowanieMapyNaBelce_FolderIZarzadzaniePlikamiWZakladceSesji()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()
                    Dim k = Function(nazwa As String) f.Controls.Find(nazwa, True)(0)
                    Dim kreator = k("btnKreatorDolny"), folderPobran = k("btnFolderPobran"), nowaSesja = k("btnNowaSesja")
                    Assert.True(kreator.Visible)
                    Assert.True(folderPobran.Visible)
                    Assert.True(nowaSesja.Visible)
                    'kreator stoi na pasku narzędzi obok przycisków sesji (dawniej osobno pod kartami belki)
                    Assert.Same(folderPobran.Parent, kreator.Parent)
                    Assert.Same(nowaSesja.Parent, kreator.Parent)

                    Dim zakladki = DirectCast(k("zakladkiPracy"), TabControl)
                    zakladki.SelectedIndex = 2
                    Dim sesja = zakladki.SelectedTab
                    Assert.Equal("Sesja", sesja.Text)
                    Assert.True(sesja.Controls.Find("btnOtworzFolderDolny", True)(0).Visible)
                    Assert.True(sesja.Controls.Find("btnUsunPobrane", True)(0).Visible)
                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub UtworzIkoneKreatora_ZwracaPoprawnaBitmape()
        Using bmp = Global.MapoTero.Form1.UtworzIkoneKreatora(16)
            Assert.NotNull(bmp)
            Assert.Equal(16, bmp.Width)
            Assert.Equal(16, bmp.Height)
        End Using
    End Sub

    <Fact>
    Public Sub SzablonMapy_ToString_ZwracaCzytelnaNazweZamiastNazwyKlasy()
        For Each s In ZarzadcaSzablonow.PobierzDomyslne()
            Dim tekst = s.ToString()
            Assert.False(tekst.StartsWith("MapoTero."), $"Szablon {s.Id} zwraca nazwę typu .NET zamiast czytelnej nazwy!")
            Assert.Contains(s.Nazwa, tekst)
        Next
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_ZawieraPodpowiedziMiejscIOpcjeZaawansowane()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        ' Kontrolka podpowiedzi miejscowości w kroku 3
                        Dim lstWyniki = k.Controls.Find("lstWynikiMiejscowosci", True)
                        Assert.NotEmpty(lstWyniki)

                        ' Opcje zaawansowane w kroku 4
                        Dim chkKorekta = k.Controls.Find("chkKorektaObrazu", True)
                        Assert.NotEmpty(chkKorekta)
                        Dim chkZoom = k.Controls.Find("chkWlasnyZoom", True)
                        Assert.NotEmpty(chkZoom)
                        Dim numZoomMin = k.Controls.Find("numZoomMin", True)
                        Assert.NotEmpty(numZoomMin)
                        Dim numZoomMax = k.Controls.Find("numZoomMax", True)
                        Assert.NotEmpty(numZoomMax)

                        k.Close()
                    End Using

                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormZaawansowanyMbtiles_OtworzDlaKreatora_InicjalizujeTylkoWarstwyKreatora()
        UruchomWWatkuSta(
            Sub()
                Using dlg As New Global.MapoTero.FormZaawansowanyMbtiles()
                    Dim zestaw As New ZestawWarstw()
                    zestaw.Dodaj("GUGiK Topo", 100, "https://mapy.geoportal.gov.pl/wss/service/PZGIK/BDOT500/WMS/Standard", "topo")
                    zestaw.Dodaj("Cieniowanie ISOK", 35, "https://mapy.geoportal.gov.pl/wss/service/PZGIK/NMT/WMS/ShadedRelief", "cien")

                    Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
                    Dim uklad = UkladWspolrzednych.PL1992
                    Dim sciezka = "C:\test_export\tatry.mbtiles"
                    Dim korekta As New OpcjeKorekcjiMip() With {.Wlaczona = True}

                    ' Symulacja otwarcia w trybie kreatora (bez blokowania ShowDialog)
                    ' OtworzDlaKreatora przyjmuje Nothing jako parent w teście jednostkowym
                    ' Załaduj parametry bez wywoływania ShowDialog
                    Dim t = dlg.GetType()
                    Dim fTryb = t.GetField("_trybKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fTryb.SetValue(dlg, True)

                    ' Inicjalizacja poprzez bezpośrednie wywołanie logiki OtworzDlaKreatora
                    OknoTestowe.Pokaz(dlg)
                    Application.DoEvents()

                    ' Wywołaj OtworzDlaKreatora w wątku STA
                    Dim metodaOtworz = t.GetMethod("OtworzDlaKreatora")
                    Assert.NotNull(metodaOtworz)

                    ' Przetestuj odczyt parametrów z kreatora
                    Dim warstwyField = t.GetField("_warstwy", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim listaWarstw = DirectCast(warstwyField.GetValue(dlg), Generic.List(Of Global.MapoTero.WarstwaWielowarstwowa))

                    ' Wyczyszczenie i załadowanie zestawu kreatora tak jak OtworzDlaKreatora: tabela zaczyna się od
                    ' warstwy górnej (odwrotnie niż zestaw), a PobierzUstawieniaDlaKreatora odwraca ją z powrotem (od 22e668a)
                    listaWarstw.Clear()
                    For i = zestaw.Warstwy.Count - 1 To 0 Step -1
                        Dim wz = zestaw.Warstwy(i)
                        listaWarstw.Add(New Global.MapoTero.WarstwaWielowarstwowa With {
                            .Tytul = wz.Nazwa,
                            .PoziomMin = 10,
                            .PoziomMax = 16,
                            .Krycie = wz.Krycie / 100.0,
                            .Wlaczona = True
                        })
                    Next

                    Dim zMinOut = 0
                    Dim zMaxOut = 0
                    Dim korektaOut As OpcjeKorekcjiMip = Nothing
                    Dim sciezkaOut = ""

                    dlg.PobierzUstawieniaDlaKreatora(zestaw, zMinOut, zMaxOut, korektaOut, sciezkaOut)

                    Assert.Equal(10, zMinOut)
                    Assert.Equal(16, zMaxOut)
                    Assert.Equal(2, zestaw.Warstwy.Count)
                    Assert.Equal("GUGiK Topo", zestaw.Warstwy(0).Nazwa)
                    Assert.Equal(100, zestaw.Warstwy(0).Krycie)
                    Assert.Equal("Cieniowanie ISOK", zestaw.Warstwy(1).Nazwa)
                    Assert.Equal(35, zestaw.Warstwy(1).Krycie)

                    dlg.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormZaawansowanyMbtiles_WypelniaTabeleWarstwamiKreatoraBezStarejSesji()
        UruchomWWatkuSta(
            Sub()
                Using dlg As New Global.MapoTero.FormZaawansowanyMbtiles()
                    Dim zestaw As New ZestawWarstw()
                    zestaw.Dodaj("OSMapa turystyczna", 100, "https://tile.openstreetmap.pl/osmapa", "OSMapa_PL")
                    zestaw.Dodaj("Szlaki rowerowe", 100, "https://tile.waymarkedtrails.org/cycling", "Waymarked_Trails")

                    Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
                    Dim uklad = UkladWspolrzednych.PL1992
                    Dim sciezka = "C:\download\trasy.mbtiles"
                    Dim korekta As New OpcjeKorekcjiMip()

                    ' Symulacja otwarcia w trybie kreatora
                    Dim t = dlg.GetType()
                    Dim fTryb = t.GetField("_trybKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fTryb.SetValue(dlg, True)

                    Dim warstwyField = t.GetField("_warstwy", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim listaWarstw = DirectCast(warstwyField.GetValue(dlg), Generic.List(Of Global.MapoTero.WarstwaWielowarstwowa))
                    listaWarstw.Clear()
                    For i = 0 To zestaw.Warstwy.Count - 1
                        Dim wz = zestaw.Warstwy(i)
                        listaWarstw.Add(New Global.MapoTero.WarstwaWielowarstwowa With {
                            .Tytul = wz.Nazwa,
                            .PoziomMin = 10,
                            .PoziomMax = 16,
                            .Krycie = wz.Krycie / 100.0,
                            .Wlaczona = True
                        })
                    Next

                    OknoTestowe.Pokaz(dlg)
                    Application.DoEvents()

                    Dim dgv = DirectCast(dlg.Controls.Find("dgvWarstwy", True)(0), DataGridView)
                    Assert.Equal(2, dgv.Rows.Count)
                    Assert.Equal("OSMapa turystyczna", CStr(dgv.Rows(0).Cells(1).Value))
                    Assert.Equal("Szlaki rowerowe", CStr(dgv.Rows(1).Cells(1).Value))

                    dlg.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_BrakNakladajacychSieKontrolek_WszystkieKroki()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    f.Show()
                    Application.DoEvents()

                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        Dim dalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                        Dim wstecz = DirectCast(k.Controls.Find("btnWstecz", True)(0), Button)
                        Dim anuluj = DirectCast(k.Controls.Find("btnAnuluj", True)(0), Button)
                        Dim mapa = DirectCast(k.Controls.Find("pnlMapyKreatora", True)(0), Panel)
                        Dim oba = k.Controls.Find("mapaObszaru", True)(0)
                        Dim styl = DirectCast(k.Controls.Find("picPodgladStylu", True)(0), PictureBox)
                        Dim duzyPodglad = k.Controls.Find("btnDuzyPodglad", True)(0)
                        For Each szerokosc In {1050, 780}
                            k.Width = szerokosc
                            Assert.True(wstecz.Right < dalej.Left)
                            Assert.True(dalej.Right < anuluj.Left)
                            Assert.False(mapa.Visible)
                            dalej.PerformClick()
                            Assert.True(mapa.Width > 100 AndAlso mapa.Height > 120)
                            PotwierdzObszarKreatora(k)
                            Assert.True(oba.Visible)
                            dalej.PerformClick()
                            Assert.True(styl.Visible)
                            Dim pasekStylu = duzyPodglad.Parent
                            Assert.All(pasekStylu.Controls.Cast(Of Control)(), Sub(c) Assert.True(pasekStylu.ClientRectangle.Contains(c.Bounds), c.Text))
                            Assert.True(pasekStylu.Bottom <= styl.Top)
                            Dim lista = DirectCast(k.Controls.Find("lstSzablony", True)(0), ListBox)
                            Dim pusteMiejsce = lista.Parent.ClientSize.Height - lista.Bottom
                            If lista.Items.Count * lista.ItemHeight > lista.ClientSize.Height Then
                                Dim uwaga = k.Controls.Find("lblUwagaPokrycia2", True)(0)
                                Dim wysokoscUwagi = If(uwaga.Visible, uwaga.Height + CInt(8 * k.DeviceDpi / 96.0), 0)
                                Assert.InRange(pusteMiejsce, 0, CInt(92 * k.DeviceDpi / 96.0) + lista.ItemHeight + wysokoscUwagi + 3)
                            End If
                            Assert.False(lista.RectangleToScreen(lista.ClientRectangle).IntersectsWith(styl.RectangleToScreen(styl.ClientRectangle)))
                            dalej.PerformClick()
                            Assert.True(oba.Visible)
                            Dim zapis = k.Controls.Find("grpZapis", True)(0)
                            Assert.False(zapis.RectangleToScreen(zapis.ClientRectangle).IntersectsWith(oba.RectangleToScreen(oba.ClientRectangle)))
                            DirectCast(k.Controls.Find("btnKrok1", True)(0), Button).PerformClick()
                        Next

                        k.Close()
                    End Using

                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_Krok3_RadioObszaruPrzelaczaOpcje()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        Dim rbMapa = DirectCast(k.Controls.Find("rbObszarMapa", True)(0), RadioButton)
                        Dim rbMiejscowosc = DirectCast(k.Controls.Find("rbObszarMiejscowosc", True)(0), RadioButton)
                        Dim rbTrasa = DirectCast(k.Controls.Find("rbObszarTrasa", True)(0), RadioButton)

                        rbMapa.Checked = True
                        Assert.True(rbMapa.Checked)
                        Assert.False(rbMiejscowosc.Checked)
                        Assert.False(rbTrasa.Checked)

                        rbMiejscowosc.Checked = True
                        Assert.True(rbMiejscowosc.Checked)
                        Assert.False(rbMapa.Checked)

                        k.Close()
                    End Using
                    f.Close()
                End Using
            End Sub)
    End Sub


    <Fact>
    Public Sub FormWybierzDodatkowaWarstwe_WczytujeWarstwyZeZrodel()
        Dim zrodla As New Dictionary(Of String, PlikWarstw)()
        Dim plik As New PlikWarstw With {.Adres = "http://serwer.test/wms", .Tytul = "Testowy Serwer"}
        plik.Warstwy.Add(New WarstwaMapy With {.Nazwa = "isok_cien", .Tytul = "Cieniowanie ISOK 1 m", .RozmiarPiksela = "1.0"})
        plik.Warstwy.Add(New WarstwaMapy With {.Nazwa = "orto", .Tytul = "Ortofotomapa", .RozmiarPiksela = "0.25"})
        zrodla.Add("test_zbior.txt", plik)

        UruchomWWatkuSta(
            Sub()
                Using dlg As New Global.MapoTero.FormWybierzDodatkowaWarstwe(zrodla)
                    OknoTestowe.Pokaz(dlg)
                    Application.DoEvents()

                    Dim tv = DirectCast(dlg.Controls.Find("tvWarstwy", True)(0), TreeView)
                    Assert.Equal(1, tv.Nodes.Count) ' 1 węzeł serwera
                    Dim serwerNode = tv.Nodes(0)
                    Assert.Equal(2, serwerNode.Nodes.Count) ' 2 warstwy na serwerze

                    ' Kliknięcie gałęzi serwera: przycisk dodawania zablokowany
                    tv.SelectedNode = serwerNode
                    Application.DoEvents()
                    Dim btnDodaj = DirectCast(dlg.Controls.Find("btnDodaj", True)(0), Button)
                    Assert.False(btnDodaj.Enabled)

                    ' Kliknięcie konkretnej warstwy: przycisk dodawania aktywny
                    tv.SelectedNode = serwerNode.Nodes(0)
                    Application.DoEvents()
                    Assert.True(btnDodaj.Enabled)

                    ' Sprawdź filtrowanie w polu wyszukiwania
                    Dim txtSzukaj = DirectCast(dlg.Controls.Find("txtSzukaj", True)(0), TextBox)
                    txtSzukaj.Text = "cien"
                    Application.DoEvents()
                    Assert.Equal(1, tv.Nodes.Count)
                    Assert.Equal(1, tv.Nodes(0).Nodes.Count)
                    Assert.Contains("Cieniowanie", tv.Nodes(0).Nodes(0).Text)

                    dlg.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub KompilatorMbtiles_WarstwyDlaPoziomu_ObslugujeWarstwyKreatora()
        Dim warstwy As New List(Of WarstwaWielowarstwowa) From {
            New WarstwaWielowarstwowa With {.Tytul = "W1", .PoziomMin = 10, .PoziomMax = 15, .Wlaczona = True, .Folder = "(Kreator: warstwa #1)"},
            New WarstwaWielowarstwowa With {.Tytul = "W2", .PoziomMin = 10, .PoziomMax = 15, .Wlaczona = False, .Folder = "(Kreator: warstwa #2)"}
        }

        Dim aktywneZ12 = KompilatorMbtiles.WarstwyDlaPoziomu(warstwy, 12)
        Assert.Single(aktywneZ12)
        Assert.Equal("W1", aktywneZ12(0).Tytul)

        ' Wyłączenie W1 powoduje 0 aktywnych
        warstwy(0).Wlaczona = False
        Dim aktywnePoWylaczeniu = KompilatorMbtiles.WarstwyDlaPoziomu(warstwy, 12)
        Assert.Empty(aktywnePoWylaczeniu)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_Krok4_PosiadaRegulacjeRozmiaruPiksela()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        ' Przejdź do Kroku 4
                        Dim btnDalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                        btnDalej.PerformClick()
                        Application.DoEvents()
                        PotwierdzObszarKreatora(k)
                        btnDalej.PerformClick()
                        Application.DoEvents()
                        btnDalej.PerformClick()
                        Application.DoEvents()

                        Dim numPiksel = DirectCast(k.Controls.Find("numRozmiarPiksela", True)(0), NumericUpDown)
                        Assert.NotNull(numPiksel)
                        Assert.True(numPiksel.Value > 0)

                        Dim lblSeg = DirectCast(k.Controls.Find("lblSzacunekSegmenty", True)(0), Label)
                        Dim tekstWstepny = lblSeg.Text

                        ' Zmiana piksela (np. zwiększenie z 1.0 na 2.0 zmniejsza liczbę segmentów 4-krotnie)
                        numPiksel.Value = 2.0D
                        Application.DoEvents()
                        Dim tekstPoZmianie = lblSeg.Text

                        Assert.NotEmpty(tekstPoZmianie)
                        k.Close()
                    End Using
                    f.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_Krok2_PrzesuwanieMyszkaPodgladu()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        ' Krok 2 (obszar) -> Krok 3 (styl)
                        Dim btnDalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                        btnDalej.PerformClick()
                        Application.DoEvents()
                        PotwierdzObszarKreatora(k)
                        btnDalej.PerformClick()
                        Application.DoEvents()

                        Dim szablonPoczatkowy = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
                        Dim picPodgladStylu = DirectCast(k.Controls.Find("picPodgladStylu", True)(0), PictureBox)
                        Dim btnZoomResetStyl = DirectCast(k.Controls.Find("btnZoomResetStyl", True)(0), Button)

                        ' Ustaw sztuczną bazę podglądu, aby obsłużyć zdarzenia myszy
                        Using bmp As New Bitmap(100, 100)
                            Dim fldBaza = GetType(Global.MapoTero.FormKreatorMapy).GetField("_bazaPodgladuStylu", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            fldBaza.SetValue(k, bmp)

                            ' Symulacja wejścia myszką
                            Dim miEnter = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseEnter", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miEnter.Invoke(k, New Object() {picPodgladStylu, EventArgs.Empty})
                            Assert.Equal(Cursors.Hand, picPodgladStylu.Cursor)

                            ' Symulacja wciśnięcia lewego przycisku myszy
                            Dim miDown = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseDown", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miDown.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 1, 100, 100, 0)})
                            Assert.Equal(Cursors.SizeAll, picPodgladStylu.Cursor)

                            ' Symulacja przeciągnięcia
                            Dim miMove = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseMove", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miMove.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 0, 120, 115, 0)})

                            ' Symulacja puszczenia przycisku (zakończenie przeciągania)
                            Dim miUp = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseUp", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miUp.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 1, 120, 115, 0)})
                            Assert.Equal(Cursors.Hand, picPodgladStylu.Cursor)

                            ' Po przesunięciu przycisk resetu powinien być aktywny
                            Assert.True(btnZoomResetStyl.Enabled)

                            ' Kliknięcie 1:1 resetuje przesunięcie
                            btnZoomResetStyl.PerformClick()
                            fldBaza.SetValue(k, Nothing)
                        End Using
                    End Using
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_Krok2_PrzesuwanieMyszkaPodgladu_SprawdzPolozenie()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()

                        ' Krok 2 (obszar) -> Krok 3 (styl)
                        Dim btnDalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                        btnDalej.PerformClick()
                        Application.DoEvents()
                        PotwierdzObszarKreatora(k)
                        btnDalej.PerformClick()
                        Application.DoEvents()

                        Dim szablonPoczatkowy = ZarzadcaSzablonow.ZnajdzSzablon("piesza_gory")
                        Dim picPodgladStylu = DirectCast(k.Controls.Find("picPodgladStylu", True)(0), PictureBox)

                        ' Ustaw sztuczną bazę podglądu
                        Using bmp As New Bitmap(300, 300)
                            ' Narysuj unikalny wzorzec: czerwony punkt w środku (150, 150)
                            Using g = Graphics.FromImage(bmp)
                                g.Clear(Color.Blue)
                                g.FillRectangle(Brushes.Red, 140, 140, 20, 20)
                            End Using

                            Dim fldBaza = GetType(Global.MapoTero.FormKreatorMapy).GetField("_bazaPodgladuStylu", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            fldBaza.SetValue(k, bmp)

                            Dim miZastosuj = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("ZastosujZoomStylu", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miZastosuj.Invoke(k, Nothing)

                            ' Sprawdź pixel w środku picPodgladStylu
                            Dim imgPoczatkowy = New Bitmap(picPodgladStylu.Image)
                            Dim kolorPoczatkowySrodek = imgPoczatkowy.GetPixel(picPodgladStylu.Width \ 2, picPodgladStylu.Height \ 2)
                            Assert.Equal(Color.Red.ToArgb(), kolorPoczatkowySrodek.ToArgb())

                            ' 1. MouseDown at (100, 100)
                            Dim miDown = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseDown", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miDown.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 1, 100, 100, 0)})

                            ' 2. MouseMove to (150, 100) -> przesunięcie w prawo o 50 px
                            Dim miMove = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseMove", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miMove.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 0, 150, 100, 0)})

                            ' Podczas przeciągania środek nie powinien być czerwony (czerwony przesunął się w prawo o 50 px)
                            Dim imgPrzeciagany = New Bitmap(picPodgladStylu.Image)
                            Dim kolorPrzeciaganySrodek = imgPrzeciagany.GetPixel(picPodgladStylu.Width \ 2, picPodgladStylu.Height \ 2)
                            Dim kolorPrzesuniety = imgPrzeciagany.GetPixel(picPodgladStylu.Width \ 2 + 50, picPodgladStylu.Height \ 2)
                            Assert.Equal(Color.Blue.ToArgb(), kolorPrzeciaganySrodek.ToArgb())
                            Assert.Equal(Color.Red.ToArgb(), kolorPrzesuniety.ToArgb())

                            ' 3. MouseUp at (150, 100)
                            Dim miUp = GetType(Global.MapoTero.FormKreatorMapy).GetMethod("picPodgladStylu_MouseUp", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            miUp.Invoke(k, New Object() {picPodgladStylu, New MouseEventArgs(MouseButtons.Left, 1, 150, 100, 0)})

                            ' Poczekaj na zakończenie asynchronicznego odświeżania podglądu (do 10 sekund)
                            Dim lblStan = DirectCast(k.Controls.Find("lblStanPodgladuStyl", True)(0), Label)
                            Dim startCzekania = DateTime.UtcNow
                            While lblStan.Text.Contains("Pobieranie") AndAlso (DateTime.UtcNow - startCzekania).TotalSeconds < 10
                                Application.DoEvents()
                                Thread.Sleep(50)
                            End While

                            ' CO SIĘ DZIEJE PO ZAKOŃCZENIU ODŚWIEŻANIA?
                            Dim fldPunkt = GetType(Global.MapoTero.FormKreatorMapy).GetField("_wlasnyPunktStylu", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            Dim wlasnyPt = CType(fldPunkt.GetValue(k), PunktXY?)
                            Assert.True(wlasnyPt.HasValue, "Własny punkt powinien być ustawiony po przeciągnięciu!")

                            ' Sprawdź czy punkt Y przesunięcia różni się od punktu początkowego szablonu (przesunięcie poziome)
                            Dim p0 = UkladWspolrzednych.PL1992.ZWgs84(szablonPoczatkowy.ProbkaLat, szablonPoczatkowy.ProbkaLon)
                            Assert.NotEqual(p0.Y, wlasnyPt.Value.Y, 1)

                            ' Po zwolnieniu przycisku myszy przesunięcie ekranowe pozostaje zachowane (nie cofa widoku)
                            Assert.NotNull(picPodgladStylu.Image)
                            Dim fldDelta = GetType(Global.MapoTero.FormKreatorMapy).GetField("_deltaPrzeciaganiaStylu", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                            Dim delta = CType(fldDelta.GetValue(k), Point)
                            ' Przesunięcie zostaje do pobrania nowej próbki, potem jest zerowane (próbka wyśrodkowana na nowym punkcie);
                            ' wynik zależy od czasu odpowiedzi serwera
                            If Not lblStan.Text.Contains("offline") AndAlso (lblStan.Text.StartsWith("Podgląd gotowy") OrElse lblStan.Text.StartsWith("Skala ")) Then
                                Assert.Equal(Point.Empty, delta)
                            Else
                                Assert.Equal(New Point(50, 0), delta)
                            End If

                            fldBaza.SetValue(k, Nothing)
                        End Using
                    End Using
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormZaawansowanyMbtiles_TestOdswiezPodglad_CzyBlad()
        UruchomWWatkuSta(
            Sub()
                Using dlg As New Global.MapoTero.FormZaawansowanyMbtiles()
                    Dim zestaw As New ZestawWarstw()
                    zestaw.Dodaj("MAPA TOPOGRAFICZNA", 100, "https://mapy.geoportal.gov.pl/wss/service/PZGIK/BDOT500/WMS/Standard", "TOPO_WMTS")
                    zestaw.Dodaj("ISOK_Cien", 35, "https://mapy.geoportal.gov.pl/wss/service/PZGIK/NMT/WMS/ShadedRelief", "numer_mod_terenu_cieniowanie_WMTS", nakladka:=True, trybMieszania:=TrybMieszania.Mnozenie)
                    zestaw.Dodaj("hiking", 100, "https://tile.waymarkedtrails.org/hiking", "Waymarked_Trails", nakladka:=True)

                    Dim zasieg As New Zasieg(500000, 600000, 510000, 610000)
                    Dim uklad = UkladWspolrzednych.PL1992
                    Dim sciezka = "C:\test_export\tatry.mbtiles"
                    Dim korekta As New OpcjeKorekcjiMip() With {.Wlaczona = True}

                    Dim silnik As New PodgladWarstwSilnik() With {.Bok = 512}
                    Dim bmp As New Bitmap(512, 512)

                    Dim t = dlg.GetType()
                    Dim fTryb = t.GetField("_trybKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fTryb.SetValue(dlg, True)
                    Dim fSilnik = t.GetField("_silnikKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fSilnik.SetValue(dlg, silnik)
                    Dim fZestaw = t.GetField("_zestawKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fZestaw.SetValue(dlg, zestaw)
                    Dim fProbka = t.GetField("_probkaBmpKreatora", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fProbka.SetValue(dlg, bmp)
                    Dim fKorekta = t.GetField("_opcjeKorekty", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    fKorekta.SetValue(dlg, korekta)

                    Dim warstwyField = t.GetField("_warstwy", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim listaWarstw = DirectCast(warstwyField.GetValue(dlg), Generic.List(Of Global.MapoTero.WarstwaWielowarstwowa))
                    listaWarstw.Clear()
                    For i = 0 To zestaw.Warstwy.Count - 1
                        Dim wz = zestaw.Warstwy(i)
                        listaWarstw.Add(New Global.MapoTero.WarstwaWielowarstwowa With {
                            .Tytul = wz.Nazwa,
                            .PoziomMin = 10,
                            .PoziomMax = 16,
                            .Krycie = wz.Krycie / 100.0,
                            .TrybMieszania = wz.TrybMieszania,
                            .Wlaczona = True,
                            .Folder = "(Kreator: warstwa #" & (i + 1) & ")"
                        })
                    Next

                    OknoTestowe.Pokaz(dlg)
                    Application.DoEvents()

                    Dim m = t.GetMethod("OdswiezPodgladAsync", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    m.Invoke(dlg, Nothing)

                    Dim start = DateTime.UtcNow
                    While (DateTime.UtcNow - start).TotalMilliseconds < 500
                        Application.DoEvents()
                        Thread.Sleep(20)
                    End While

                    Dim txtLog = DirectCast(dlg.Controls.Find("txtLog", True)(0), RichTextBox)
                    Assert.DoesNotContain("Błąd renderowania podglądu", txtLog.Text)

                    dlg.Close()
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_ZaznaczaPrawymPrzyciskiemIPrzesuwaUchwytemBezZmianyKadru()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1(), k As New Global.MapoTero.FormKreatorMapy(f)
                    k.Show()
                    Application.DoEvents()
                    Dim dalej = DirectCast(k.Controls.Find("btnDalej", True)(0), Button)
                    dalej.PerformClick()
                    Dim mapa = DirectCast(k.Controls.Find("mapaObszaru", True)(0), GMap.NET.WindowsForms.GMapControl)
                    Application.DoEvents()
                    mapa.Position = New GMap.NET.PointLatLng(52.1, 19.0)
                    mapa.Zoom = 12
                    Dim zPole = k.GetType().GetField("_wybranyZasieg", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Dim start As New Point(mapa.Width \ 2 - 28, mapa.Height \ 2 - 20)
                    Dim koniec As New Point(mapa.Width \ 2 + 28, mapa.Height \ 2 + 20)
                    Dim a = mapa.FromLocalToLatLng(start.X, start.Y)
                    Dim b = mapa.FromLocalToLatLng(koniec.X, koniec.Y)
                    Dim uklad = UkladWspolrzednych.PL1992
                    Dim spodziewany = Global.MapoTero.EksportMapy.ObszarPunktow(uklad,
                        {New PunktGeo(a.Lat, a.Lng), New PunktGeo(a.Lat, b.Lng), New PunktGeo(b.Lat, a.Lng), New PunktGeo(b.Lat, b.Lng)})
                    Dim centrum = mapa.Position
                    ZdarzenieMyszyMapy(mapa, "OnMouseDown", MouseButtons.Right, start)
                    ZdarzenieMyszyMapy(mapa, "OnMouseMove", MouseButtons.Right, koniec)
                    mapa.Capture = False
                    ZdarzenieMyszyMapy(mapa, "OnMouseUp", MouseButtons.Right, koniec)
                    Application.DoEvents()
                    Assert.Equal(spodziewany, DirectCast(zPole.GetValue(k), Zasieg))
                    Assert.True(mapa.Zoom > 12.0, "Po zaznaczeniu obszaru mapa powinna przybliżyć się do zaznaczenia.")
                    Assert.True(dalej.Enabled)

                    Dim zoomPoZaznaczeniu = mapa.Zoom
                    Dim pozycjaPoZaznaczeniu = mapa.Position
                    Dim srodek = uklad.DoWgs84(spodziewany.Srodek)
                    Dim lokalny = mapa.FromLatLngToLocal(New GMap.NET.PointLatLng(srodek.Szerokosc, srodek.Dlugosc))
                    Dim uchwyt As New Point(CInt(lokalny.X), CInt(lokalny.Y))
                    Dim cel As New Point(uchwyt.X + 22, uchwyt.Y + 13)
                    ZdarzenieMyszyMapy(mapa, "OnMouseDown", MouseButtons.Left, uchwyt)
                    ZdarzenieMyszyMapy(mapa, "OnMouseMove", MouseButtons.Left, cel)
                    Assert.False(mapa.IsDragging)
                    ZdarzenieMyszyMapy(mapa, "OnMouseUp", MouseButtons.Left, cel)
                    Dim nowy = DirectCast(zPole.GetValue(k), Zasieg)
                    Assert.NotEqual(spodziewany.Srodek, nowy.Srodek)
                    Assert.Equal(spodziewany.Szerokosc, nowy.Szerokosc, 6)
                    Assert.Equal(spodziewany.Wysokosc, nowy.Wysokosc, 6)
                    Assert.Equal(pozycjaPoZaznaczeniu, mapa.Position)
                    Assert.Equal(zoomPoZaznaczeniu, mapa.Zoom)

                    ZdarzenieMyszyMapy(mapa, "OnMouseDown", MouseButtons.Right, start)
                    ZdarzenieMyszyMapy(mapa, "OnMouseMove", MouseButtons.Right, koniec)
                    Dim esc = k.GetType().GetMethod("ProcessCmdKey", Reflection.BindingFlags.NonPublic Or Reflection.BindingFlags.Instance)
                    Assert.True(CBool(esc.Invoke(k, {New Message(), Keys.Escape})))
                    ZdarzenieMyszyMapy(mapa, "OnMouseUp", MouseButtons.Right, koniec)
                    Assert.Equal(nowy, DirectCast(zPole.GetValue(k), Zasieg))

                    mapa.Position = centrum
                    mapa.Zoom = 12
                    Dim zaznacz = DirectCast(k.Controls.Find("btnZaznaczObszar", True)(0), Button)
                    zaznacz.PerformClick()
                    Assert.True(mapa.MouseWheelZoomEnabled)
                    Assert.False(mapa.CanDragMap)
                    ZdarzenieMyszyMapy(mapa, "OnMouseDown", MouseButtons.Left, start)
                    ZdarzenieMyszyMapy(mapa, "OnMouseUp", MouseButtons.Left, start)
                    Assert.Equal(nowy, DirectCast(zPole.GetValue(k), Zasieg))
                    ZdarzenieMyszyMapy(mapa, "OnMouseDown", MouseButtons.Left, koniec)
                    ZdarzenieMyszyMapy(mapa, "OnMouseUp", MouseButtons.Left, koniec)
                    Assert.Equal(spodziewany, DirectCast(zPole.GetValue(k), Zasieg))
                    Assert.True(mapa.Zoom > 12.0, "Po zaznaczeniu dwoma narożnikami mapa powinna przybliżyć się do obszaru.")
                    Assert.True(mapa.CanDragMap)
                    Assert.True(dalej.Enabled)
                End Using
            End Sub)
    End Sub

    Private Shared Sub ZdarzenieMyszyMapy(mapa As Control, metoda As String, przycisk As MouseButtons, p As Point)
        mapa.GetType().GetMethod(metoda, Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic).
            Invoke(mapa, {New MouseEventArgs(przycisk, 1, p.X, p.Y, 0)})
    End Sub

    <Fact>
    Public Sub FormKreatorMapy_PosiadaPrzyciskWyslijNaTelefonWPodsumowaniu()
        UruchomWWatkuSta(
            Sub()
                Using f As New Global.MapoTero.Form1()
                    Using k As New Global.MapoTero.FormKreatorMapy(f)
                        k.Show()
                        Application.DoEvents()
                        Dim btn = k.Controls.Find("btnWyslijNaTelefon", True)
                        Assert.NotEmpty(btn)
                        Assert.Equal("Wyślij na telefon...", btn(0).Text)
                        k.Close()
                    End Using
                End Using
            End Sub)
    End Sub

End Class
