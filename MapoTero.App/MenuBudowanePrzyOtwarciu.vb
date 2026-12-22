'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.ComponentModel
Imports System.Windows.Forms

''' <summary>Menu podręczne, którego pozycje powstają dopiero w zdarzeniu Opening.</summary>
Public NotInheritable Class MenuBudowanePrzyOtwarciu

    Private Sub New()
    End Sub

    Public Shared Function Utworz(budowa As CancelEventHandler) As ContextMenuStrip
        Dim menu As New ContextMenuStrip()
        AddHandler menu.Opening,
            Sub(s, e)
                ' WinForms ustawia Cancel=True, gdy menu jest jeszcze puste, więc pierwsze kliknięcie nie pokazywało niczego
                e.Cancel = False
                budowa(s, e)
            End Sub
        Return menu
    End Function

End Class
