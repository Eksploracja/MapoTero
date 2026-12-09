'Copyright (C) <2026>  MapoTero
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.Drawing
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

''' <summary>Okno wyboru sposobu pracy przy starcie i zakładki okna dodawania serwera (katalog / własny adres URL).</summary>
<Collection("OknaKreatora")>
<Trait("Kategoria", "UI")>
Public Class WyborStartuOknaTesty

    <Fact>
    Public Sub FormWyborStartu_PrzyciskKreatoraUstawiaWyborIZamykaOkno()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Using f As New MapoTero.FormWyborStartu(niePokazujPonownie:=True)
                    OknoTestowe.Pokaz(f)
                    Application.DoEvents()
                    Assert.True(f.NiePokazujPonownie)
                    Dim kreator = DirectCast(f.Controls.Find("btnStartKreator", True)(0), Button)
                    Dim okno = DirectCast(f.Controls.Find("btnStartOknoGlowne", True)(0), Button)
                    ' przyciski mieszczą się w oknie i nie nachodzą na siebie
                    Assert.False(kreator.Bounds.IntersectsWith(okno.Bounds))
                    Assert.True(f.ClientRectangle.Contains(f.RectangleToClient(okno.Parent.RectangleToScreen(okno.Bounds))))
                    kreator.PerformClick()
                    Assert.Equal(SposobPracy.Kreator, f.Wybor)
                    Assert.Equal(DialogResult.OK, f.DialogResult)
                End Using
            End Sub)
    End Sub

    <Fact>
    Public Sub FormDodajSerwer_ZakladkaAdresuPrzekazujeAdresDoKrokuWarstw()
        OknoTestowe.WykonywajNaSta(
            Sub()
                Using f As New MapoTero.FormDodajSerwer()
                    OknoTestowe.Pokaz(f)
                    Application.DoEvents()
                    Dim zakladki = DirectCast(f.Controls.Find("tabZrodloUslugi", True)(0), TabControl)
                    Assert.Equal(2, zakladki.TabCount)
                    Assert.StartsWith("Katalog usług publicznych", zakladki.TabPages(0).Text)
                    zakladki.SelectedIndex = 1
                    Application.DoEvents()
                    Dim txt = DirectCast(f.Controls.Find("txtWlasnyAdres", True)(0), TextBox)
                    Dim dalej = DirectCast(f.Controls.Find("btnDalejAdres", True)(0), Button)
                    Assert.False(dalej.Enabled)
                    txt.Text = "https://example.invalid/wms"
                    Assert.True(dalej.Enabled)
                    Assert.Same(dalej, f.AcceptButton)
                    ' bez kliknięcia „Dalej” - test nie łączy się z siecią
                    f.Close()
                End Using
            End Sub)
    End Sub

End Class
