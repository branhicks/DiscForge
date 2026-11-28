using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace DiscForge;

public partial class MainWindow
{
    private static readonly HttpClient UpdateHttp = new() { Timeout = TimeSpan.FromSeconds(20) };
    private static readonly Version InstalledVersion = Version.Parse(
        Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
    private static string StagingConfig => Path.Combine(Path.GetDirectoryName(UpdateSettingsPath)!, "docker-staging.txt");
    private string? StagingFolder => File.Exists(StagingConfig) ? File.ReadAllText(StagingConfig).Trim() : null;
    private static string InstallRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "DiscForge");

    private void ConfigureDocker_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Select the Docker updater staging folder" };
        if (dialog.ShowDialog() != true) return;
        Directory.CreateDirectory(Path.GetDirectoryName(StagingConfig)!);
        File.WriteAllText(StagingConfig, dialog.FolderName);
        UpdateStatus.Text = "Docker staging folder configured.";
    }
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
        Title = $"DiscForge {InstalledVersion} - Optical Media Studio"; VersionLabel.Text = $"OPTICAL MEDIA STUDIO / VERSION {InstalledVersion}";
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
        updateChecking = true; UpdateStatus.Foreground = System.Windows.Media.Brushes.LightSkyBlue; UpdateStatus.Text = "Checking for updates...";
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
                else if (available <= InstalledVersion)
                    { status = $"✓ DiscForge {InstalledVersion} is up to date."; UpdateStatus.Foreground = System.Windows.Media.Brushes.LightGreen; }
                else
                {
                    status = await CheckStagedInstaller(tag, manual);
                    UpdateStatus.Text = status;
                    return;
                }
            }
            UpdateStatus.Text = status;
            
        }
        catch (Exception ex)
        {
            UpdateStatus.Text = "Update check unavailable.";
            UpdateStatus.ToolTip = ex.Message; UpdateStatus.Foreground = System.Windows.Media.Brushes.Orange;
        }
        finally { updateChecking = false; }
    }

    private async Task<string> CheckStagedInstaller(string tag, bool manual)
    {
        string status = $"Update {tag} available. Waiting for Docker staging.";
        string? folder = StagingFolder;
        if (!Regex.IsMatch(tag, @"^v[0-9]+\.[0-9]+\.[0-9]+$"))
            throw new InvalidDataException("Unexpected release tag.");
        string name = $"DiscForge-{tag}-Setup.exe";
        string? file = string.IsNullOrWhiteSpace(folder) ? null : Path.Combine(folder, name);
        if (file == null || !File.Exists(file))
        {
            
            return status;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://github.com/branhicks/DiscForge/releases/download/{tag}/SHA256SUMS.txt");
        request.Headers.UserAgent.ParseAdd("DiscForge-Updater/0.2");
        using var response = await UpdateHttp.SendAsync(request);
        response.EnsureSuccessStatusCode();
        string sums = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(sums, @"(?m)^([a-fA-F0-9]{64})[ \t]+" + Regex.Escape(name) + @"\r?$");
        if (!match.Success) throw new InvalidDataException("Release checksum missing.");
        string expected = match.Groups[1].Value;
        string actual = await Task.Run(() => { using var stream = File.OpenRead(file); return Convert.ToHexString(SHA256.HashData(stream)); });
        if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Docker installer checksum does not match GitHub.");
        status = $"Docker update {tag} ready (checksum verified).";
        if (!manual) return status;
        if (!Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar).Equals(
            Path.GetFullPath(InstallRoot), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, status + "\nOpen the installed DiscForge to apply updates.");
            return status;
        }
        if (MessageBox.Show(this, status + "\n\nThe installer is not code-signed. Save your work first. Open the interactive Windows installer now?",
            "Install DiscForge update", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return status;

        string privateFolder = Path.Combine(Path.GetDirectoryName(UpdateSettingsPath)!, "VerifiedUpdates", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(privateFolder);
        string localInstaller = Path.Combine(privateFolder, name);
        await Task.Run(() =>
        {
            File.Copy(file, localInstaller, false);
            using var stream = File.OpenRead(localInstaller);
            if (!Convert.ToHexString(SHA256.HashData(stream)).Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Installer changed during copying.");
        });
        _ = Process.Start(new ProcessStartInfo(localInstaller) { UseShellExecute = true })
            ?? throw new InvalidOperationException("Installer did not start.");
        Close();
        return "Installer launched.";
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



