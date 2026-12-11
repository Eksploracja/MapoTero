Imports System.IO
Imports MapoTero.Core

Friend NotInheritable Class WarstwaAtlasu
    Friend Shared ReadOnly NazwyTrybow As String() = {"Zwykły", "Mnożenie", "Ciemniej", "Jaśniej", "Ekran", "Nakładka", "Rzeźba terenu"}

    Public ReadOnly Property Sesja As SesjaEksportu
    Public Property Krycie As Integer = 100
    Public Property Tryb As TrybMieszania
    Public Property Korekta As New OpcjeKorekcjiMip
    Public Property BialePrzezroczyste As Boolean

    Public Sub New(sesja As SesjaEksportu)
        Me.Sesja = sesja
    End Sub

    Public Function Kopia() As WarstwaAtlasu
        Return New WarstwaAtlasu(Sesja) With {.Krycie = Krycie, .Tryb = Tryb, .Korekta = Korekta.Kopia(), .BialePrzezroczyste = BialePrzezroczyste}
    End Function

    Public Overrides Function ToString() As String
        Dim opis = Sesja.Opis
        Dim folder = Path.GetFileName(Path.TrimEndingDirectorySeparator(Sesja.Folder))
        Dim baza = If(opis = "", folder, opis & "  |  " & folder)
        Dim cechy As New List(Of String)
        If Krycie < 100 Then cechy.Add($"{Krycie}%")
        If Tryb <> TrybMieszania.Zwykly AndAlso CInt(Tryb) >= 0 AndAlso CInt(Tryb) < NazwyTrybow.Length Then
            cechy.Add(NazwyTrybow(CInt(Tryb)))
        End If
        If Korekta IsNot Nothing AndAlso Korekta.Wlaczona Then cechy.Add("korekta")
        If BialePrzezroczyste Then cechy.Add("bez bieli")
        Return If(cechy.Count = 0, baza, $"{baza}  [{String.Join(", ", cechy)}]")
    End Function
End Class

Friend NotInheritable Class FormWarstwyAtlasu
    Inherits Form
    Private ReadOnly _lista As New ListBox With {.Dock = DockStyle.Fill, .IntegralHeight = False, .HorizontalScrollbar = True}
    Private ReadOnly _krycie As New NumericUpDown With {.Minimum = 0, .Maximum = 100, .Width = 60}
    Private ReadOnly _tryb As New ComboBox With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 150}
    Private ReadOnly _bialePrzezroczyste As New CheckBox With {.Text = "Przezroczysta biel", .AutoSize = True}
    Private ReadOnly _usun As New Button With {.Text = "Usuń", .AutoSize = True}
    Private ReadOnly _wyzej As New Button With {.Text = "▲", .AutoSize = True, .AccessibleName = "Przesuń wyżej na liście"}
    Private ReadOnly _nizej As New Button With {.Text = "▼", .AutoSize = True, .AccessibleName = "Przesuń niżej na liście"}
    Private ReadOnly _korekta As New Button With {.Text = "Korekta obrazu…", .AutoSize = True}
    Private _ustawiam As Boolean
    Friend ReadOnly Property Warstwy As List(Of WarstwaAtlasu)

    Public Sub New(kompozycja As List(Of WarstwaAtlasu))
        Warstwy = kompozycja.Select(Function(w) w.Kopia()).ToList()
        Text = "Warstwy atlasu"
        StartPosition = FormStartPosition.CenterParent
        AutoScaleMode = AutoScaleMode.Font
        ClientSize = New Size(680, 385)
        MinimumSize = New Size(620, 320)
        KeyPreview = True

        Dim dodaj As New Button With {.Text = "Dodaj sesję jako warstwę…", .AutoSize = True}
        Dim pomoc As New Button With {.Name = "btnPomoc", .Text = "Pomoc", .AutoSize = True}
        Dim ok As New Button With {.Text = "Zastosuj", .AutoSize = True, .DialogResult = DialogResult.OK}
        Dim anuluj As New Button With {.Text = "Anuluj", .AutoSize = True, .DialogResult = DialogResult.Cancel}
        _tryb.Items.AddRange(WarstwaAtlasu.NazwyTrybow)
        Dim panel As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 5, .Padding = New Padding(10)}
        panel.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        panel.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        For i = 2 To 4
            panel.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Next
        panel.Controls.Add(New Label With {.Text = "Warstwy od góry do podkładu (najwyższa zasłania niższe). Na dole znajduje się podkład.", .AutoSize = True}, 0, 0)
        panel.Controls.Add(_lista, 0, 1)
        panel.Controls.Add(Pasek(dodaj, _usun, _wyzej, _nizej), 0, 2)
        panel.Controls.Add(Pasek(New Label With {.Text = "Krycie [%]", .AutoSize = True}, _krycie,
                                 New Label With {.Text = "Mieszanie", .AutoSize = True}, _tryb, _bialePrzezroczyste, _korekta), 0, 3)

        Dim stopka As New TableLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1, .Margin = New Padding(0)}
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        stopka.ColumnStyles.Add(New ColumnStyle(SizeType.AutoSize))
        stopka.Controls.Add(pomoc, 0, 0)
        'panel przycisków bez Dock.Fill i bez zawijania: przy Dock.Fill dostawał szerokość od kolumny AutoSize,
        'zawijał Anuluj do drugiego wiersza, a stopka (wysokość jednego wiersza) go ucinała
        Dim przyciski As New FlowLayoutPanel With {.AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink,
                                                   .WrapContents = False, .Anchor = AnchorStyles.Right, .Margin = New Padding(0)}
        przyciski.Controls.AddRange({ok, anuluj})
        stopka.Controls.Add(przyciski, 2, 0)
        panel.Controls.Add(stopka, 0, 4)
        Controls.Add(panel)
        AcceptButton = ok
        CancelButton = anuluj
        StylOkien.StylDialogu(Me, ok)
        AddHandler pomoc.Click, Sub() FormPomocMbtiles.Pokaz(Me, TematPomocy.AtlasPdf)
        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.F1 Then
                                    e.Handled = True
                                    FormPomocMbtiles.Pokaz(Me, TematPomocy.AtlasPdf)
                                End If
                            End Sub
        AddHandler dodaj.Click, AddressOf DodajWarstwe
        AddHandler _usun.Click, Sub()
                                   Dim mIdx = WybranyIndeksModelu()
                                   If mIdx <= 0 Then Return
                                   Warstwy.RemoveAt(mIdx)
                                   OdswiezListe(Math.Min(mIdx, Warstwy.Count - 1))
                               End Sub
        ' W widoku najwyższa warstwa jest na górze (indeks widoku 0 = koniec listy Warstwy).
        AddHandler _wyzej.Click, Sub() PrzesunWModelu(1)
        AddHandler _nizej.Click, Sub() PrzesunWModelu(-1)
        AddHandler _lista.SelectedIndexChanged, Sub() UstawPola()
        AddHandler _krycie.ValueChanged, Sub()
                                           Dim mIdx = WybranyIndeksModelu()
                                           If Not _ustawiam AndAlso mIdx > 0 Then
                                               Warstwy(mIdx).Krycie = CInt(_krycie.Value)
                                               OdswiezWybranaPozycje()
                                           End If
                                       End Sub
        AddHandler _tryb.SelectedIndexChanged, Sub()
                                                  Dim mIdx = WybranyIndeksModelu()
                                                  If Not _ustawiam AndAlso mIdx > 0 Then
                                                      Warstwy(mIdx).Tryb = CType(_tryb.SelectedIndex, TrybMieszania)
                                                      OdswiezWybranaPozycje()
                                                  End If
                                              End Sub
        AddHandler _bialePrzezroczyste.CheckedChanged, Sub()
                                                           Dim mIdx = WybranyIndeksModelu()
                                                           If Not _ustawiam AndAlso mIdx > 0 Then
                                                               Warstwy(mIdx).BialePrzezroczyste = _bialePrzezroczyste.Checked
                                                               OdswiezWybranaPozycje()
                                                           End If
                                                       End Sub
        AddHandler _korekta.Click, AddressOf EdytujKorekte
        OdswiezListe(Math.Max(0, Warstwy.Count - 1))
    End Sub

    Private Shared Function Pasek(ParamArray kontrolki As Control()) As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel With {.AutoSize = True, .Dock = DockStyle.Fill}
        panel.Controls.AddRange(kontrolki)
        Return panel
    End Function

    Friend Shared Function IndeksWidokuDlaModelu(indeksModelu As Integer, liczbaWarstw As Integer) As Integer
        If indeksModelu < 0 OrElse indeksModelu >= liczbaWarstw Then Return -1
        Return liczbaWarstw - 1 - indeksModelu
    End Function

    Friend Shared Function IndeksModeluDlaWidoku(indeksWidoku As Integer, liczbaWarstw As Integer) As Integer
        If indeksWidoku < 0 OrElse indeksWidoku >= liczbaWarstw Then Return -1
        Return liczbaWarstw - 1 - indeksWidoku
    End Function

    Private Function WybranyIndeksModelu() As Integer
        Return IndeksModeluDlaWidoku(_lista.SelectedIndex, Warstwy.Count)
    End Function

    Private Function OpisPozycji(indeksModelu As Integer) As String
        Dim tekst = Warstwy(indeksModelu).ToString()
        Return If(indeksModelu = 0, tekst & "  [podkład]", tekst)
    End Function

    Private Sub OdswiezListe(indeksModelu As Integer)
        _lista.Items.Clear()
        For m = Warstwy.Count - 1 To 0 Step -1
            _lista.Items.Add(OpisPozycji(m))
        Next
        _lista.SelectedIndex = IndeksWidokuDlaModelu(indeksModelu, Warstwy.Count)
    End Sub

    Private Sub UstawPola()
        If _ustawiam Then Return
        Dim mIdx = WybranyIndeksModelu()
        _usun.Enabled = mIdx > 0
        _wyzej.Enabled = mIdx > 0 AndAlso mIdx < Warstwy.Count - 1
        _nizej.Enabled = mIdx > 1
        _krycie.Enabled = mIdx > 0
        _tryb.Enabled = mIdx > 0
        _bialePrzezroczyste.Enabled = mIdx > 0
        _korekta.Enabled = mIdx >= 0
        If mIdx < 0 Then Return
        _ustawiam = True
        _krycie.Value = Warstwy(mIdx).Krycie
        _tryb.SelectedIndex = CInt(Warstwy(mIdx).Tryb)
        _bialePrzezroczyste.Checked = Warstwy(mIdx).BialePrzezroczyste
        _ustawiam = False
    End Sub

    Private Sub OdswiezWybranaPozycje()
        Dim vIdx = _lista.SelectedIndex
        Dim mIdx = WybranyIndeksModelu()
        If vIdx < 0 OrElse mIdx < 0 Then Return
        _ustawiam = True
        _lista.Items(vIdx) = OpisPozycji(mIdx)
        _lista.SelectedIndex = vIdx
        _ustawiam = False
    End Sub

    Private Sub PrzesunWModelu(krokModelu As Integer)
        Dim mIdx = WybranyIndeksModelu(), mCel = mIdx + krokModelu
        If mIdx <= 0 OrElse mCel <= 0 OrElse mCel >= Warstwy.Count Then Return
        Dim warstwa = Warstwy(mIdx)
        Warstwy.RemoveAt(mIdx)
        Warstwy.Insert(mCel, warstwa)
        OdswiezListe(mCel)
    End Sub

    Private Sub DodajWarstwe(sender As Object, e As EventArgs)
        Using dlg As New FolderBrowserDialog With {.Description = "Wybierz folder z pobranymi segmentami nakładki.",
            .SelectedPath = Warstwy(0).Sesja.Folder, .ShowNewFolderButton = False}
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return
            Try
                Dim folder = Path.TrimEndingDirectorySeparator(dlg.SelectedPath) & Path.DirectorySeparatorChar
                If Warstwy.Any(Function(w) String.Equals(w.Sesja.Folder, folder, StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidDataException("Ta sesja jest już na liście.")
                End If
                Dim blad = ""
                Dim sesja = SesjaEksportu.Odczytaj(folder, blad)
                If sesja Is Nothing Then Throw New InvalidDataException(blad)
                If sesja.Zrodlo.ZnajdzIstniejacySegmentSrodkowy() = "" Then Throw New InvalidDataException("W folderze nie ma pobranych segmentów.")
                Warstwy.Add(New WarstwaAtlasu(sesja))
                OdswiezListe(Warstwy.Count - 1)
            Catch ex As Exception
                MessageBox.Show(Me, OpisBledu.Z(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End Try
        End Using
    End Sub

    Private Sub EdytujKorekte(sender As Object, e As EventArgs)
        Dim mIdx = WybranyIndeksModelu()
        If mIdx < 0 Then Return
        Dim warstwa = Warstwy(mIdx)
        Using dlg As New FormPodgladMip(warstwa.Korekta, warstwa.Sesja.Zrodlo.ZnajdzIstniejacySegmentSrodkowy())
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                warstwa.Korekta = dlg.Opcje
                OdswiezWybranaPozycje()
            End If
        End Using
    End Sub
End Class
