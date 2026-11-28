using System;
using System.IO;
using System.Diagnostics;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace DiscForge;

public sealed partial class LightScribeStudio
{
    private sealed record Recorder(uint Index, string Path, string Name, int State)
    {
        public override string ToString() => Path + ": " + Name;
    }
    private readonly ComboBox recorders = new();
    private readonly ComboBox quality = new() { ItemsSource = new[]{"Draft","Normal","Best"}, SelectedIndex = 2 };
    private readonly ComboBox copies = new() { ItemsSource = new[]{1,2,3,4,5,6,7,8,9,10}, SelectedIndex = 0 };
    private readonly CheckBox eject = new() { Content = "Eject when complete", Foreground = Brushes.WhiteSmoke };
    private readonly ProgressBar engravingProgress = new() { Minimum=0, Maximum=100, Height=14, Margin=new Thickness(0,8,0,8), Foreground=Brushes.Goldenrod };
    private readonly TextBlock engravingStatus = new() { TextWrapping=TextWrapping.Wrap, Foreground=Brushes.LightSkyBlue };
    private readonly DispatcherTimer poll = new() { Interval=TimeSpan.FromSeconds(5) };
    private bool polling;
    private void AddRecorderControls(StackPanel panel)
    {
        panel.Children.Add(new TextBlock { Text="RECORDING PARAMETERS", Foreground=Brushes.Goldenrod, FontWeight=FontWeights.Bold, Margin=new Thickness(0,12,0,8) });
        panel.Children.Add(recorders);
        panel.Children.Add(new TextBlock { Text="QUALITY (NATIVE MODE)", Margin=new Thickness(0,8,0,4) });
        quality.IsEnabled=false;panel.Children.Add(quality);
        panel.Children.Add(new TextBlock { Text="COPIES (NATIVE MODE)", Margin=new Thickness(0,8,0,4) });
        copies.IsEnabled=false;panel.Children.Add(copies);
        eject.IsEnabled=false;panel.Children.Add(eject);
        panel.Children.Add(engravingProgress);
        panel.Children.Add(engravingStatus);
        panel.Children.Add(ActionButton("QUERY RECORDING PROGRESS",async (_,_)=>await PollRecorder()));
        panel.Children.Add(new Button { Content="NATIVE ENGRAVING â€” VALIDATION REQUIRED", IsEnabled=false, Padding=new Thickness(6), Margin=new Thickness(0,8,0,4) });
        panel.Children.Add(new TextBlock { Text="Native engraving is not enabled in this release. Set quality, copies and ejection in Compatibility Print Options.", TextWrapping=TextWrapping.Wrap, Foreground=Brushes.LightGray });
        panel.Children.Add(new TextBlock { Text="ARTWORK PRESETS", Foreground=Brushes.Goldenrod, Margin=new Thickness(0,12,0,4) });
        panel.Children.Add(ActionButton("BALANCED",(_,_)=>Preset(1,0,1)));
        panel.Children.Add(ActionButton("FINE DETAIL",(_,_)=>Preset(1.15,0,1.1)));
        panel.Children.Add(ActionButton("MAXIMUM DARKNESS",(_,_)=>Preset(1.3,0.12,0.85)));
        poll.Tick+=async (_,_)=>await PollRecorder();
        recorders.SelectionChanged+=async (_,_)=>await PollRecorder();
        Loaded+=(_,_)=>poll.Start();
        Closed+=(_,_)=>poll.Stop();
    }
    private void Preset(double c,double d,double g)
    {
        contrast.Value=c; darkness.Value=d; gamma.Value=g; invert.IsChecked=false; Render();
    }
    private void PopulateRecorders(JsonElement data)
    {
        var previous=(recorders.SelectedItem as Recorder)?.Path;
        recorders.Items.Clear();
        foreach(var drive in data.EnumerateArray())
            recorders.Items.Add(new Recorder(drive.GetProperty("index").GetUInt32(),drive.GetProperty("path").GetString()??"",drive.GetProperty("name").GetString()??"",drive.GetProperty("state").GetInt32()));
        foreach(Recorder item in recorders.Items) if(item.Path==previous){recorders.SelectedItem=item;return;}
        if(recorders.Items.Count>0)recorders.SelectedIndex=0;
    }
    private async Task PollRecorder()
    {
        if(polling || recorders.SelectedItem is not Recorder recorder)return;
        polling=true;
        try{
            var info=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"SysWOW64","WindowsPowerShell","v1.0","powershell.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            foreach(var arg in new[]{"-NoProfile","-NonInteractive","-File",Path.Combine(AppContext.BaseDirectory,"Bridge","LightScribeProbe.ps1"),"-Mode","status","-Index",recorder.Index.ToString(System.Globalization.CultureInfo.InvariantCulture),"-DrivePath",recorder.Path})info.ArgumentList.Add(arg);
            using var process=Process.Start(info)??throw new InvalidOperationException("Bridge unavailable");
            var output=process.StandardOutput.ReadToEndAsync();var error=process.StandardError.ReadToEndAsync();
            using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
            try{await process.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){try{process.Kill(true);}catch{}throw new TimeoutException("Status query timed out");}
            if(process.ExitCode!=0)throw new InvalidOperationException((await error).Trim());
            using var doc=JsonDocument.Parse(await output);var s=doc.RootElement;
            if(!Equals(recorders.SelectedItem,recorder))return;
            if(s.GetProperty("result").GetInt32()!=0)throw new InvalidOperationException("Runtime returned an error");
            var percent=s.GetProperty("percent").GetUInt32();
            if(percent>100)throw new InvalidOperationException("Unexpected progress value");
            engravingProgress.Value=percent;
            var message=s.GetProperty("status").GetString();
            var time=s.GetProperty("time").GetString();
            engravingStatus.Text=string.IsNullOrWhiteSpace(message)?"No active recording reported.":message+" / "+percent+"% "+time;
        }catch(Exception ex){engravingStatus.Text="Status unavailable: "+ex.Message;}finally{polling=false;}
    }
}
