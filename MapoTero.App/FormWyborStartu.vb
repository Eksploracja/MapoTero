'Copyright (C) <2026>  MapoTero
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>
''' Wybór sposobu pracy przy starcie programu (audyt ER-13): Szybki kreator mapy (zalecany) albo okno główne.
''' Kiedy okno się pokazuje, decyduje <see cref="WyborStartu.CzyPokazac"/>. Kontrolki powstają w kodzie, a układ
''' (TableLayoutPanel, AutoSize) bierze rozmiary z czcionki, więc okno dobrze wygląda przy każdym skalowaniu ekranu.
''' </summary>
Public Class FormWyborStartu
    Inherits Form

    Private ReadOnly _chkNiePokazuj As New CheckBox With {.Name = "chkNiePokazuj", .AutoSize = True,
        .Text = "Nie pokazuj ponownie (zmienisz to w menu Pomoc → Sposób pracy przy starcie…)"}

    ''' <summary>Sposób pracy wybrany przyciskiem; zamknięcie okna krzyżykiem albo Esc - okno główne.</summary>
    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public Property Wybor As SposobPracy = SposobPracy.OknoGlowne

    <System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)>
    Public ReadOnly Property NiePokazujPonownie As Boolean
        Get
            Return _chkNiePokazuj.Checked
        End Get
    End Property

    ''' <param name="niePokazujPonownie">Początkowy stan pola (z menu Pomoc - bieżące ustawienie).</param>
    Public Sub New(Optional niePokazujPonownie As Boolean = False)
        Text = "MapoTero - jak chcesz pracować?"
        Font = New Font("Segoe UI", 9.0!)
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = False
        ShowInTaskbar = False
        StartPosition = FormStartPosition.CenterParent
        AutoScaleMode = AutoScaleMode.Font
        AutoSize = True
        AutoSizeMode = AutoSizeMode.GrowAndShrink
        KeyPreview = True
        _chkNiePokazuj.Checked = niePokazujPonownie

        Dim odstep = Font.Height \ 2
        Dim uklad As New TableLayoutPanel With {.AutoSize = True, .AutoSizeMode = AutoSizeMode.GrowAndShrink, .ColumnCount = 1,
                                                .Padding = New Padding(odstep * 2), .Dock = DockStyle.Fill}
        Dim naglowek As New Label With {.AutoSize = True, .Text = "Jak chcesz zacząć?", .Font = New Font(Font.FontFamily, 12.0!, FontStyle.Bold),
                                        .Margin = New Padding(0, 0, 0, odstep)}
        uklad.Controls.Add(naglowek)
        Dim szerokosc = Font.Height * 32

        Dim btnKreator = PrzyciskWyboru("btnStartKreator", "Szybki kreator mapy (zalecany)",
            "Wybierasz cel (telefon, Garmin, wydruk PDF, CAD), obszar i gotowy styl mapy, a program sam pobiera i zapisuje plik. " &
            "Nie trzeba znać serwerów ani układów współrzędnych.", szerokosc, SposobPracy.Kreator)
        StylOkien.StylGlownegoPrzycisku(btnKreator)
        uklad.Controls.Add(btnKreator)
        Dim btnOkno = PrzyciskWyboru("btnStartOknoGlowne", "Okno główne (tryb zaawansowany)",
            "Sam wybierasz warstwy z katalogu, zaznaczasz obszar i pobierasz segmenty, a potem eksportujesz mapę " &
            "do wybranego formatu. Kreator jest też dostępny na pasku narzędzi.", szerokosc, SposobPracy.OknoGlowne)
        uklad.Controls.Add(btnOkno)

        _chkNiePokazuj.Margin = New Padding(0, odstep, 0, 0)
        uklad.Controls.Add(_chkNiePokazuj)
        Controls.Add(uklad)
        AcceptButton = btnKreator

        AddHandler KeyDown, Sub(s, e)
                                If e.KeyCode = Keys.Escape Then
                                    Wybor = SposobPracy.OknoGlowne
                                    DialogResult = DialogResult.Cancel
                                End If
                            End Sub
    End Sub

    Private Function PrzyciskWyboru(nazwa As String, tytul As String, opis As String, szerokosc As Integer, sposob As SposobPracy) As Button
        ' Przycisk nie zawija tekstu przy AutoSize, więc wysokość liczy się z tekstu zawiniętego do stałej szerokości
        ' (czcionką pogrubioną, bo główny przycisk ją dostaje).
        Dim wewnatrz = szerokosc - Font.Height * 2
        Dim tekst = tytul & vbCrLf & opis
        Using pogrubiona As New Font(Font, FontStyle.Bold)
            Dim wys = TextRenderer.MeasureText(tekst, pogrubiona, New Size(wewnatrz, 0), TextFormatFlags.WordBreak).Height
            Dim btn As New Button With {.Name = nazwa, .Text = tekst, .TextAlign = ContentAlignment.MiddleLeft,
                                        .Size = New Size(szerokosc, wys + Font.Height * 2),
                                        .Padding = New Padding(Font.Height \ 2), .Margin = New Padding(0, 0, 0, Font.Height \ 2),
                                        .AccessibleName = tytul, .AccessibleDescription = opis}
            AddHandler btn.Click, Sub()
                                      Wybor = sposob
                                      DialogResult = DialogResult.OK
                                  End Sub
            Return btn
        End Using
    End Function

End Class
