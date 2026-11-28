using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;

namespace DiscForge;

public partial class MainWindow
{
    private void LightScribe_Click(object sender, RoutedEventArgs e) { new LightScribeStudio { Owner = this }.ShowDialog(); }
    private static string? FindLabelTool()
    {
        string? custom = Environment.GetEnvironmentVariable("DISCFORGE_LABELER");
        if (!string.IsNullOrWhiteSpace(custom) && File.Exists(custom)) return custom;
        foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) })
        {
            var path = Path.Combine(root, "Nero", "Nero Apps", "Nero CoverDesigner", "CoverDes.exe");
            if (File.Exists(path)) return path;
        }
        return null;
    }

    private void OpenExternalLabeler_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var tool = FindLabelTool();
            if (tool == null)
            {
                var dialog = new OpenFileDialog { Title = "Select an installed LightScribe labeling application", Filter = "Applications (*.exe)|*.exe" };
                if (dialog.ShowDialog() != true) return;
                tool = dialog.FileName;
                Environment.SetEnvironmentVariable("DISCFORGE_LABELER", tool, EnvironmentVariableTarget.User);
                Environment.SetEnvironmentVariable("DISCFORGE_LABELER", tool);
            }
            if (MessageBox.Show(this, "Open the external label designer? LightScribe requires compatible label-side media and a compatible recorder. DiscForge will not start a burn. Select the LightScribe document or print option in the designer.", "LightScribe", MessageBoxButton.OKCancel, MessageBoxImage.Information) != MessageBoxResult.OK) return;
            Process.Start(new ProcessStartInfo(tool) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(tool)! });
            StatusText.Text = "External LightScribe label designer opened. No recording requested.";
        }
        catch (Exception ex) { StatusText.Text = "LightScribe: " + ex.Message; }
    }
}
