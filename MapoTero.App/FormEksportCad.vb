'Copyright (C) <2015>  pajakt

'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

'This program is distributed in the hope that it will be useful,
'but WITHOUT ANY WARRANTY; without even the implied warranty of
'MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
'GNU General Public License for more details.

'You should have received a copy of the GNU General Public License
'along with this program.  If not, see <http://www.gnu.org/licenses/>.

Imports System.IO
Imports System.Text
Imports System.Threading.Tasks
Imports MapoTero.Core

''' <summary>
''' Eksport mapy sesji do programów CAD: rysunek DXF z odnośnikami do rastrów na właściwych współrzędnych
''' (segmenty albo scalony arkusz), obrysem, siatką i numerami segmentów oraz skrypt SCR wstawiający mapę
''' do rysunku otwartego w AutoCAD, AutoCAD LT, BricsCAD lub ZWCAD.
''' </summary>
Public Class FormEksportCad

    Private _folder As String = ""
    Private _konfiguracja As KonfiguracjaSesji
    Private _maTrase As Boolean
    ''' <summary>Plik rysunku wybrany przez użytkownika (pusty - nazwa domyślna w folderze sesji).</summary>
    Private _plik As String = ""

    ''' <summary>Folder ostatnio zapisanych plików (przycisk "otwórz folder").</summary>
    Private _folderWyniku As String = ""
    Private _potwierdzoneNadpisanie As String = ""

    ''' <summary>Folder sesji zamiast bieżącej sesji okna głównego (np. otwarcie z okna Eksport mapy).</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property FolderPoczatkowy As String = ""

    ''' <summary>Ścieżka scalonego arkusza do wstępnego zaznaczenia w trybie „Scalony arkusz”.</summary>
    <ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property ArkuszPoczatkowy As String = ""

    Private Sub FormEksportCad_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        StylOkien.StylDialogu(Me, btnEksportuj)
        PomocProgramu.DodajPrzyciskPomocy(Me, TematPomocy.EksportCad, 12, 557)
        'opcje zapamiętane z poprzedniego eksportu (lastsettings.txt)
        chkObrys.Checked = Ustawienia.CadObrys
        chkSiatka.Checked = Ustawienia.CadSiatka
        chkNumery.Checked = Ustawienia.CadNumery
        chkTrasa.Checked = Ustawienia.CadTrasa
        chkOpis.Checked = Ustawienia.CadOpis
        chkDxf.Checked = Ustawienia.CadDxf
        chkSciezkiWzgledne.Checked = Ustawienia.CadSciezkiWzgledne
        chkScr.Checked = Ustawienia.CadScr
        chkLsp.Checked = Ustawienia.CadLsp
        Dim uwagaFolderu As String = ""
        If FolderPoczatkowy <> "" AndAlso Directory.Exists(FolderPoczatkowy) Then
            _folder = If(FolderPoczatkowy.EndsWith("\"), FolderPoczatkowy, FolderPoczatkowy & "\")
        Else
            _folder = FolderSesjiDlaNarzedzia(Form1.FolderSesji, uwagaFolderu)
        End If
        WczytajSesje(uwagaFolderu)
        If ArkuszPoczatkowy <> "" AndAlso File.Exists(ArkuszPoczatkowy) AndAlso _konfiguracja IsNot Nothing Then
            rbArkusz.Checked = True
            WybierzArkusz(ArkuszPoczatkowy)
        End If
    End Sub

    Private Sub FormEksportCad_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        'zapisywane w lastsettings.txt przy zamknięciu programu
        Ustawienia.CadObrys = chkObrys.Checked
        Ustawienia.CadSiatka = chkSiatka.Checked
        Ustawienia.CadNumery = chkNumery.Checked
        Ustawienia.CadTrasa = chkTrasa.Checked
        Ustawienia.CadOpis = chkOpis.Checked
        Ustawienia.CadDxf = chkDxf.Checked
        Ustawienia.CadSciezkiWzgledne = chkSciezkiWzgledne.Checked
        Ustawienia.CadScr = chkScr.Checked
        Ustawienia.CadLsp = chkLsp.Checked
    End Sub

    Private Sub btnOtworzFolder_Click(sender As Object, e As EventArgs) Handles btnOtworzFolder.Click
        If _folderWyniku <> "" AndAlso Directory.Exists(_folderWyniku) Then OtworzFolder(_folderWyniku)
    End Sub

    Private Sub Komunikat(tekst As String, kolor As Color)
        txtKomunikaty.ForeColor = kolor
        txtKomunikaty.Text = tekst
    End Sub

    ''' <summary>Parametry sesji z conf.txt i opis segmentów.</summary>
    Private Sub WczytajSesje(Optional uwagaFolderu As String = "")
        txtFolder.PokazSciezke(_folder, ToolTip1)
        lblFolder.Text = "Folder sesji"
        ToolTip1.SetToolTip(lblFolder, "")
        lblFolder.ForeColor = SystemColors.ControlText
        lblInfo.Text = ""
        _konfiguracja = Nothing
        _plik = ""
        txtArkusz.PokazSciezke("", ToolTip1)
        _folderWyniku = ""
        btnOtworzFolder.Enabled = False
        Dim plik As String = _folder & "conf.txt"
        If Not File.Exists(plik) Then
            Komunikat("W tym folderze nie ma zapisanej sesji MapoTero. Wskaż folder pobranej mapy.", StylOkien.BladTekst)
            UstawWidok()
            Exit Sub
        End If
        Try
            _konfiguracja = KonfiguracjaSesji.Wczytaj(plik, KodowanieSystemowe())
        Catch ex As Exception
            Komunikat("Nie udało się odczytać pliku conf.txt: " & OpisBledu.Z(ex), StylOkien.BladTekst)
            UstawWidok()
            Exit Sub
        End Try
        Dim s = _konfiguracja.SiatkaSesji()
        If Not s.Poprawna Then
            _konfiguracja = Nothing
            Komunikat("Plik conf.txt zawiera niepoprawne parametry segmentów.", StylOkien.BladTekst)
            UstawWidok()
            Exit Sub
        End If
        Dim uklad = UkladWspolrzednych.ZKodu(_konfiguracja.UkladEpsg)
        If uwagaFolderu <> "" Then
            lblFolder.Text = uwagaFolderu
            lblFolder.ForeColor = StylOkien.OstrzezenieTekst
            ToolTip1.SetToolTip(lblFolder, uwagaFolderu)
        End If
        Dim istniejace As Integer = _konfiguracja.LiczbaPlikowSegmentow(_folder)
        _maTrase = Korytarz.ZFolderu(_folder) IsNot Nothing
        Dim stylCad = Siatka.StylZTekstu(If(_konfiguracja.Numeracja = "", Ustawienia.Numeracja, _konfiguracja.Numeracja))
        Dim raportKompl = KontrolaKompletnosciSesji.Sprawdz(_folder, _konfiguracja, stylCad)
        Dim uwagaKompl As String = ""
        If raportKompl IsNot Nothing AndAlso raportKompl.Brakujace > 0 Then
            uwagaKompl = vbCrLf & $"Brakuje {raportKompl.Brakujace} z {raportKompl.Wymagane} segmentów z planu obszaru."
        End If
        lblInfo.Text = "Segmenty: " & s.LiczbaKolumn & " x " & s.LiczbaWierszy & " po " & s.BokSegmentuPx & " px (pliki w folderze: " & istniejace &
                       "), piksel " & _konfiguracja.RozmiarPiksela & If(uklad.Geograficzny, "°", " m") & ", układ " & uklad.Nazwa & vbCrLf &
                       "Mapa: " & OpisMapy() & If(_maTrase, vbCrLf & "Segmenty pobrane wzdłuż trasy (korytarz).", "") & uwagaKompl

        If uklad.Geograficzny Then
            Komunikat("Sesja pobrana w układzie WGS84 - współrzędne rysunku będą w stopniach. Do programu CAD lepiej pobrać mapę " &
                      "w układzie PL-2000 lub PL-1992 (jednostką rysunku jest wtedy metr).", StylOkien.BladTekst)
        ElseIf istniejace = 0 Then
            Komunikat("W folderze nie ma jeszcze pobranych segmentów - można wyeksportować sam obrys i siatkę segmentów.", StylOkien.TekstGlowny)
        ElseIf istniejace > EksportCad.ZalecanaLiczbaRastrow Then
            Komunikat("Segmentów jest " & istniejace & " - program CAD może działać wolno. Rozważ scalenie segmentów w jeden arkusz " &
                      "(przycisk Utwórz arkusz… lub Narzędzia > Eksport mapy… z formatem Arkusz) i wstawienie arkusza.", StylOkien.OstrzezenieTekst)
        Else
            Komunikat("Wybierz elementy mapy i kliknij Eksportuj.", StylOkien.TekstGlowny)
        End If
        'po zmianie folderu - segmenty, gdy są (wcześniej mogła zostać wybrana opcja "bez rastrów" dla pustego folderu)
        If istniejace > 0 Then rbSegmenty.Checked = True Else rbBezRastrow.Checked = True
        UstawWidok()
    End Sub

    ''' <summary>Zbiór map i warstwy, np. "ortofotomapa Raster".</summary>
    Private Function OpisMapy() As String
        If _konfiguracja Is Nothing Then Return ""
        Return (_konfiguracja.RodzajMapy & " " & String.Join(", ", _konfiguracja.WybraneWarstwy())).Trim()
    End Function

    ''' <summary>Adres serwera: z conf.txt, a w sesjach z poprzednich wersji programu - z pliku zbioru map.</summary>
    Private Function AdresSerwera() As String
        If _konfiguracja.AdresSerwera <> "" Then Return _konfiguracja.AdresSerwera
        Try
            Dim plik As String = Path.Combine(FolderProgramu, "warstwy", _konfiguracja.RodzajMapy & ".txt")
            If File.Exists(plik) Then Return PlikWarstw.Wczytaj(plik).Adres
        Catch
        End Try
        Return ""
    End Function

    ''' <summary>Opis mapy wpisywany w rysunku: mapa, źródło danych, data pobrania i układ współrzędnych.</summary>
    Private Function OpisRysunku(uklad As UkladWspolrzednych) As String
        Dim zrodlo As String = MetadaneMapy.ZrodloDanych(AdresSerwera())
        Return "Mapa: " & OpisMapy() & If(zrodlo <> "", ", źródło: " & zrodlo, "") & vbLf &
               "Pobrano: " & If(_konfiguracja.DataPobrania <> "", _konfiguracja.DataPobrania, "data nieznana") &
               ", układ: " & uklad.Nazwa & " (MapoTero)"
    End Function

    Private Function DomyslnyPlik() As String
        Dim s = _konfiguracja.SiatkaSesji()
        Return _folder & "_cad_" & s.LiczbaKolumn & "x" & s.LiczbaWierszy & ".dxf"
    End Function

    ''' <summary>Dostępność opcji.</summary>
    Private Sub UstawWidok()
        Dim jest As Boolean = _konfiguracja IsNot Nothing
        grpRastry.Enabled = jest
        grpWektory.Enabled = jest
        grpPliki.Enabled = jest
        btnPlik.Enabled = jest
        txtArkusz.Enabled = rbArkusz.Checked
        btnArkusz.Enabled = rbArkusz.Checked
        btnScal.Enabled = jest
        btnKorektaCad.Enabled = jest
        chkTrasa.Enabled = _maTrase
        chkSciezkiWzgledne.Enabled = chkDxf.Checked
        txtPlik.PokazSciezke(If(Not jest, "", If(_plik <> "", _plik, DomyslnyPlik())), ToolTip1)
        'bez rastrów i bez elementów wektorowych plik byłby pusty
        Dim cosDoZapisu As Boolean = Not rbBezRastrow.Checked OrElse chkObrys.Checked OrElse chkSiatka.Checked OrElse
                                     (chkNumery.Checked AndAlso (chkDxf.Checked OrElse chkLsp.Checked)) OrElse (chkTrasa.Checked AndAlso _maTrase)
        btnEksportuj.Enabled = jest AndAlso (chkDxf.Checked OrElse chkScr.Checked OrElse chkLsp.Checked) AndAlso (Not rbArkusz.Checked OrElse txtArkusz.Sciezka <> "") AndAlso cosDoZapisu
    End Sub

    Private Sub OpcjeZmienione(sender As Object, e As EventArgs) Handles rbSegmenty.CheckedChanged, rbArkusz.CheckedChanged, rbBezRastrow.CheckedChanged,
                                                                       chkDxf.CheckedChanged, chkScr.CheckedChanged, chkLsp.CheckedChanged, chkObrys.CheckedChanged,
                                                                       chkSiatka.CheckedChanged, chkNumery.CheckedChanged, chkTrasa.CheckedChanged
        UstawWidok()
    End Sub

    Private Sub btnFolder_Click(sender As Object, e As EventArgs) Handles btnFolder.Click
        dlgFolder.SelectedPath = _folder
        If dlgFolder.ShowDialog(Me) = DialogResult.OK Then
            _folder = dlgFolder.SelectedPath.TrimEnd("\"c) & "\"
            WczytajSesje()
        End If
    End Sub

    Private Sub btnArkusz_Click(sender As Object, e As EventArgs) Handles btnArkusz.Click
        dlgArkusz.InitialDirectory = _folder
        If dlgArkusz.ShowDialog(Me) <> DialogResult.OK Then Exit Sub
        WybierzArkusz(dlgArkusz.FileName)
    End Sub

    ''' <summary>Scalenie segmentów sesji w arkusz (okno Scalanie segmentów) i wybranie go do wstawienia.</summary>
    Private Sub btnScal_Click(sender As Object, e As EventArgs) Handles btnScal.Click
        If _konfiguracja Is Nothing OrElse Form1.PobieranieTrwa("Scalanie segmentów") Then Exit Sub
        Dim plik As String = ""
        'okno Eksport mapy z formatem Arkusz (dawne okno scalania)
        Using f As New FormEksport() With {.FolderPoczatkowy = _folder, .ArkuszDomyslnie = True, .DlaCad = True}
            f.ShowDialog(Me)
            plik = f.PlikArkusza
            OknoPustychWarstw.PokazJakPonowic(Me, f.FolderPonowieniaPustych)
        End Using
        If plik <> "" AndAlso File.Exists(plik) Then
            rbArkusz.Checked = True
            WybierzArkusz(plik)
        End If
    End Sub

    Private Sub btnKorektaCad_Click(sender As Object, e As EventArgs) Handles btnKorektaCad.Click
        'folder przez właściwość - pole tekstowe wypełnione przed ShowDialog nadpisywało Load folderem bieżącej sesji
        Using dlg As New FormKorektaFolderu() With {.FolderPoczatkowy = _folder}
            dlg.ShowDialog(Me)
        End Using
    End Sub

    ''' <summary>Sprawdza arkusz (położenie, układ, obszar sesji) i wybiera go do wstawienia.</summary>
    Private Sub WybierzArkusz(sciezka As String)
        Try
            Dim uwagi As New List(Of String)
            Dim a = EksportCad.Arkusz(sciezka, UkladWspolrzednych.ZKodu(_konfiguracja.UkladEpsg), uwagi)
            'arkusz z innej sesji (inny obszar albo inny układ współrzędnych) nie pokryje obrysu i siatki tej sesji
            Dim zs = _konfiguracja.SiatkaSesji().ZasiegSiatki
            Dim za = a.Zasieg
            If za.YPrawy <= zs.YLewy OrElse za.YLewy >= zs.YPrawy OrElse za.XGora <= zs.XDol OrElse za.XDol >= zs.XGora Then
                uwagi.Insert(0, "Uwaga: arkusz leży poza obszarem tej sesji - może pochodzić z innej sesji lub być zapisany w innym układzie " &
                                "współrzędnych niż " & UkladWspolrzednych.ZKodu(_konfiguracja.UkladEpsg).Nazwa & ".")
            End If
            txtArkusz.PokazSciezke(sciezka, ToolTip1)
            Komunikat("Arkusz " & a.SzerokoscPx & " x " & a.WysokoscPx & " px." & If(uwagi.Count > 0, vbCrLf & String.Join(vbCrLf, uwagi), ""),
                      If(uwagi.Any(Function(u) u.StartsWith("Uwaga")), StylOkien.BladTekst, StylOkien.TekstGlowny))
        Catch ex As Exception
            txtArkusz.PokazSciezke("", ToolTip1)
            Komunikat("Nie można wstawić arkusza " & Path.GetFileName(sciezka) & ": " & OpisBledu.Z(ex), StylOkien.BladTekst)
        End Try
        UstawWidok()
    End Sub

    Private Sub btnPlik_Click(sender As Object, e As EventArgs) Handles btnPlik.Click
        Dim biezacy As String = txtPlik.Sciezka
        dlgPlik.InitialDirectory = Path.GetDirectoryName(biezacy)
        dlgPlik.FileName = Path.GetFileName(biezacy)
        If dlgPlik.ShowDialog(Me) = DialogResult.OK Then
            _plik = dlgPlik.FileName
            _potwierdzoneNadpisanie = _plik
            UstawWidok()
        End If
    End Sub

    Private Async Sub btnEksportuj_Click(sender As Object, e As EventArgs) Handles btnEksportuj.Click
        If _konfiguracja Is Nothing Then Exit Sub
        Dim plikDxf As String = txtPlik.Sciezka
        Dim plikScr As String = Path.ChangeExtension(plikDxf, ".scr")
        Dim plikLsp As String = Path.ChangeExtension(plikDxf, ".lsp")
        Dim folder As String = _folder
        Dim konfiguracja = _konfiguracja
        Dim numeracja = Siatka.StylZTekstu(If(konfiguracja.Numeracja = "", Ustawienia.Numeracja, konfiguracja.Numeracja))
        Dim segmenty As Boolean = rbSegmenty.Checked
        Dim arkusz As String = If(rbArkusz.Checked, txtArkusz.Sciezka, "")
        Dim dxf As Boolean = chkDxf.Checked, scr As Boolean = chkScr.Checked, lsp As Boolean = chkLsp.Checked
        Dim wzgledne As Boolean = chkSciezkiWzgledne.Checked
        Dim obrys As Boolean = chkObrys.Checked, siatkaSegmentow As Boolean = chkSiatka.Checked, numery As Boolean = chkNumery.Checked
        Dim trasa As Boolean = chkTrasa.Checked AndAlso _maTrase
        Dim opis As String = If(chkOpis.Checked, OpisRysunku(UkladWspolrzednych.ZKodu(konfiguracja.UkladEpsg)), "")

        If segmenty Then
            Dim istniejace As Integer = konfiguracja.LiczbaPlikowSegmentow(folder)
            If istniejace > EksportCad.ZalecanaLiczbaRastrow Then
                Dim komunikatRastrow As String = "Wybrana sesja zawiera " & istniejace & " pojedynczych segmentów rastrowych." & vbCrLf & vbCrLf &
                                                 "Wstawienie ponad 1 000 rastrów do rysunku może drastycznie spowolnić lub zawiesić program CAD." & vbCrLf &
                                                 "Zalecane jest wcześniejsze scalenie segmentów w jeden arkusz (przycisk 'Utwórz arkusz…')." & vbCrLf & vbCrLf &
                                                 "Czy na pewno chcesz kontynuować eksport pojedynczych segmentów?"
                If MessageBox.Show(komunikatRastrow, "Duża liczba rastrów w CAD", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) <> DialogResult.Yes Then
                    Exit Sub
                End If
            End If
        End If

        'okno zapisu potwierdziło tylko plik .dxf - istniejące .scr i .lsp wymagają osobnego pytania (UI-01)
        Dim dxfPotwierdzony = String.Equals(_potwierdzoneNadpisanie, plikDxf, StringComparison.OrdinalIgnoreCase)
        Dim istniejaceWyniki = EksportCad.PlikiDoNadpisania(plikDxf, dxf, scr, lsp, dxfPotwierdzony, AddressOf File.Exists)
        If istniejaceWyniki.Count > 0 Then
            Dim odpNadpisz = MessageBox.Show(Me, "Następujące pliki już istnieją w folderze docelowym:" & vbCrLf &
                                             String.Join(", ", istniejaceWyniki.Select(Function(p) Path.GetFileName(p))) & vbCrLf & vbCrLf &
                                             "Czy chcesz je nadpisać?", "Pliki już istnieją",
                                             MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            If odpNadpisz <> DialogResult.Yes Then Exit Sub
        End If
        _potwierdzoneNadpisanie = ""

        Komunikat("Tworzenie plików...", StylOkien.TekstGlowny)
        Enabled = False
        Cursor = Cursors.WaitCursor
        Try
            Dim z = Await Task.Run(
                Function()
                    Dim zad = EksportCad.ZSesji(folder, konfiguracja, numeracja, segmenty)
                    If arkusz <> "" Then zad.Rastry.Add(EksportCad.Arkusz(arkusz, zad.Uklad, zad.Uwagi))
                    zad.RysujObrys = obrys
                    zad.RysujSiatke = siatkaSegmentow
                    zad.RysujNumery = numery
                    zad.RysujTrase = trasa
                    zad.Opis = opis
                    zad.FolderRysunku = If(wzgledne, Path.GetDirectoryName(plikDxf), "")
                    'rysunek i skrypt w kodowaniu systemu (ANSI, bez BOM) - tak jak odczytują je programy CAD w tym samym systemie
                    EksportCad.ZapiszPliki(zad, plikDxf, dxf, scr, lsp, KodowanieSystemowe())
                    Return zad
                End Function)

            If IsDisposed OrElse Disposing Then Exit Sub
            Dim sb As New StringBuilder()
            sb.Append("Zapisano (rastrów: ").Append(z.Rastry.Count).Append("):").Append(vbCrLf)
            If dxf Then
                sb.Append(plikDxf).Append(" - otwórz w programie CAD. Do istniejącego rysunku obiekty można przenieść ze schowka " &
                          "poleceniem PASTEORIG (wkleja na tych samych współrzędnych).").Append(vbCrLf)
            End If
            If scr Then sb.Append(plikScr).Append(" - w otwartym rysunku (jednostki: metry) polecenie SCRIPT i wskaż ten plik.").Append(vbCrLf)
            If lsp Then
                sb.Append(plikLsp).Append(" - w otwartym rysunku polecenie APPLOAD i wczytaj ten plik (mapa wstawi się od razu, " &
                          "ponownie: polecenie MAPOTERO_WSTAW).").Append(vbCrLf)
            End If
            sb.Append("Oś X rysunku to wschód, oś Y - północ. Warstwy: ").Append(EksportCad.WarstwaRastrow).Append(", ").
               Append(EksportCad.WarstwaObrysu).Append(", ").Append(EksportCad.WarstwaSiatki).Append(", ").Append(EksportCad.WarstwaNumerow).Append(".")
            If dxf AndAlso z.Rastry.Count > 0 Then
                sb.Append(vbCrLf).Append("Ramki rastrów w rysunku DXF są ukryte - aby zaznaczać rastry kliknięciem, ustaw IMAGEFRAME na 1 lub 2.")
            End If
            For Each u In z.Uwagi
                sb.Append(vbCrLf).Append(u)
            Next
            Komunikat(sb.ToString(), StylOkien.SukcesTekst)
            If dxf Then RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(plikDxf, "CAD DXF", folder)
            If scr Then RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(plikScr, "CAD SCR", folder)
            If lsp Then RejestrPowiazanEksportow.ZarejestrujGlobalnieJesliDostepny(plikLsp, "CAD LISP", folder)
            _folderWyniku = Path.GetDirectoryName(plikDxf)
            btnOtworzFolder.Enabled = True
        Catch ex As Exception
            If IsDisposed OrElse Disposing Then Exit Sub
            Komunikat("Eksport nie powiódł się: " & OpisBledu.Z(ex), StylOkien.BladTekst)
        Finally
            If Not IsDisposed AndAlso Not Disposing Then
                Cursor = Cursors.Default
                Enabled = True
            End If
        End Try
    End Sub

End Class
