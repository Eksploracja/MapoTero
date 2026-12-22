'Copyright (C) <2026> pajakt, Kazimierz Niecikowski
'This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License
'as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.

Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Imports MapoTero.Core
Imports Xunit

Public Class KatalogWarstwPlikiStanuTesty

    ''' <summary>Puste menu dostaje od WinForms Cancel=True, więc pierwsze kliknięcie nie pokazywało niczego. Test nie pokazuje menu.</summary>
    <Fact>
    Public Sub MenuBudowanePrzyOtwarciu_PierwszeKliknieciePokazujeMenu()
        Dim anulowane As Boolean = True
        Dim blad As Exception = Nothing
        Dim watek As New Thread(
            Sub()
                Try
                    Using menu = MapoTero.MenuBudowanePrzyOtwarciu.Utworz(
                        Sub(s, e)
                            anulowane = e.Cancel
                            e.Cancel = True
                        End Sub)
                        menu.Show(0, 0)
                    End Using
                Catch ex As Exception
                    blad = ex
                End Try
            End Sub)
        watek.SetApartmentState(ApartmentState.STA)
        watek.Start()
        watek.Join()
        Assert.Null(blad)
        Assert.False(anulowane)
    End Sub

    <Fact>
    Public Sub StaryPlikKtoregoNieDaSiePrzeniesc_JestNadalUzywany()
        Dim folder = Path.Combine(Path.GetTempPath(), "MapoTeroTesty_" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(folder)
        Dim stareDane = Program.FolderDanych
        Try
            Program.FolderDanych = folder
            Dim stary = Path.Combine(folder, UlubioneWarstwy.NazwaPliku)
            File.WriteAllText(stary, "{ ""Wersja"": 1, ""Pozycje"": [] }")
            Using New FileStream(stary, FileMode.Open, FileAccess.Read, FileShare.Read)
                Assert.Equal(stary, Program.SciezkaPlikuStanu(UlubioneWarstwy.NazwaPliku))
            End Using
            Dim docelowy = Path.Combine(folder, "dane", UlubioneWarstwy.NazwaPliku)
            Assert.Equal(docelowy, Program.SciezkaPlikuStanu(UlubioneWarstwy.NazwaPliku))
            Assert.True(File.Exists(docelowy))
            Assert.False(File.Exists(stary))
        Finally
            Program.FolderDanych = stareDane
            Directory.Delete(folder, recursive:=True)
        End Try
    End Sub

End Class
