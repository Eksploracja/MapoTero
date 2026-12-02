Imports System.Globalization

''' <summary>Siatka w metrach. Początek oznacza środek pola 01-01.</summary>
Public NotInheritable Class SiatkaHeksagonalna
    Public ReadOnly Property Poczatkowy As PunktXY
    Public ReadOnly Property Rozstaw As Double
    Public ReadOnly Property WierzcholekUGory As Boolean

    Private ReadOnly _promien As Double
    Private ReadOnly _skokKolumn As Double
    Private ReadOnly _skokWierszy As Double
    Private ReadOnly _naroza As PunktXY()

    Public Sub New(poczatkowy As PunktXY, rozstaw As Double, wierzcholekUGory As Boolean)
        If Not Double.IsFinite(rozstaw) OrElse rozstaw <= 0 OrElse
            Not Double.IsFinite(poczatkowy.X) OrElse Not Double.IsFinite(poczatkowy.Y) Then
            Throw New ArgumentException("Nieprawidłowy początek lub rozstaw siatki heksagonalnej.")
        End If
        Me.Poczatkowy = poczatkowy
        Me.Rozstaw = rozstaw
        Me.WierzcholekUGory = wierzcholekUGory
        _promien = rozstaw / Math.Sqrt(3)
        _skokKolumn = If(wierzcholekUGory, rozstaw, _promien * 1.5)
        _skokWierszy = If(wierzcholekUGory, _promien * 1.5, rozstaw)
        _naroza = Enumerable.Range(0, 6).Select(
            Function(i)
                Dim kat = i * Math.PI / 3 + If(wierzcholekUGory, Math.PI / 6, 0)
                Return New PunktXY(_promien * Math.Sin(kat), _promien * Math.Cos(kat))
            End Function).ToArray()
    End Sub

    Public Function Srodek(kolumna As Integer, wiersz As Integer) As PunktXY
        Dim przesunietyWiersz = If(WierzcholekUGory, CDbl(wiersz), wiersz + (kolumna And 1) / 2.0)
        Dim przesunietaKolumna = If(WierzcholekUGory, kolumna + (wiersz And 1) / 2.0, CDbl(kolumna))
        Return New PunktXY(Poczatkowy.X - przesunietyWiersz * _skokWierszy,
                           Poczatkowy.Y + przesunietaKolumna * _skokKolumn)
    End Function

    Public Function Naroznik(srodekPola As PunktXY, indeks As Integer) As PunktXY
        Return New PunktXY(srodekPola.X + _naroza(indeks).X, srodekPola.Y + _naroza(indeks).Y)
    End Function

    Public Function PoleEtykiety(srodekPola As PunktXY) As PunktXY
        Return New PunktXY(srodekPola.X + Rozstaw * 0.28, srodekPola.Y)
    End Function

    Public Shared Function Etykieta(kolumna As Integer, wiersz As Integer) As String
        Return (CLng(kolumna) + 1).ToString("D2", CultureInfo.InvariantCulture) & "-" &
               (CLng(wiersz) + 1).ToString("D2", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Zakres kandydatów z zapasem na przesunięcie i pola przecięte przez ramkę.</summary>
    Public Function ZakresIndeksow(zasieg As Zasieg) As (Lewa As Integer, Prawa As Integer, Gora As Integer, Dol As Integer)
        Dim lewa = Math.Floor((zasieg.YLewy - Poczatkowy.Y - _promien) / _skokKolumn - 0.5)
        Dim prawa = Math.Ceiling((zasieg.YPrawy - Poczatkowy.Y + _promien) / _skokKolumn)
        Dim gora = Math.Floor((Poczatkowy.X - zasieg.XGora - _promien) / _skokWierszy - 0.5)
        Dim dol = Math.Ceiling((Poczatkowy.X - zasieg.XDol + _promien) / _skokWierszy)
        If Not Double.IsFinite(lewa + prawa + gora + dol) OrElse
            Math.Max(Math.Abs(lewa), Math.Abs(prawa)) >= Integer.MaxValue OrElse
            Math.Max(Math.Abs(gora), Math.Abs(dol)) >= Integer.MaxValue OrElse
            (prawa - lewa + 1) * (dol - gora + 1) > 100000 Then
            Throw New ArgumentException("Zbyt gęsta siatka heksagonalna dla tego obszaru. Zwiększ rozstaw heksów.")
        End If
        Return (CInt(lewa), CInt(prawa), CInt(gora), CInt(dol))
    End Function
End Class
