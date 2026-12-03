'Copyright (C) <2026>  pajakt
'
'This program is free software: you can redistribute it and/or modify
'it under the terms of the GNU General Public License as published by
'the Free Software Foundation, either version 3 of the License, or
'(at your option) any later version.

Option Strict On
Option Explicit On

Imports System.Collections.Generic

''' <summary>
''' Przycinanie odcinków i łamanych do prostokąta (algorytm Lianga-Barsky'ego). Ślad GPX/KML rysowany na stronie
''' Atlasu lub w pasie arkusza ma punkty daleko poza obrazem; GDI+ zgłasza wtedy błąd przepełnienia, a odrzucanie
''' takich punktów gubiło odcinki przechodzące przez obraz (MT-041, MT-060).
''' </summary>
Public Module PrzycinanieOdcinkow

    ''' <summary>Przycina odcinek do prostokąta; False - odcinek leży całkowicie poza prostokątem.</summary>
    Public Function Przytnij(ByRef x1 As Double, ByRef y1 As Double, ByRef x2 As Double, ByRef y2 As Double,
                             xMin As Double, yMin As Double, xMax As Double, yMax As Double) As Boolean
        If Not (Double.IsFinite(x1) AndAlso Double.IsFinite(y1) AndAlso Double.IsFinite(x2) AndAlso Double.IsFinite(y2)) Then Return False
        If Not (Double.IsFinite(xMin) AndAlso Double.IsFinite(yMin) AndAlso Double.IsFinite(xMax) AndAlso Double.IsFinite(yMax)) OrElse
           xMin > xMax OrElse yMin > yMax Then Return False
        Dim dx = x2 - x1, dy = y2 - y1
        If Not (Double.IsFinite(dx) AndAlso Double.IsFinite(dy)) Then Return False
        Dim t0 As Double = 0, t1 As Double = 1
        Dim p() As Double = {-dx, dx, -dy, dy}
        Dim q() As Double = {x1 - xMin, xMax - x1, y1 - yMin, yMax - y1}
        For i = 0 To 3
            If p(i) = 0 Then
                If q(i) < 0 Then Return False
            Else
                Dim t = q(i) / p(i)
                If p(i) < 0 Then
                    If t > t1 Then Return False
                    If t > t0 Then t0 = t
                Else
                    If t < t0 Then Return False
                    If t < t1 Then t1 = t
                End If
            End If
        Next
        ' koniec wewnątrz prostokąta zostaje bez przeliczenia - x1 + 1.0 * (x2 - x1) różni się czasem od x2 ostatnim
        ' bitem, a PrzytnijLamana porównuje dokładnie i dzieliła wtedy ciągły ślad na części (MT-BUG-002)
        Dim nx1 = x1 + t0 * dx, ny1 = y1 + t0 * dy
        Dim nx2 = x1 + t1 * dx, ny2 = y1 + t1 * dy
        If t1 < 1 Then x2 = nx2 : y2 = ny2
        If t0 > 0 Then x1 = nx1 : y1 = ny1
        Return True
    End Function

    ''' <summary>
    ''' Części łamanej leżące w prostokącie. Punkt niepoprawny (NaN, nieskończoność) przerywa łamaną;
    ''' każda zwrócona część ma co najmniej 2 punkty.
    ''' </summary>
    Public Function PrzytnijLamana(punkty As IList(Of (X As Double, Y As Double)),
                                   xMin As Double, yMin As Double, xMax As Double, yMax As Double) As List(Of List(Of (X As Double, Y As Double)))
        Dim wynik As New List(Of List(Of (X As Double, Y As Double)))
        If punkty Is Nothing OrElse punkty.Count < 2 Then Return wynik
        Dim biezaca As List(Of (X As Double, Y As Double)) = Nothing
        Dim zamknij = Sub()
                          If biezaca IsNot Nothing AndAlso biezaca.Count >= 2 Then wynik.Add(biezaca)
                          biezaca = Nothing
                      End Sub
        For i = 1 To punkty.Count - 1
            Dim x1 = punkty(i - 1).X, y1 = punkty(i - 1).Y, x2 = punkty(i).X, y2 = punkty(i).Y
            If Not Przytnij(x1, y1, x2, y2, xMin, yMin, xMax, yMax) Then
                zamknij()
                Continue For
            End If
            Dim weszlo = x1 <> punkty(i - 1).X OrElse y1 <> punkty(i - 1).Y
            If biezaca Is Nothing OrElse weszlo Then
                zamknij()
                biezaca = New List(Of (X As Double, Y As Double)) From {(x1, y1)}
            End If
            biezaca.Add((x2, y2))
            If x2 <> punkty(i).X OrElse y2 <> punkty(i).Y Then zamknij()
        Next
        zamknij()
        Return wynik
    End Function

End Module
