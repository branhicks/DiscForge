using System;
using System.Diagnostics;
using System.Windows;
namespace DiscForge;
public partial class MainWindow
{
    private void Donate_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("https://paypal.me/branhicks6449") { UseShellExecute = true }); }
        catch (Exception ex) { StatusText.Text = "Could not open donation link: " + ex.Message; }
    }
}
