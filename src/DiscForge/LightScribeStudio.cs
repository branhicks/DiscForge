using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace DiscForge;

public sealed class LightScribeStudio : Window
{
    private BitmapSource? source;
    private readonly ImageBrush artwork = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Slider contrast = new() { Minimum = 0.5, Maximum = 2, Value = 1, TickFrequency = 0.1 };
    private readonly Slider darkness = new() { Minimum = -0.3, Maximum = 0.3, Value = 0, TickFrequency = 0.05 };
    private BitmapSource? rendered;
    public LightScribeStudio()
    {
        Title = "DiscForge / LightScribe Studio";
        Width = 900; Height = 680; MinWidth = 700; MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(20,23,29));
        Foreground = Brushes.WhiteSmoke;
        var grid = new Grid { Margin = new Thickness(24) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(280) });
        var left = new StackPanel();
        left.Children.Add(new TextBlock { Text = "LIGHTSCRIBE STUDIO", FontSize = 28, Foreground = Brushes.Goldenrod, FontWeight = FontWeights.Bold });
        left.Children.Add(new TextBlock { Text = "Grayscale artwork preview / label side", Margin = new Thickness(0,8,0,16) });
        var disc = new Grid { Width = 440, Height = 440, HorizontalAlignment = HorizontalAlignment.Center };
        disc.Children.Add(new Ellipse { Fill = Brushes.DarkGray, Stroke = Brushes.Goldenrod, StrokeThickness = 2 });
        disc.Children.Add(new Ellipse { Fill = artwork, Margin = new Thickness(4) });
        disc.Children.Add(new Ellipse { Width = 106, Height = 106, Fill = Background, Stroke = Brushes.Goldenrod, StrokeThickness = 1 });
        left.Children.Add(new Viewbox { MaxHeight = 440, Child = disc });
        left.Children.Add(new TextBlock { Text = "Illustrative preview only. Actual writable boundaries depend on media and driver.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,0) });
        grid.Children.Add(left);
        var right = new StackPanel { Margin = new Thickness(20,0,0,0) };
        Grid.SetColumn(right,1); grid.Children.Add(right);
        right.Children.Add(ActionButton("IMPORT LABEL IMAGE", Import));
        right.Children.Add(new TextBlock { Text = "CONTRAST", Margin = new Thickness(0,16,0,6) });
        right.Children.Add(contrast);
        right.Children.Add(new TextBlock { Text = "DARKNESS", Margin = new Thickness(0,16,0,6) });
        right.Children.Add(darkness);
        right.Children.Add(ActionButton("EXPORT GRAYSCALE PNG", Export));
        right.Children.Add(new Button { Content = "RECORD LABEL (NOT VALIDATED)", IsEnabled = false, Margin = new Thickness(0,18,0,8), Padding = new Thickness(10) });
        right.Children.Add(status);
        status.Text = "No laser commands enabled. Import your artwork to begin.";
        contrast.ValueChanged += (_,_) => Render();
        darkness.ValueChanged += (_,_) => Render();
        Content = grid;
    }
    private static Button ActionButton(string name, RoutedEventHandler action)
    {
        var button = new Button { Content = name, Background = Brushes.Goldenrod, Foreground = Brushes.Black, Padding = new Thickness(10), Margin = new Thickness(0,6,0,6) };
        button.Click += action; return button;
    }
    private void Import(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 1600; bitmap.UriSource = new Uri(dialog.FileName); bitmap.EndInit();
            source = new FormatConvertedBitmap(bitmap, PixelFormats.Gray8, null, 0);
            Render();
            status.Text = System.IO.Path.GetFileName(dialog.FileName) + " loaded. No disc written.";
        }
        catch (Exception ex) { status.Text = ex.Message; }
    }
    private void Render()
    {
        if (source == null) return;
        int w = source.PixelWidth, h = source.PixelHeight;
        byte[] pixels = new byte[checked(w*h)];
        source.CopyPixels(pixels,w,0);
        for(int i=0;i<pixels.Length;i++)
            pixels[i]=(byte)Math.Clamp((pixels[i]-127.5)*contrast.Value+127.5-darkness.Value*255,0,255);
        rendered = BitmapSource.Create(w,h,96,96,PixelFormats.Gray8,null,pixels,w);
        artwork.ImageSource = rendered;
    }
    private void Export(object sender, RoutedEventArgs e)
    {
        if(rendered == null) { status.Text = "Import artwork first."; return; }
        var dialog = new SaveFileDialog { Filter = "PNG image|*.png", FileName = "LightScribe-Label.png" };
        if(dialog.ShowDialog(this)!=true)return;
        try {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rendered));
            using var stream = File.Create(dialog.FileName); encoder.Save(stream);
            status.Text = "Grayscale label exported. Original image unchanged.";
        } catch(Exception ex) { status.Text = ex.Message; }
    }
}
