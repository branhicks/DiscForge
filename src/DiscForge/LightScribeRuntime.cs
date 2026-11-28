using System;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
namespace DiscForge;
internal static class LightScribeRuntime
{
    internal static string? FindPrintDialog()
    {
        using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
        using var key = hklm.OpenSubKey(@"SOFTWARE\LightScribe");
        var path = key?.GetValue("LSPrintDialog") as string;
        return !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path) && File.Exists(path) ? path : null;
    }
    internal static void OpenPrintOptions(string bitmapPath)
    {
        var dialog = FindPrintDialog() ?? throw new InvalidOperationException("LightScribe System Software is required.");
        var start = new ProcessStartInfo(dialog) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(dialog)! };
        start.ArgumentList.Add("--filename");
        start.ArgumentList.Add(bitmapPath);
        start.ArgumentList.Add("--deleteImageFile");
        start.ArgumentList.Add("1");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not launch LightScribe options.");
    }
}
