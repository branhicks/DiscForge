using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace DiscForge;
public partial class MainWindow
{
    private void Agreement_Click(object sender, RoutedEventArgs e) => ShowLegal("User Agreement", "USER-AGREEMENT.txt");
    private void Privacy_Click(object sender, RoutedEventArgs e) => ShowLegal("Privacy Notice", "PRIVACY.txt");
    private void Notices_Click(object sender, RoutedEventArgs e) => ShowLegal("Third-Party Notices", "THIRD-PARTY.txt");
    private void ShowLegal(string title, string file)
    {
        try {
            var content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Legal",file));
            var box = new TextBox { Text = content, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Background = new SolidColorBrush(Color.FromRgb(32,36,44)), Foreground = Brushes.WhiteSmoke, Padding = new Thickness(18), FontSize = 14 };
            new Window { Title = "DiscForge / " + title, Owner = this, Width = 740, Height = 600, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = box }.ShowDialog();
        } catch(Exception ex) { StatusText.Text = "Legal document unavailable: " + ex.Message; }
    }
}
