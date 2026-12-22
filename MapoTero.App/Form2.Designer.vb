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

<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()> _
Partial Class Form2
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()> _
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()> _
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Dim resources As System.ComponentModel.ComponentResourceManager = New System.ComponentModel.ComponentResourceManager(GetType(Form2))
        Me.grpNowaSesja = New System.Windows.Forms.GroupBox()
        Me.lblUkladDomyslny = New System.Windows.Forms.Label()
        Me.cmbUkladDomyslny = New System.Windows.Forms.ComboBox()
        Me.chkPokazWyborStartu = New System.Windows.Forms.CheckBox()
        Me.grpWidok = New System.Windows.Forms.GroupBox()
        Me.chkKursorWgs = New System.Windows.Forms.CheckBox()
        Me.chkZaznaczenieWgs = New System.Windows.Forms.CheckBox()
        Me.chkSiatkaSegmentow = New System.Windows.Forms.CheckBox()
        Me.grpSesja = New System.Windows.Forms.GroupBox()
        Me.lblPrefiks = New System.Windows.Forms.Label()
        Me.txtPrefiks = New System.Windows.Forms.TextBox()
        Me.lblNumeracja = New System.Windows.Forms.Label()
        Me.cmbNumeracja = New System.Windows.Forms.ComboBox()
        Me.lblPrzykladNazwy = New System.Windows.Forms.Label()
        Me.grpKalibracja = New System.Windows.Forms.GroupBox()
        Me.chkWorldFile = New System.Windows.Forms.CheckBox()
        Me.chkKml = New System.Windows.Forms.CheckBox()
        Me.chkMap = New System.Windows.Forms.CheckBox()
        Me.chkTab = New System.Windows.Forms.CheckBox()
        Me.chkWldPoints = New System.Windows.Forms.CheckBox()
        Me.chkGmi = New System.Windows.Forms.CheckBox()
        Me.lblKalibracjaUwaga = New System.Windows.Forms.Label()
        Me.grpPobieranie = New System.Windows.Forms.GroupBox()
        Me.lblIloscProb = New System.Windows.Forms.Label()
        Me.nudIloscProb = New System.Windows.Forms.NumericUpDown()
        Me.lblPrzerwa = New System.Windows.Forms.Label()
        Me.nudPrzerwa = New System.Windows.Forms.NumericUpDown()
        Me.lblWatki = New System.Windows.Forms.Label()
        Me.nudWatki = New System.Windows.Forms.NumericUpDown()
        Me.lblLimitCzasu = New System.Windows.Forms.Label()
        Me.nudLimitCzasu = New System.Windows.Forms.NumericUpDown()
        Me.lblJakoscWmts = New System.Windows.Forms.Label()
        Me.nudJakoscWmts = New System.Windows.Forms.NumericUpDown()
        Me.lblPustePrzerwy = New System.Windows.Forms.Label()
        Me.txtPustePrzerwy = New System.Windows.Forms.TextBox()
        Me.chkZachowajKafle = New System.Windows.Forms.CheckBox()
        Me.btnPrzywroc = New System.Windows.Forms.Button()
        Me.btnOK = New System.Windows.Forms.Button()
        Me.btnAnuluj = New System.Windows.Forms.Button()
        Me.ToolTip1 = New System.Windows.Forms.ToolTip(Me.components)
        Me.grpNowaSesja.SuspendLayout()
        Me.grpWidok.SuspendLayout()
        Me.grpSesja.SuspendLayout()
        Me.grpKalibracja.SuspendLayout()
        Me.grpPobieranie.SuspendLayout()
        CType(Me.nudIloscProb, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudPrzerwa, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudWatki, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudLimitCzasu, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudJakoscWmts, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'grpNowaSesja
        '
        Me.grpNowaSesja.Controls.Add(Me.lblUkladDomyslny)
        Me.grpNowaSesja.Controls.Add(Me.cmbUkladDomyslny)
        Me.grpNowaSesja.Controls.Add(Me.chkPokazWyborStartu)
        Me.grpNowaSesja.Location = New System.Drawing.Point(12, 12)
        Me.grpNowaSesja.Name = "grpNowaSesja"
        Me.grpNowaSesja.Size = New System.Drawing.Size(260, 102)
        Me.grpNowaSesja.TabIndex = 0
        Me.grpNowaSesja.TabStop = False
        Me.grpNowaSesja.Text = "Start i nowa sesja"
        '
        'lblUkladDomyslny
        '
        Me.lblUkladDomyslny.AutoSize = True
        Me.lblUkladDomyslny.Location = New System.Drawing.Point(12, 22)
        Me.lblUkladDomyslny.Name = "lblUkladDomyslny"
        Me.lblUkladDomyslny.TabIndex = 0
        Me.lblUkladDomyslny.Text = "Domyślny układ współrzędnych"
        '
        'cmbUkladDomyslny
        '
        Me.cmbUkladDomyslny.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbUkladDomyslny.FormattingEnabled = True
        Me.cmbUkladDomyslny.Location = New System.Drawing.Point(12, 40)
        Me.cmbUkladDomyslny.Name = "cmbUkladDomyslny"
        Me.cmbUkladDomyslny.Size = New System.Drawing.Size(236, 21)
        Me.cmbUkladDomyslny.TabIndex = 1
        Me.ToolTip1.SetToolTip(Me.cmbUkladDomyslny, "Układ współrzędnych ustawiany przy starcie programu, gdy w folderze pobierania nie ma zapisanej sesji (conf.txt). Układ bieżącej sesji zmienia się w oknie głównym.")
        '
        'chkPokazWyborStartu
        '
        Me.chkPokazWyborStartu.AutoSize = True
        Me.chkPokazWyborStartu.UseVisualStyleBackColor = True
        Me.chkPokazWyborStartu.Location = New System.Drawing.Point(12, 72)
        Me.chkPokazWyborStartu.Name = "chkPokazWyborStartu"
        Me.chkPokazWyborStartu.Size = New System.Drawing.Size(195, 17)
        Me.chkPokazWyborStartu.TabIndex = 2
        Me.chkPokazWyborStartu.Text = "Pytaj o sposób pracy przy starcie"
        Me.ToolTip1.SetToolTip(Me.chkPokazWyborStartu, "Pokazuje przy uruchomieniu programu okno wyboru: Szybki kreator mapy albo okno główne.")
        '
        'grpWidok
        '
        Me.grpWidok.Controls.Add(Me.chkKursorWgs)
        Me.grpWidok.Controls.Add(Me.chkZaznaczenieWgs)
        Me.grpWidok.Controls.Add(Me.chkSiatkaSegmentow)
        Me.grpWidok.Location = New System.Drawing.Point(12, 124)
        Me.grpWidok.Name = "grpWidok"
        Me.grpWidok.Size = New System.Drawing.Size(260, 100)
        Me.grpWidok.TabIndex = 1
        Me.grpWidok.TabStop = False
        Me.grpWidok.Text = "Widok okna głównego"
        '
        'chkKursorWgs
        '
        Me.chkKursorWgs.AutoSize = True
        Me.chkKursorWgs.UseVisualStyleBackColor = True
        Me.chkKursorWgs.Location = New System.Drawing.Point(12, 22)
        Me.chkKursorWgs.Name = "chkKursorWgs"
        Me.chkKursorWgs.Size = New System.Drawing.Size(200, 17)
        Me.chkKursorWgs.TabIndex = 0
        Me.chkKursorWgs.Text = "Współrzędne WGS84 przy kursorze"
        Me.ToolTip1.SetToolTip(Me.chkKursorWgs, "Pokazuje przy kursorze na mapie jego współrzędne w stopniach WGS84 (szerokość i długość geograficzna). Współrzędne w układzie pobierania pod mapą pozostają bez zmian.")
        '
        'chkZaznaczenieWgs
        '
        Me.chkZaznaczenieWgs.AutoSize = True
        Me.chkZaznaczenieWgs.UseVisualStyleBackColor = True
        Me.chkZaznaczenieWgs.Location = New System.Drawing.Point(12, 46)
        Me.chkZaznaczenieWgs.Name = "chkZaznaczenieWgs"
        Me.chkZaznaczenieWgs.Size = New System.Drawing.Size(200, 17)
        Me.chkZaznaczenieWgs.TabIndex = 1
        Me.chkZaznaczenieWgs.Text = "Współrzędne zaznaczenia w WGS84"
        Me.ToolTip1.SetToolTip(Me.chkZaznaczenieWgs, "Pokazuje współrzędne granic zaznaczonego obszaru w stopniach WGS84.")
        '
        'chkSiatkaSegmentow
        '
        Me.chkSiatkaSegmentow.AutoSize = True
        Me.chkSiatkaSegmentow.UseVisualStyleBackColor = True
        Me.chkSiatkaSegmentow.Location = New System.Drawing.Point(12, 70)
        Me.chkSiatkaSegmentow.Name = "chkSiatkaSegmentow"
        Me.chkSiatkaSegmentow.Size = New System.Drawing.Size(200, 17)
        Me.chkSiatkaSegmentow.TabIndex = 2
        Me.chkSiatkaSegmentow.Text = "Siatka segmentów na mapie"
        Me.ToolTip1.SetToolTip(Me.chkSiatkaSegmentow, "Wyświetla na mapie siatkę kafelków (segmentów) w granicach zaznaczonego obszaru pobierania.")
        '
        'grpSesja
        '
        Me.grpSesja.Controls.Add(Me.lblPrefiks)
        Me.grpSesja.Controls.Add(Me.txtPrefiks)
        Me.grpSesja.Controls.Add(Me.lblNumeracja)
        Me.grpSesja.Controls.Add(Me.cmbNumeracja)
        Me.grpSesja.Controls.Add(Me.lblPrzykladNazwy)
        Me.grpSesja.Location = New System.Drawing.Point(284, 12)
        Me.grpSesja.Name = "grpSesja"
        Me.grpSesja.Size = New System.Drawing.Size(260, 144)
        Me.grpSesja.TabIndex = 2
        Me.grpSesja.TabStop = False
        Me.grpSesja.Text = "Nazwy plików segmentów"
        Me.ToolTip1.SetToolTip(Me.grpSesja, "Ustawienia nazw plików segmentów bieżącej sesji (zapisywane w conf.txt).")
        '
        'lblPrefiks
        '
        Me.lblPrefiks.AutoSize = True
        Me.lblPrefiks.Location = New System.Drawing.Point(12, 22)
        Me.lblPrefiks.Name = "lblPrefiks"
        Me.lblPrefiks.TabIndex = 0
        Me.lblPrefiks.Text = "Przedrostek nazw segmentów"
        '
        'txtPrefiks
        '
        Me.txtPrefiks.Location = New System.Drawing.Point(12, 40)
        Me.txtPrefiks.Name = "txtPrefiks"
        Me.txtPrefiks.Size = New System.Drawing.Size(236, 20)
        Me.txtPrefiks.TabIndex = 1
        Me.ToolTip1.SetToolTip(Me.txtPrefiks, "Wspólny przedrostek nazw wszystkich pobieranych segmentów, np. przedrostek _ daje pliki _03_12.jpg.")
        '
        'lblNumeracja
        '
        Me.lblNumeracja.AutoSize = True
        Me.lblNumeracja.Location = New System.Drawing.Point(12, 70)
        Me.lblNumeracja.Name = "lblNumeracja"
        Me.lblNumeracja.TabIndex = 2
        Me.lblNumeracja.Text = "Numeracja segmentów"
        '
        'cmbNumeracja
        '
        Me.cmbNumeracja.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cmbNumeracja.FormattingEnabled = True
        Me.cmbNumeracja.Location = New System.Drawing.Point(12, 88)
        Me.cmbNumeracja.Name = "cmbNumeracja"
        Me.cmbNumeracja.Size = New System.Drawing.Size(236, 21)
        Me.cmbNumeracja.TabIndex = 3
        Me.ToolTip1.SetToolTip(Me.cmbNumeracja, "Wiersz–kolumna: np. _03_12. Numeracja kolejna: _07 albo _7.")
        '
        'lblPrzykladNazwy
        '
        Me.lblPrzykladNazwy.AutoEllipsis = True
        Me.lblPrzykladNazwy.ForeColor = System.Drawing.SystemColors.GrayText
        Me.lblPrzykladNazwy.Location = New System.Drawing.Point(12, 118)
        Me.lblPrzykladNazwy.Name = "lblPrzykladNazwy"
        Me.lblPrzykladNazwy.Size = New System.Drawing.Size(236, 18)
        Me.lblPrzykladNazwy.TabIndex = 4
        Me.lblPrzykladNazwy.Text = "Przykład: _03_12.jpg"
        '
        'grpKalibracja
        '
        Me.grpKalibracja.Controls.Add(Me.chkWorldFile)
        Me.grpKalibracja.Controls.Add(Me.chkKml)
        Me.grpKalibracja.Controls.Add(Me.chkMap)
        Me.grpKalibracja.Controls.Add(Me.chkTab)
        Me.grpKalibracja.Controls.Add(Me.chkWldPoints)
        Me.grpKalibracja.Controls.Add(Me.chkGmi)
        Me.grpKalibracja.Controls.Add(Me.lblKalibracjaUwaga)
        Me.grpKalibracja.Location = New System.Drawing.Point(284, 166)
        Me.grpKalibracja.Name = "grpKalibracja"
        Me.grpKalibracja.Size = New System.Drawing.Size(260, 204)
        Me.grpKalibracja.TabIndex = 3
        Me.grpKalibracja.TabStop = False
        Me.grpKalibracja.Text = "Pliki kalibracji segmentów"
        Me.ToolTip1.SetToolTip(Me.grpKalibracja, "Dodatkowe pliki kalibracji (georeferencji) tworzone dla każdego pobranego segmentu.")
        '
        'chkWorldFile
        '
        Me.chkWorldFile.AutoSize = True
        Me.chkWorldFile.UseVisualStyleBackColor = True
        Me.chkWorldFile.Location = New System.Drawing.Point(12, 20)
        Me.chkWorldFile.Name = "chkWorldFile"
        Me.chkWorldFile.Size = New System.Drawing.Size(210, 17)
        Me.chkWorldFile.TabIndex = 0
        Me.chkWorldFile.Text = "World file i .prj / QGIS, ArcGIS"
        Me.ToolTip1.SetToolTip(Me.chkWorldFile, "Plik world file z rozszerzeniem zależnym od formatu (.jgw, .pngw, .tifw ...) oraz plik .prj z opisem układu współrzędnych - QGIS, ArcGIS, Global Mapper.")
        '
        'chkKml
        '
        Me.chkKml.AutoSize = True
        Me.chkKml.UseVisualStyleBackColor = True
        Me.chkKml.Location = New System.Drawing.Point(12, 42)
        Me.chkKml.Name = "chkKml"
        Me.chkKml.Size = New System.Drawing.Size(210, 17)
        Me.chkKml.TabIndex = 1
        Me.chkKml.Text = "Plik .kml / Google Earth"
        Me.ToolTip1.SetToolTip(Me.chkKml, "Google Earth - dokładne narożniki obrazu (gx:LatLonQuad) i prostokąt z obrotem dla starszych programów.")
        '
        'chkMap
        '
        Me.chkMap.AutoSize = True
        Me.chkMap.UseVisualStyleBackColor = True
        Me.chkMap.Location = New System.Drawing.Point(12, 64)
        Me.chkMap.Name = "chkMap"
        Me.chkMap.Size = New System.Drawing.Size(210, 17)
        Me.chkMap.TabIndex = 2
        Me.chkMap.Text = "Plik .map / OziExplorer"
        Me.ToolTip1.SetToolTip(Me.chkMap, "OziExplorer oraz wiele aplikacji mobilnych (format kalibracji OziExplorer).")
        '
        'chkTab
        '
        Me.chkTab.AutoSize = True
        Me.chkTab.UseVisualStyleBackColor = True
        Me.chkTab.Location = New System.Drawing.Point(12, 86)
        Me.chkTab.Name = "chkTab"
        Me.chkTab.Size = New System.Drawing.Size(210, 17)
        Me.chkTab.TabIndex = 3
        Me.chkTab.Text = "Plik .tab / MapInfo"
        Me.ToolTip1.SetToolTip(Me.chkTab, "MapInfo Professional.")
        '
        'chkWldPoints
        '
        Me.chkWldPoints.AutoSize = True
        Me.chkWldPoints.UseVisualStyleBackColor = True
        Me.chkWldPoints.Location = New System.Drawing.Point(12, 108)
        Me.chkWldPoints.Name = "chkWldPoints"
        Me.chkWldPoints.Size = New System.Drawing.Size(210, 17)
        Me.chkWldPoints.TabIndex = 4
        Me.chkWldPoints.Text = "Pliki .wld i .points"
        Me.ToolTip1.SetToolTip(Me.chkWldPoints, "Plik .wld (world file z rozszerzeniem .wld) i plik .points z punktami dopasowania georeferencera QGIS.")
        '
        'chkGmi
        '
        Me.chkGmi.AutoSize = True
        Me.chkGmi.UseVisualStyleBackColor = True
        Me.chkGmi.Location = New System.Drawing.Point(12, 130)
        Me.chkGmi.Name = "chkGmi"
        Me.chkGmi.Size = New System.Drawing.Size(210, 17)
        Me.chkGmi.TabIndex = 5
        Me.chkGmi.Text = "Plik .gmi / GPS Tuner 5.x"
        Me.ToolTip1.SetToolTip(Me.chkGmi, "GPS Tuner 5.x.")
        '
        'lblKalibracjaUwaga
        '
        Me.lblKalibracjaUwaga.ForeColor = System.Drawing.SystemColors.GrayText
        Me.lblKalibracjaUwaga.Location = New System.Drawing.Point(12, 156)
        Me.lblKalibracjaUwaga.Name = "lblKalibracjaUwaga"
        Me.lblKalibracjaUwaga.Size = New System.Drawing.Size(236, 38)
        Me.lblKalibracjaUwaga.TabIndex = 6
        Me.lblKalibracjaUwaga.Text = "Tylko dla zewnętrznych programów GIS – scalanie i eksport ich nie wymagają."
        '
        'grpPobieranie
        '
        Me.grpPobieranie.Controls.Add(Me.lblIloscProb)
        Me.grpPobieranie.Controls.Add(Me.nudIloscProb)
        Me.grpPobieranie.Controls.Add(Me.lblPrzerwa)
        Me.grpPobieranie.Controls.Add(Me.nudPrzerwa)
        Me.grpPobieranie.Controls.Add(Me.lblWatki)
        Me.grpPobieranie.Controls.Add(Me.nudWatki)
        Me.grpPobieranie.Controls.Add(Me.lblLimitCzasu)
        Me.grpPobieranie.Controls.Add(Me.nudLimitCzasu)
        Me.grpPobieranie.Controls.Add(Me.lblJakoscWmts)
        Me.grpPobieranie.Controls.Add(Me.nudJakoscWmts)
        Me.grpPobieranie.Controls.Add(Me.lblPustePrzerwy)
        Me.grpPobieranie.Controls.Add(Me.txtPustePrzerwy)
        Me.grpPobieranie.Controls.Add(Me.chkZachowajKafle)
        Me.grpPobieranie.Location = New System.Drawing.Point(556, 12)
        Me.grpPobieranie.Name = "grpPobieranie"
        Me.grpPobieranie.Size = New System.Drawing.Size(260, 254)
        Me.grpPobieranie.TabIndex = 4
        Me.grpPobieranie.TabStop = False
        Me.grpPobieranie.Text = "Pobieranie"
        '
        'lblIloscProb
        '
        Me.lblIloscProb.AutoSize = True
        Me.lblIloscProb.Location = New System.Drawing.Point(12, 24)
        Me.lblIloscProb.Name = "lblIloscProb"
        Me.lblIloscProb.TabIndex = 0
        Me.lblIloscProb.Text = "Liczba prób pobrania"
        '
        'nudIloscProb
        '
        Me.nudIloscProb.Maximum = New Decimal(New Integer() {20, 0, 0, 0})
        Me.nudIloscProb.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudIloscProb.Location = New System.Drawing.Point(188, 22)
        Me.nudIloscProb.Name = "nudIloscProb"
        Me.nudIloscProb.Size = New System.Drawing.Size(60, 20)
        Me.nudIloscProb.TabIndex = 1
        Me.ToolTip1.SetToolTip(Me.nudIloscProb, "Ile razy ponawiać pobieranie segmentów, których nie udało się pobrać (np. z powodu przeciążenia serwera).")
        Me.nudIloscProb.Value = New Decimal(New Integer() {1, 0, 0, 0})
        '
        'lblPrzerwa
        '
        Me.lblPrzerwa.AutoSize = True
        Me.lblPrzerwa.Location = New System.Drawing.Point(12, 52)
        Me.lblPrzerwa.Name = "lblPrzerwa"
        Me.lblPrzerwa.TabIndex = 2
        Me.lblPrzerwa.Text = "Przerwa między próbami [s]"
        '
        'nudPrzerwa
        '
        Me.nudPrzerwa.Maximum = New Decimal(New Integer() {300, 0, 0, 0})
        Me.nudPrzerwa.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        Me.nudPrzerwa.Location = New System.Drawing.Point(188, 50)
        Me.nudPrzerwa.Name = "nudPrzerwa"
        Me.nudPrzerwa.Size = New System.Drawing.Size(60, 20)
        Me.nudPrzerwa.TabIndex = 3
        Me.ToolTip1.SetToolTip(Me.nudPrzerwa, "Przerwa przed kolejną próbą pobrania nieudanych segmentów.")
        Me.nudPrzerwa.Value = New Decimal(New Integer() {0, 0, 0, 0})
        '
        'lblWatki
        '
        Me.lblWatki.AutoSize = True
        Me.lblWatki.Location = New System.Drawing.Point(12, 80)
        Me.lblWatki.Name = "lblWatki"
        Me.lblWatki.TabIndex = 4
        Me.lblWatki.Text = "Równoczesne pobrania"
        '
        'nudWatki
        '
        Me.nudWatki.Maximum = New Decimal(New Integer() {16, 0, 0, 0})
        Me.nudWatki.Minimum = New Decimal(New Integer() {1, 0, 0, 0})
        Me.nudWatki.Location = New System.Drawing.Point(188, 78)
        Me.nudWatki.Name = "nudWatki"
        Me.nudWatki.Size = New System.Drawing.Size(60, 20)
        Me.nudWatki.TabIndex = 5
        Me.ToolTip1.SetToolTip(Me.nudWatki, "Liczba segmentów pobieranych z serwera jednocześnie. Większa wartość przyspiesza pobieranie, ale bardziej obciąża serwer.")
        Me.nudWatki.Value = New Decimal(New Integer() {1, 0, 0, 0})
        '
        'lblLimitCzasu
        '
        Me.lblLimitCzasu.AutoSize = True
        Me.lblLimitCzasu.Location = New System.Drawing.Point(12, 108)
        Me.lblLimitCzasu.Name = "lblLimitCzasu"
        Me.lblLimitCzasu.TabIndex = 6
        Me.lblLimitCzasu.Text = "Limit czasu odpowiedzi [s]"
        '
        'nudLimitCzasu
        '
        Me.nudLimitCzasu.Increment = New Decimal(New Integer() {10, 0, 0, 0})
        Me.nudLimitCzasu.Maximum = New Decimal(New Integer() {600, 0, 0, 0})
        Me.nudLimitCzasu.Minimum = New Decimal(New Integer() {10, 0, 0, 0})
        Me.nudLimitCzasu.Location = New System.Drawing.Point(188, 106)
        Me.nudLimitCzasu.Name = "nudLimitCzasu"
        Me.nudLimitCzasu.Size = New System.Drawing.Size(60, 20)
        Me.nudLimitCzasu.TabIndex = 7
        Me.ToolTip1.SetToolTip(Me.nudLimitCzasu, "Jak długo czekać na odpowiedź serwera na jedno zapytanie. Wolne serwery (np. mapy historyczne IHPAN) mogą wymagać dłuższego czasu.")
        Me.nudLimitCzasu.Value = New Decimal(New Integer() {10, 0, 0, 0})
        '
        'lblJakoscWmts
        '
        Me.lblJakoscWmts.AutoSize = True
        Me.lblJakoscWmts.Location = New System.Drawing.Point(12, 136)
        Me.lblJakoscWmts.Name = "lblJakoscWmts"
        Me.lblJakoscWmts.TabIndex = 8
        Me.lblJakoscWmts.Text = "Jakość JPEG przy składaniu"
        '
        'nudJakoscWmts
        '
        Me.nudJakoscWmts.Maximum = New Decimal(New Integer() {100, 0, 0, 0})
        Me.nudJakoscWmts.Minimum = New Decimal(New Integer() {50, 0, 0, 0})
        Me.nudJakoscWmts.Location = New System.Drawing.Point(188, 134)
        Me.nudJakoscWmts.Name = "nudJakoscWmts"
        Me.nudJakoscWmts.Size = New System.Drawing.Size(60, 20)
        Me.nudJakoscWmts.TabIndex = 9
        Me.ToolTip1.SetToolTip(Me.nudJakoscWmts, "Jakość kompresji JPEG segmentów, które program składa z kilku obrazów: z kafli WMTS/XYZ/TMS, z kilku serwerów WMS albo z warstw z kryciem poniżej 100 % lub innym trybem mieszania. Segment z jednego zapytania WMS program zapisuje bez ponownej kompresji.")
        Me.nudJakoscWmts.Value = New Decimal(New Integer() {90, 0, 0, 0})
        '
        'lblPustePrzerwy
        '
        Me.lblPustePrzerwy.AutoSize = True
        Me.lblPustePrzerwy.Location = New System.Drawing.Point(12, 168)
        Me.lblPustePrzerwy.Name = "lblPustePrzerwy"
        Me.lblPustePrzerwy.TabIndex = 10
        Me.lblPustePrzerwy.Text = "Pusta warstwa: ponów po [s]"
        '
        'txtPustePrzerwy
        '
        Me.txtPustePrzerwy.Location = New System.Drawing.Point(12, 186)
        Me.txtPustePrzerwy.Name = "txtPustePrzerwy"
        Me.txtPustePrzerwy.PlaceholderText = "np. 30; 120; 300"
        Me.txtPustePrzerwy.Size = New System.Drawing.Size(236, 20)
        Me.txtPustePrzerwy.TabIndex = 11
        Me.ToolTip1.SetToolTip(Me.txtPustePrzerwy, "Przerwy przed kolejnymi próbami złożenia segmentu, w którym podkład lub cieniowanie wróciło z serwera puste (np. ""30; 120; 300""). Serwery Geoportalu potrafią chwilowo odesłać pusty obraz dla obszaru z danymi. Puste pole - bez ponawiania.")
        '
        'chkZachowajKafle
        '
        Me.chkZachowajKafle.AutoSize = True
        Me.chkZachowajKafle.UseVisualStyleBackColor = True
        Me.chkZachowajKafle.Location = New System.Drawing.Point(12, 220)
        Me.chkZachowajKafle.Name = "chkZachowajKafle"
        Me.chkZachowajKafle.Size = New System.Drawing.Size(210, 17)
        Me.chkZachowajKafle.TabIndex = 12
        Me.chkZachowajKafle.Text = "Zachowuj kafle WMTS/XYZ w sesji"
        Me.ToolTip1.SetToolTip(Me.chkZachowajKafle, "Pobrane kafle WMTS/XYZ/TMS pozostają w podfolderze _kafle_wmts folderu sesji - ponowne pobranie tego samego obszaru (np. z innym bokiem segmentu) nie wymaga łączenia z serwerem. Kafle zajmują miejsce na dysku.")
        '
        'btnPrzywroc
        '
        Me.btnPrzywroc.UseVisualStyleBackColor = True
        Me.btnPrzywroc.Location = New System.Drawing.Point(12, 382)
        Me.btnPrzywroc.Name = "btnPrzywroc"
        Me.btnPrzywroc.Size = New System.Drawing.Size(180, 28)
        Me.btnPrzywroc.TabIndex = 5
        Me.btnPrzywroc.Text = "Przywróć domyślne…"
        Me.ToolTip1.SetToolTip(Me.btnPrzywroc, "Przywraca domyślne ustawienia programu, a także widok mapy, zbiór map, bok segmentu, rozmiar piksela i układ współrzędnych w oknie głównym.")
        '
        'btnOK
        '
        Me.btnOK.UseVisualStyleBackColor = True
        Me.btnOK.Location = New System.Drawing.Point(630, 382)
        Me.btnOK.Name = "btnOK"
        Me.btnOK.Size = New System.Drawing.Size(90, 28)
        Me.btnOK.TabIndex = 6
        Me.btnOK.Text = "OK"
        Me.ToolTip1.SetToolTip(Me.btnOK, "Zastosuj i zapisz ustawienia")
        '
        'btnAnuluj
        '
        Me.btnAnuluj.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnAnuluj.UseVisualStyleBackColor = True
        Me.btnAnuluj.Location = New System.Drawing.Point(726, 382)
        Me.btnAnuluj.Name = "btnAnuluj"
        Me.btnAnuluj.Size = New System.Drawing.Size(90, 28)
        Me.btnAnuluj.TabIndex = 7
        Me.btnAnuluj.Text = "Anuluj"
        Me.ToolTip1.SetToolTip(Me.btnAnuluj, "Zamknij okno bez zmiany ustawień")
        '
        'ToolTip1
        '
        Me.ToolTip1.AutoPopDelay = 20000
        Me.ToolTip1.InitialDelay = 500
        Me.ToolTip1.ReshowDelay = 100
        '
        'Form2
        '
        Me.AcceptButton = Me.btnOK
        Me.AutoScaleDimensions = New System.Drawing.SizeF(6.0!, 13.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.CancelButton = Me.btnAnuluj
        Me.ClientSize = New System.Drawing.Size(828, 422)
        Me.Controls.Add(Me.btnAnuluj)
        Me.Controls.Add(Me.btnOK)
        Me.Controls.Add(Me.btnPrzywroc)
        Me.Controls.Add(Me.grpPobieranie)
        Me.Controls.Add(Me.grpKalibracja)
        Me.Controls.Add(Me.grpSesja)
        Me.Controls.Add(Me.grpWidok)
        Me.Controls.Add(Me.grpNowaSesja)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.Icon = CType(resources.GetObject("$this.Icon"), System.Drawing.Icon)
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "Form2"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Ustawienia"
        CType(Me.nudIloscProb, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudPrzerwa, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudWatki, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudLimitCzasu, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudJakoscWmts, System.ComponentModel.ISupportInitialize).EndInit()
        Me.grpNowaSesja.ResumeLayout(False)
        Me.grpNowaSesja.PerformLayout()
        Me.grpWidok.ResumeLayout(False)
        Me.grpWidok.PerformLayout()
        Me.grpSesja.ResumeLayout(False)
        Me.grpSesja.PerformLayout()
        Me.grpKalibracja.ResumeLayout(False)
        Me.grpKalibracja.PerformLayout()
        Me.grpPobieranie.ResumeLayout(False)
        Me.grpPobieranie.PerformLayout()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents grpNowaSesja As System.Windows.Forms.GroupBox
    Friend WithEvents lblUkladDomyslny As System.Windows.Forms.Label
    Friend WithEvents cmbUkladDomyslny As System.Windows.Forms.ComboBox
    Friend WithEvents chkPokazWyborStartu As System.Windows.Forms.CheckBox
    Friend WithEvents grpWidok As System.Windows.Forms.GroupBox
    Friend WithEvents chkKursorWgs As System.Windows.Forms.CheckBox
    Friend WithEvents chkZaznaczenieWgs As System.Windows.Forms.CheckBox
    Friend WithEvents chkSiatkaSegmentow As System.Windows.Forms.CheckBox
    Friend WithEvents grpSesja As System.Windows.Forms.GroupBox
    Friend WithEvents lblPrefiks As System.Windows.Forms.Label
    Friend WithEvents txtPrefiks As System.Windows.Forms.TextBox
    Friend WithEvents lblNumeracja As System.Windows.Forms.Label
    Friend WithEvents cmbNumeracja As System.Windows.Forms.ComboBox
    Friend WithEvents lblPrzykladNazwy As System.Windows.Forms.Label
    Friend WithEvents grpKalibracja As System.Windows.Forms.GroupBox
    Friend WithEvents chkWorldFile As System.Windows.Forms.CheckBox
    Friend WithEvents chkKml As System.Windows.Forms.CheckBox
    Friend WithEvents chkMap As System.Windows.Forms.CheckBox
    Friend WithEvents chkTab As System.Windows.Forms.CheckBox
    Friend WithEvents chkWldPoints As System.Windows.Forms.CheckBox
    Friend WithEvents chkGmi As System.Windows.Forms.CheckBox
    Friend WithEvents lblKalibracjaUwaga As System.Windows.Forms.Label
    Friend WithEvents grpPobieranie As System.Windows.Forms.GroupBox
    Friend WithEvents lblIloscProb As System.Windows.Forms.Label
    Friend WithEvents nudIloscProb As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblPrzerwa As System.Windows.Forms.Label
    Friend WithEvents nudPrzerwa As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblWatki As System.Windows.Forms.Label
    Friend WithEvents nudWatki As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblLimitCzasu As System.Windows.Forms.Label
    Friend WithEvents nudLimitCzasu As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblJakoscWmts As System.Windows.Forms.Label
    Friend WithEvents nudJakoscWmts As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblPustePrzerwy As System.Windows.Forms.Label
    Friend WithEvents txtPustePrzerwy As System.Windows.Forms.TextBox
    Friend WithEvents chkZachowajKafle As System.Windows.Forms.CheckBox
    Friend WithEvents btnPrzywroc As System.Windows.Forms.Button
    Friend WithEvents btnOK As System.Windows.Forms.Button
    Friend WithEvents btnAnuluj As System.Windows.Forms.Button
    Friend WithEvents ToolTip1 As System.Windows.Forms.ToolTip
End Class
