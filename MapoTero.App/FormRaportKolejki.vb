'Copyright (C) <2026>  pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Option Strict On
Option Explicit On
Option Infer On

Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports MapoTero.Core

''' <summary>Okno zbiorczego raportu wyników po zakończeniu lub przerwaniu kolejki.</summary>
Friend NotInheritable Class FormRaportKolejki
    Inherits Form

    Private ReadOnly _raport As RaportZbiorczyKolejki
    Private ReadOnly _txtRaport As New TextBox() With {
        .Multiline = True,
        .ReadOnly = True,
        .ScrollBars = ScrollBars.Vertical,
        .Dock = DockStyle.Fill,
        .Font = New Font("Consolas", 9.5F)
    }
    Private ReadOnly _btnKopiuj As New Button() With {.Text = "Kopiuj raport", .AutoSize = True}
    Private ReadOnly _btnPonowNieudane As New Button() With {.Text = "Ponów nieudane", .AutoSize = True}
    Private ReadOnly _btnZamknij As New Button() With {.Text = "Zamknij", .AutoSize = True, .DialogResult = DialogResult.OK}

    Public Event PonowNieudaneKlikniete As EventHandler

    Friend Sub New(raport As RaportZbiorczyKolejki)
        If raport Is Nothing Then Throw New ArgumentNullException(NameOf(raport))
        _raport = raport

        Text = "Podsumowanie kolejki zadań"
        StartPosition = FormStartPosition.CenterParent
        MinimumSize = New Size(480, 340)
        Size = New Size(560, 420)

        Dim panelDolny As New FlowLayoutPanel() With {
            .Dock = DockStyle.Bottom,
            .FlowDirection = FlowDirection.RightToLeft,
            .AutoSize = True,
            .Padding = New Padding(10)
        }
        panelDolny.Controls.Add(_btnZamknij)
        panelDolny.Controls.Add(_btnKopiuj)
        panelDolny.Controls.Add(_btnPonowNieudane)

        _btnPonowNieudane.Enabled = (_raport.Bledy > 0 OrElse _raport.WymagajaDecyzji > 0 OrElse _raport.Wstrzymane > 0)
        _txtRaport.Text = GeneratorRaportuKolejki.FormatujTekst(_raport)

        Controls.Add(_txtRaport)
        Controls.Add(panelDolny)
        AcceptButton = _btnZamknij
        StylOkien.StylDialogu(Me)
        'pole tekstowe z fokusem po otwarciu okna zaznacza cały raport
        ActiveControl = _btnZamknij

        AddHandler _btnKopiuj.Click, Sub()
                                         Clipboard.SetText(_txtRaport.Text)
                                         MessageBox.Show(Me, "Raport został skopiowany do schowka.", "Kolejka zadań", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                     End Sub
        AddHandler _btnPonowNieudane.Click, Sub()
                                                RaiseEvent PonowNieudaneKlikniete(Me, EventArgs.Empty)
                                                Close()
                                            End Sub
    End Sub

End Class
