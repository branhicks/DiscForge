using System.Windows;
namespace DiscForge;
public partial class MainWindow
{
    private void LightScribe_Click(object sender, RoutedEventArgs e)
    {
        new LightScribeStudio { Owner = this }.ShowDialog();
    }
}
