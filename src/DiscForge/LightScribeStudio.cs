using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace DiscForge;

public sealed partial class LightScribeStudio : Window
{
    private BitmapSource? source;
    private readonly ImageBrush artwork = new() { Stretch = Stretch.Uniform };
    private readonly TextBlock status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Slider contrast = new() { Minimum = 0.5, Maximum = 2, Value = 1, TickFrequency = 0.1 };
    private readonly Slider darkness = new() { Minimum = -0.3, Maximum = 0.3, Value = 0, TickFrequency = 0.05 };
    private BitmapSource? rendered;
    private readonly Slider gamma = new() { Minimum = 0.4, Maximum = 2.5, Value = 1 };
    private readonly CheckBox invert = new() { Content = "Invert engraving tones", Foreground = Brushes.WhiteSmoke };
    private readonly ComboBox rotation = new() { ItemsSource = new[] { "0 degrees", "90 degrees", "180 degrees", "270 degrees" }, SelectedIndex = 0 };
    private readonly CheckBox mirror = new() { Content = "Mirror horizontally", Foreground = Brushes.WhiteSmoke };
    private readonly ComboBox media = new() { ItemsSource = new[] { "Grayscale", "Gold", "Red", "Blue", "Orange", "Yellow", "Green" }, SelectedIndex = 0 };
    private readonly TextBlock hardware = new() { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightSkyBlue };
    private bool querying;
    public LightScribeStudio()
    {
        Title = "DiscForge / LightScribe Studio";
        Width = 1050; Height = 780; MinWidth = 700; MinHeight = 560;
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
        var scroll = new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; Grid.SetColumn(scroll,1); grid.Children.Add(scroll);
        right.Children.Add(ActionButton("IMPORT LABEL IMAGE", Import));
        right.Children.Add(new TextBlock { Text = "CONTRAST", Margin = new Thickness(0,16,0,6) });
        right.Children.Add(contrast);
        right.Children.Add(new TextBlock { Text = "DARKNESS", Margin = new Thickness(0,16,0,6) });
        right.Children.Add(darkness);
                right.Children.Add(new TextBlock { Text = "GAMMA", Margin = new Thickness(0,16,0,6) });
        right.Children.Add(gamma);
        right.Children.Add(invert);
        right.Children.Add(mirror);
        right.Children.Add(new TextBlock { Text = "ROTATION", Margin = new Thickness(0,10,0,6) });
        right.Children.Add(rotation);
        right.Children.Add(new TextBlock { Text = "MEDIA COLOR (PREVIEW ONLY)", Margin = new Thickness(0,10,0,6) });
        right.Children.Add(media);
        right.Children.Add(ActionButton("RESET ARTWORK ADJUSTMENTS", (_,_) => { contrast.Value=1; darkness.Value=0; gamma.Value=1; invert.IsChecked=false; mirror.IsChecked=false; rotation.SelectedIndex=0; media.SelectedIndex=0; Render(); }));
        right.Children.Add(ActionButton("EXPORT GRAYSCALE PNG", Export));
        right.Children.Add(ActionButton("REFRESH RECORDER STATUS", async (_,_) => await RefreshHardware()));
        right.Children.Add(hardware); AddRecorderControls(right);
        right.Children.Add(ActionButton("COMPATIBILITY PRINT OPTIONS", PrintOptions));
        right.Children.Add(status);
        status.Text = "Import artwork and select a recorder. Native engraving remains experimental; compatibility print options are available.";
        contrast.ValueChanged += (_,_) => Render();
        darkness.ValueChanged += (_,_) => Render();
                gamma.ValueChanged += (_,_) => Render();
        invert.Checked += (_,_) => Render(); invert.Unchecked += (_,_) => Render();
        mirror.Checked += (_,_) => Render(); mirror.Unchecked += (_,_) => Render();
        rotation.SelectionChanged += (_,_) => Render();
        media.SelectionChanged += (_,_) => Render();
        Content = grid;
        Loaded += async (_,_) => await RefreshHardware();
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
                    {
            double tone = Math.Clamp((pixels[i]-127.5)*contrast.Value+127.5-darkness.Value*255,0,255)/255.0;
            tone = Math.Pow(tone,1.0/gamma.Value);
            pixels[i]=(byte)Math.Round(255*(invert.IsChecked==true ? 1-tone : tone));
        }
        rendered = BitmapSource.Create(w,h,96,96,PixelFormats.Gray8,null,pixels,w);
                var transform = new TransformGroup();
        if(mirror.IsChecked==true) transform.Children.Add(new ScaleTransform(-1,1));
        if(rotation.SelectedIndex>0) transform.Children.Add(new RotateTransform(rotation.SelectedIndex*90));
        rendered = new TransformedBitmap(rendered,transform);
        if(media.SelectedIndex <= 0) { artwork.ImageSource = rendered; return; }
        var colors = new[] { Colors.White, Color.FromRgb(207,177,100), Color.FromRgb(226,111,132), Color.FromRgb(110,180,222), Color.FromRgb(231,151,89), Color.FromRgb(231,211,93), Color.FromRgb(133,188,102) };
        var tint=colors[media.SelectedIndex];
        int rw=rendered.PixelWidth,rh=rendered.PixelHeight;
        var gray=new FormatConvertedBitmap(rendered,PixelFormats.Gray8,null,0);
        byte[] tones=new byte[checked(rw*rh)]; gray.CopyPixels(tones,rw,0);
        byte[] rgb=new byte[checked(rw*rh*3)];
        for(int i=0;i<tones.Length;i++) { rgb[i*3]=(byte)(tint.B*tones[i]/255); rgb[i*3+1]=(byte)(tint.G*tones[i]/255); rgb[i*3+2]=(byte)(tint.R*tones[i]/255); }
        artwork.ImageSource=BitmapSource.Create(rw,rh,96,96,PixelFormats.Bgr24,null,rgb,rw*3);
    }
    private async System.Threading.Tasks.Task RefreshHardware()
    {
        if(querying)return;
        querying=true;hardware.Text="Checking LightScribe recorder...";
        try {
            var info = new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"SysWOW64","WindowsPowerShell","v1.0","powershell.exe")) { UseShellExecute=false, CreateNoWindow=true, RedirectStandardOutput=true, RedirectStandardError=true };
            foreach(var arg in new[]{"-NoProfile","-NonInteractive","-File",System.IO.Path.Combine(AppContext.BaseDirectory,"Bridge","LightScribeProbe.ps1"),"-Mode","drives"}) info.ArgumentList.Add(arg);
            using var process=System.Diagnostics.Process.Start(info) ?? throw new InvalidOperationException("Unable to launch recorder probe");
            var output=process.StandardOutput.ReadToEndAsync(); var error=process.StandardError.ReadToEndAsync();
            using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
            try { await process.WaitForExitAsync(timeout.Token); } catch(OperationCanceledException) { try{process.Kill(true);}catch{} throw new TimeoutException("Recorder query timed out"); }
            if(process.ExitCode!=0)throw new InvalidOperationException((await error).Trim());
            using var data=System.Text.Json.JsonDocument.Parse(await output);
            var lines=new System.Collections.Generic.List<string>();
            PopulateRecorders(data.RootElement); foreach(var drive in data.RootElement.EnumerateArray()) lines.Add(drive.GetProperty("path").GetString()+": "+drive.GetProperty("name").GetString()+" / "+(drive.GetProperty("state").GetInt32()==0?"Available (media not verified)":"Unavailable or busy"));
            hardware.Text=lines.Count==0?"No LightScribe drives detected":string.Join(Environment.NewLine,lines);
        } catch(Exception ex){recorders.Items.Clear(); hardware.Text="Recorder check: "+ex.Message;} finally{querying=false;}
    }
    private void PrintOptions(object sender, RoutedEventArgs e)
    {
        if (rendered == null) { status.Text = "Import artwork first."; return; }
        if (rendered.PixelWidth != rendered.PixelHeight) { status.Text = "A square full-disc image is required for this initial recording workflow."; return; }
        if (MessageBox.Show(this, "Open LightScribe print options? Check the selected drive, label-side orientation and preview before pressing Print. Engraving is permanent. Existing labels cannot be erased.", "LightScribe", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK) return;
        string? temporary = null;
        try {
            if (LightScribeRuntime.FindPrintDialog() == null) throw new InvalidOperationException("Install LightScribe System Software first.");
            temporary = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_" + Guid.NewGuid().ToString("N") + ".bmp");
            var bitmap = new FormatConvertedBitmap(rendered, PixelFormats.Bgr24, null, 0);
            var encoder = new BmpBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = new FileStream(temporary, FileMode.CreateNew)) encoder.Save(stream);
            LightScribeRuntime.OpenPrintOptions(temporary);
            status.Text = "Print options opened. Verify the manufacturer preview. Recording is controlled by that dialog.";
        } catch (Exception ex) {
            if (temporary != null) { try { File.Delete(temporary); } catch { } }
            status.Text = "LightScribe: " + ex.Message;
        }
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
