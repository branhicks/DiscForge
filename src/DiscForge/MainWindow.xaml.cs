using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace DiscForge;

public partial class MainWindow : Window
{
    private string albumPath = "";

    private static string FFmpeg => Environment.GetEnvironmentVariable("DISCFORGE_FFMPEG") ?? "ffmpeg.exe";

    private static string FFprobe => Environment.GetEnvironmentVariable("DISCFORGE_FFPROBE") ?? "ffprobe.exe";

    private List<string> tracks = new();
    private double totalSeconds;

    public MainWindow()
    {
        InitializeComponent();
        InitializeUpdates();
        Loaded += async (_, _) => await LoadAlbum();
    }

    private async Task LoadAlbum()
    {
        PrepareButton.IsEnabled = false;
        StatusText.Text = "Analyzing album...";

        try
        {
            DriveText.Text = string.Join("\n",
                DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.CDRom)
                .Select(d => d.Name + " Optical drive"));

            tracks.Clear();
            totalSeconds = 0;
            TrackList.ItemsSource = null;
            HybridPreview.Visibility = Visibility.Collapsed;
            if (string.IsNullOrWhiteSpace(albumPath)) { StatusText.Text = "Import an album to begin."; return; }
            var files = Directory.GetFiles(albumPath)
                .Where(f => new[] { ".flac", ".wav", ".mp3", ".m4a" }
                    .Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Where(f => !Path.GetFileName(f).StartsWith("00 -"))
                .OrderBy(f => f).ToList();

            var rows = new List<object>();
            double duration = 0;

            foreach (var file in files)
            {
                string result = await RunTool(FFprobe,
                    "-v", "error", "-show_entries", "format=duration",
                    "-of", "default=noprint_wrappers=1:nokey=1", file);

                double seconds = double.Parse(
                    result.Trim(), CultureInfo.InvariantCulture);

                duration += seconds;

                rows.Add(new
                {
                    Name = Path.GetFileNameWithoutExtension(file),
                    Duration = TimeSpan.FromSeconds(seconds)
                        .ToString(@"mm\:ss")
                });
            }

            tracks = files;
            totalSeconds = duration;
            TrackList.ItemsSource = rows;

            AlbumTitle.Text = Path.GetFileName(albumPath);
            AlbumArtist.Text =
                Directory.GetParent(albumPath)?.Name ?? "";

            CapacityBar.Value = Math.Min(duration, 4800);

            CapacityText.Text = "Used: " +
                TimeSpan.FromSeconds(duration).ToString(@"hh\:mm\:ss");

            FreeText.Text = "Remaining: " +
                TimeSpan.FromSeconds(Math.Max(0, 4800-duration))
                .ToString(@"hh\:mm\:ss") + " before overhead";

            string art = Directory.GetFiles(albumPath)
                .FirstOrDefault(f => new[] {
                    "folder.jpg", "cover.jpg", "cover.png"
                }.Contains(Path.GetFileName(f).ToLowerInvariant()))
                ?? "";

            DiscArt.ImageSource = File.Exists(art)
                ? new BitmapImage(new Uri(art)) : null;

            PrepareButton.IsEnabled =
                tracks.Count > 0 && duration <= 4800;

            StatusText.Text =
                $"{tracks.Count} tracks loaded. No disc has been written.";
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
     File.AppendAllText(
         Path.Combine(Path.GetTempPath(), "DiscForge.log"),
         DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
         " ERROR: " + ex.ToString() + Environment.NewLine);
        }
    }

    private static async Task<string> RunTool(
        string exe, params string[] arguments)
    {
        var info = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);

        using var process = Process.Start(info)
            ?? throw new Exception("Unable to start media tool.");

        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
            throw new Exception(await errors);

        return await output;
    }

    private async void Audio_Click(object sender, RoutedEventArgs e)
        => await LoadAlbum();

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select an album folder",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic)
        };

        if (dialog.ShowDialog() == true)
        {
            albumPath = dialog.FolderName;
            await LoadAlbum();
        }
    }

    private async void Prepare_Click(object sender, RoutedEventArgs e)
    {
        File.AppendAllText(
            Path.Combine(Path.GetTempPath(), "DiscForge.log"),
            DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
            $" Prepare clicked. Tracks: {tracks.Count}, Duration: {totalSeconds}" +
            Environment.NewLine);
        if (tracks.Count == 0 || totalSeconds > 4800) return;

        PrepareButton.IsEnabled = false;

        try
        {
            string output = Path.Combine(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DiscForge", "Exports"),
                Path.GetFileName(albumPath) + "_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss"));

            Directory.CreateDirectory(output);

            var cue = new List<string>();
            var originalCue = Directory.GetFiles(albumPath, "*.cue")
                .FirstOrDefault();

            int i = 0;

            foreach (var track in tracks)
            {
                i++;
                string name = Path.GetFileNameWithoutExtension(track)
                    + ".wav";

                StatusText.Text =
                    $"Preparing track {i} of {tracks.Count}...";

                await RunTool(FFmpeg, "-nostdin", "-v", "error",
                    "-n", "-i", track, "-map", "0:a:0",
                    "-c:a", "pcm_s16le", "-ar", "44100",
                    "-ac", "2", Path.Combine(output, name));

                cue.Add($"FILE \"{name}\" WAVE");
                cue.Add($"  TRACK {i:00} AUDIO");
                cue.Add("    INDEX 01 00:00:00");
            }

            if (originalCue != null)
            {
                string original = File.ReadAllText(originalCue);
                foreach (var track in tracks)
                    original = original.Replace(
                        Path.GetFileName(track),
                        Path.GetFileNameWithoutExtension(track) + ".wav");

                File.WriteAllText(
                    Path.Combine(output, "Album.cue"), original);
            }
            else
            {
                File.WriteAllLines(
                    Path.Combine(output, "Album.cue"), cue);
            }

            StatusText.Text =
                "Audio CD prepared. Original files unchanged.";

            Process.Start(new ProcessStartInfo(output)
            {
                UseShellExecute = true
            });

        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
     File.AppendAllText(
         Path.Combine(Path.GetTempPath(), "DiscForge.log"),
         DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
         " ERROR: " + ex.ToString() + Environment.NewLine);
        }
        finally
        {
            PrepareButton.IsEnabled = true;
        }
    }
}

