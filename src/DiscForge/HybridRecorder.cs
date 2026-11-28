using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace DiscForge;

public partial class MainWindow
{
    private static string HybridEngine => Environment.GetEnvironmentVariable("DISCFORGE_DISCIMAGE") ?? Path.Combine(AppContext.BaseDirectory, "discimage.exe");

    private string hybridProject = "";

    private string? hybridJob;

    private bool hybridBusy;

    private async Task RunHybrid(params string[] args)
    {
        var info = new ProcessStartInfo(HybridEngine)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        using var p = new Process { StartInfo = info };

        p.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                Dispatcher.InvokeAsync(() =>
                    StatusText.Text = e.Data);
        };

        p.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                Dispatcher.InvokeAsync(() =>
                    StatusText.Text = e.Data);
        };

        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();

        await p.WaitForExitAsync();

        if (p.ExitCode != 0)
            throw new Exception(
                $"Hybrid engine failed: exit code {p.ExitCode}");
    }

    private void ShowHybridImage(string file)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(file);
        image.EndInit();
        image.Freeze();

        HybridPreview.Source = image;
        HybridPreview.Visibility = Visibility.Visible;
    }

    private async Task HybridOperation(Func<Task> action)
    {
        if (hybridBusy) return;

        hybridBusy = true;
        IsEnabled = false;

        try
        {
            if (!File.Exists(HybridEngine))
                throw new Exception("Hybrid engine not found.");

            await action();
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;

            MessageBox.Show(
                ex.Message,
                "DiscForge",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            IsEnabled = true;
            hybridBusy = false;
        }
    }

    private async void OpenHybrid_Click(
        object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open hybrid album project",
            Filter = "Album project (*.toml)|*.toml",
            InitialDirectory =
                Path.GetDirectoryName(hybridProject) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (dialog.ShowDialog() != true) return;

        hybridProject = dialog.FileName;
        hybridJob = null;

        await HybridOperation(PreviewHybrid);
    }

    private async Task PreviewHybrid()
    {
        if (!File.Exists(hybridProject))
            throw new Exception("Open a hybrid album project first.");

        string preview = Path.Combine(
            Path.GetDirectoryName(hybridProject)!,
            "Preview-" + Guid.NewGuid().ToString("N") + ".png");

        StatusText.Text = "Rendering virtual disc...";

        await RunHybrid(
            "preview", hybridProject,
            "-o", preview, "--size", "2048");

        ShowHybridImage(preview);

        StatusText.Text =
            "Hybrid design preview loaded. No disc written.";
    }

    private async void PreviewHybrid_Click(
        object sender, RoutedEventArgs e)
    {
        await HybridOperation(PreviewHybrid);
    }

    private async void BuildHybrid_Click(
        object sender, RoutedEventArgs e)
    {
        await HybridOperation(async () =>
        {
            if (!File.Exists(hybridProject)) throw new Exception("Open a hybrid album project first.");
            hybridJob = null;

            string output = Path.Combine(
                Path.GetDirectoryName(hybridProject)!,
                "DiscForge-" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss"));

            StatusText.Text = "Building virtual hybrid disc...";

            await RunHybrid(
                "build", hybridProject,
                "-o", output, "--iso", "--raw");

            hybridJob = output;

            await VerifyHybrid();

            Process.Start(new ProcessStartInfo(output)
            {
                UseShellExecute = true
            });
        });
    }

    private async Task VerifyHybrid()
    {
        if (hybridJob == null)
            throw new Exception("Select a recording package first.");

        string encoded = hybridJob +
            "-Encoded-" +
            Guid.NewGuid().ToString("N") + ".png";

        StatusText.Text = "Verifying encoded artwork...";

        await RunHybrid(
            "verify", hybridJob,
            "-o", encoded,
            "--size", "2048",
            "--samples", "128");

        ShowHybridImage(encoded);

        StatusText.Text =
            "Virtual package verified. Physical disc untouched.";
    }

    private async void VerifyHybrid_Click(
        object sender, RoutedEventArgs e)
    {
        if (hybridJob == null)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select a virtual recording package",
                InitialDirectory =
                    Path.GetDirectoryName(hybridProject) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (dialog.ShowDialog() != true) return;

            hybridJob = dialog.FolderName;
        }

        await HybridOperation(VerifyHybrid);
    }
}
