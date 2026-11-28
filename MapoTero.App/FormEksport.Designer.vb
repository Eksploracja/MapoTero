<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FormEksport
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                ZwolnijZasobyUkladu()
                If components IsNot Nothing Then
                    components.Dispose()
                End If
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.
    'Do not modify the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Me.dlgFolder = New System.Windows.Forms.FolderBrowserDialog()
        Me.ToolTip1 = New System.Windows.Forms.ToolTip(Me.components) With {
            .InitialDelay = 450,
            .ReshowDelay = 300,
            .AutoPopDelay = 15000
        }
        Me.SuspendLayout()
        '
        'FormEksport
        '
        Me.AllowDrop = True
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.BackColor = System.Drawing.SystemColors.Control
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.KeyPreview = True
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FormEksport"
        Me.ShowInTaskbar = False
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Eksport mapy"
        Me.ResumeLayout(False)
    End Sub

    Friend WithEvents dlgFolder As System.Windows.Forms.FolderBrowserDialog
    Friend WithEvents ToolTip1 As System.Windows.Forms.ToolTip

    'Pola kontrolek inicjalizowane w FormEksport.Uklad.vb (zachowane dla zgodności ze zdarzeniami i testami UI)
    Friend WithEvents lblFolder As System.Windows.Forms.Label
    Friend WithEvents txtFolder As System.Windows.Forms.TextBox
    Friend WithEvents btnFolder As System.Windows.Forms.Button
    Friend WithEvents lblInfo As System.Windows.Forms.Label

    Friend WithEvents rbKmzGarmin As System.Windows.Forms.RadioButton
    Friend WithEvents rbJnx As System.Windows.Forms.RadioButton
    Friend WithEvents rbKmz As System.Windows.Forms.RadioButton
    Friend WithEvents rbMBTiles As System.Windows.Forms.RadioButton
    Friend WithEvents rbGeoPackage As System.Windows.Forms.RadioButton
    Friend WithEvents rbSQLiteDB As System.Windows.Forms.RadioButton
    Friend WithEvents rbOruxMaps As System.Windows.Forms.RadioButton
    Friend WithEvents rbGeoTiff As System.Windows.Forms.RadioButton
    Friend WithEvents rbTrekBuddy As System.Windows.Forms.RadioButton
    Friend WithEvents btnWielowarstwowyMbtiles As System.Windows.Forms.Button

    Friend WithEvents nudMaksKafli As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkPodzialNaTomy As System.Windows.Forms.CheckBox
    Friend WithEvents cboKolejnoscGarmin As System.Windows.Forms.ComboBox
    Friend WithEvents cmbFormatArkusza As System.Windows.Forms.ComboBox
    Friend WithEvents chkGeoTiffPiramidy As System.Windows.Forms.CheckBox
    Friend WithEvents chkArkuszWorldFile As System.Windows.Forms.CheckBox
    Friend WithEvents chkArkuszMap As System.Windows.Forms.CheckBox
    Friend WithEvents chkArkuszTab As System.Windows.Forms.CheckBox
    Friend WithEvents chkArkuszKml As System.Windows.Forms.CheckBox
    Friend WithEvents chkSiatkaKilometrowa As System.Windows.Forms.CheckBox
    Friend WithEvents cmbUkladSiatki As System.Windows.Forms.ComboBox
    Friend WithEvents cmbKrokSiatki As System.Windows.Forms.ComboBox
    Friend WithEvents btnSladWydruku As System.Windows.Forms.Button
    Friend WithEvents lblSladInfo As System.Windows.Forms.Label
    Friend WithEvents btnUsunSlad As System.Windows.Forms.Button

    Friend WithEvents nudPoziomMin As System.Windows.Forms.NumericUpDown
    Friend WithEvents nudPoziomMax As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkPng As System.Windows.Forms.CheckBox
    Friend WithEvents nudJakosc As System.Windows.Forms.NumericUpDown
    Friend WithEvents nudLimit As System.Windows.Forms.NumericUpDown
    Friend WithEvents btnDopasuj As System.Windows.Forms.Button

    Friend WithEvents chkKorekcjaMip As System.Windows.Forms.CheckBox
    Friend WithEvents btnPodgladMip As System.Windows.Forms.Button
    Friend WithEvents chkNakladka As System.Windows.Forms.CheckBox
    Friend WithEvents chkBialePodstawa As System.Windows.Forms.CheckBox

    Friend WithEvents lstNakladki As System.Windows.Forms.ListBox
    Friend WithEvents btnDodajNakladke As System.Windows.Forms.Button
    Friend WithEvents btnUsunNakladke As System.Windows.Forms.Button
    Friend WithEvents nudKrycie As System.Windows.Forms.NumericUpDown
    Friend WithEvents chkBialeNakladka As System.Windows.Forms.CheckBox

    Friend WithEvents lblPlikWyniku As System.Windows.Forms.Label
    Friend WithEvents txtPlikWyniku As System.Windows.Forms.TextBox
    Friend WithEvents btnPlikWyniku As System.Windows.Forms.Button
    Friend WithEvents lblPlan As System.Windows.Forms.Label
    Friend WithEvents lblRozmiar As System.Windows.Forms.Label
    Friend WithEvents btnOszacuj As System.Windows.Forms.Button
    Friend WithEvents txtKomunikaty As System.Windows.Forms.RichTextBox
    Friend WithEvents prgEksport As System.Windows.Forms.ProgressBar
    Friend WithEvents btnPokazPlik As System.Windows.Forms.Button
    Friend WithEvents btnWyslijNaTelefon As System.Windows.Forms.Button
    Friend WithEvents btnEksportuj As System.Windows.Forms.Button
    Friend WithEvents btnPrzerwij As System.Windows.Forms.Button
End Class
