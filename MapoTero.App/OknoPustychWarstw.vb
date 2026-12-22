Imports MapoTero.Core

''' <summary>
''' Pytanie przed scaleniem lub eksportem, gdy w części segmentów podkład lub cieniowanie pozostało puste mimo
''' rund ponawiania (<see cref="PustaWarstwa"/>). Program nie zakłada braku danych na serwerze: pusty obraz
''' TOPO_SERIA okazał się chwilowy, a to samo zapytanie powtórzone później dało pełną mapę.
''' </summary>
Friend NotInheritable Class OknoPustychWarstw
    Private Sub New()
    End Sub

    ''' <summary>Pokazuje listę pustych warstw. Zwraca True, gdy użytkownik wybrał „Ponów jeszcze raz”.</summary>
    Public Shared Function CzyPonowic(wlasciciel As IWin32Window, lista As IList(Of PustaWarstwaSegmentu)) As Boolean
        If lista Is Nothing OrElse lista.Count = 0 Then Return False
        Dim ponow As New TaskDialogButton("Ponów jeszcze raz")
        Dim scal As New TaskDialogButton("Scal mimo to")
        Dim strona As New TaskDialogPage With {
            .Caption = "Puste warstwy w segmentach",
            .Heading = "Serwer zwrócił pusty obraz części warstw",
            .Text = PustaWarstwa.Opis(lista) & vbCrLf & vbCrLf &
                    "Program ponawiał te segmenty kilka razy z rosnącą przerwą. Pustka bywa chwilowa: serwery Geoportalu " &
                    "potrafią odesłać pusty obraz dla obszaru z danymi, a kilka minut później pełną mapę. " &
                    "Wybierz „Scal mimo to" & ChrW(&H201D) & ", jeśli obszar wychodzi poza zasięg mapy - wtedy w tych segmentach widać tylko pozostałe warstwy.",
            .Icon = TaskDialogIcon.Warning,
            .AllowCancel = False}
        strona.Buttons.Add(ponow)
        strona.Buttons.Add(scal)
        strona.DefaultButton = ponow
        Return TaskDialog.ShowDialog(wlasciciel, strona) Is ponow
    End Function

    ''' <summary>
    ''' Po „Ponów jeszcze raz” dla sesji, która nie jest wczytana w oknie głównym. Okno eksportu otwarte z biblioteki map
    ''' i z eksportu do CAD zamykało się wtedy bez słowa, a segmenty nie były pobierane.
    ''' </summary>
    Public Shared Sub PokazJakPonowic(wlasciciel As IWin32Window, folder As String)
        If String.IsNullOrEmpty(folder) Then Exit Sub
        MessageBox.Show(wlasciciel, "Wczytaj sesję z folderu " & folder & " w oknie głównym i użyj przycisku pobierania - program złoży od nowa segmenty z pustą warstwą.",
                        "Puste warstwy", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub
End Class
