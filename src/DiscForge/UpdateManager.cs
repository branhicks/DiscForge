using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace DiscForge;

public partial class MainWindow
{
    private static readonly HttpClient UpdateHttp = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly Version InstalledVersion = new(0, 2, 0);
    private readonly DispatcherTimer updateTimer = new();
    private bool updateChecking;
    private bool autoCheck;
    private static string UpdateSettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DiscForge", "update-check.txt");

    private void InitializeUpdates()
    {
        try { autoCheck = File.Exists(UpdateSettingsPath) && File.ReadAllText(UpdateSettingsPath).Trim() == "true"; }
        catch (IOException) { autoCheck = false; }
        catch (UnauthorizedAccessException) { autoCheck = false; }
        UpdateAutoCheck.IsChecked = autoCheck;
        updateTimer.Interval = TimeSpan.FromMinutes(30);
        updateTimer.Tick += async (_, _) => await CheckUpdates(false);
        if (autoCheck) updateTimer.Start();
        Closed += (_, _) => updateTimer.Stop();
    }

    private async void CheckUpdates_Click(object sender, RoutedEventArgs e) => await CheckUpdates(true);

    private async Task CheckUpdates(bool manual)
    {
        if (updateChecking) return;
        updateChecking = true;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                "https://api.github.com/repos/branhicks/DiscForge/releases/latest");
            request.Headers.UserAgent.ParseAdd("DiscForge/0.2");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await UpdateHttp.SendAsync(request);
            string status;
            if (response.StatusCode == HttpStatusCode.NotFound)
                status = "No stable release is available.";
            else
            {
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                string tag = json.RootElement.GetProperty("tag_name").GetString() ?? "";
                if (!Version.TryParse(tag.TrimStart('v', 'V'), out var available))
                    status = "Release version is not recognized: " + tag;
                else
                    status = available > InstalledVersion ? "Update available: " + tag : "DiscForge is up to date.";
            }
            UpdateStatus.Text = status;
            if (manual) MessageBox.Show(this, status, "DiscForge updates");
        }
        catch (Exception ex)
        {
            UpdateStatus.Text = "Update check unavailable.";
            if (manual) MessageBox.Show(this, ex.Message, "DiscForge updates");
        }
        finally { updateChecking = false; }
    }

    private void ToggleAutoUpdates_Click(object sender, RoutedEventArgs e)
    {
        bool requested = UpdateAutoCheck.IsChecked;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(UpdateSettingsPath)!);
            File.WriteAllText(UpdateSettingsPath, requested ? "true" : "false");
            autoCheck = requested;
            if (autoCheck) updateTimer.Start(); else updateTimer.Stop();
            UpdateStatus.Text = autoCheck ? "Automatic checks enabled (30 min)." : "Automatic checks disabled.";
        }
        catch (Exception ex)
        {
            UpdateAutoCheck.IsChecked = autoCheck;
            MessageBox.Show(this, ex.Message, "Unable to save update settings");
        }
    }

    private void ReleaseNotes_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("https://github.com/branhicks/DiscForge/releases") { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "DiscForge updates"); }
    }
}
