using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Linq;
using Windows.ApplicationModel;

namespace BetterLyrics.WinUI3.Helpers;

public static class UnpackagedStartupHelper
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string StartupApprovedRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string ValueName = "BetterLyricsLite";
    public const string StartupArg = "--startup";
    public const string WaitPidArg = "--wait-pid";
    public const string ProtocolScheme = "betterlyricslite";

    public static StartupTaskState GetState()
    {
        try
        {
            using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var command = runKey?.GetValue(ValueName) as string;
            if (string.IsNullOrWhiteSpace(command)) return StartupTaskState.Disabled;

            using var approvedKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunKeyPath, writable: false);
            if (approvedKey?.GetValue(ValueName) is byte[] bytes && bytes.Length >= 1 && (bytes[0] & 0x01) != 0)
            {
                return StartupTaskState.DisabledByUser;
            }

            return StartupTaskState.Enabled;
        }
        catch
        {
            return StartupTaskState.Disabled;
        }
    }

    public static StartupTaskState SetEnabled(bool enable)
    {
        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Failed to open the Windows Run registry key.");

        if (enable)
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                throw new InvalidOperationException("Could not determine the current executable path.");

            runKey.SetValue(ValueName, $"\"{exePath}\" {StartupArg}", RegistryValueKind.String);

            using var approvedKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunKeyPath, writable: true);
            if (approvedKey?.GetValue(ValueName) is byte[] bytes && bytes.Length >= 1 && (bytes[0] & 0x01) != 0)
            {
                approvedKey.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        else
        {
            runKey.DeleteValue(ValueName, throwOnMissingValue: false);
        }

        return GetState();
    }

    public static void EnsureProtocolRegistered()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath)) return;

        using var protocolKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProtocolScheme}", writable: true);
        if (protocolKey is null) return;

        protocolKey.SetValue(null, "URL:BetterLyrics Lite Protocol", RegistryValueKind.String);
        protocolKey.SetValue("URL Protocol", string.Empty, RegistryValueKind.String);

        using var commandKey = protocolKey.CreateSubKey(@"shell\open\command", writable: true);
        commandKey?.SetValue(null, $"\"{exePath}\" \"%1\"", RegistryValueKind.String);
    }

    public static bool HasStartupArgument(string[]? args)
    {
        return args is not null &&
               args.Any(a => string.Equals(a, StartupArg, StringComparison.OrdinalIgnoreCase));
    }

    public static bool HasStartupArgument(string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments)) return false;

        return arguments.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Any(token => string.Equals(token.Trim('"'), StartupArg, StringComparison.OrdinalIgnoreCase));
    }

    public static Uri? TryExtractProtocolUri(string[]? args)
    {
        if (args is null) return null;

        foreach (var arg in args)
        {
            var trimmed = arg.Trim().Trim('"');
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
                string.Equals(uri.Scheme, ProtocolScheme, StringComparison.OrdinalIgnoreCase))
            {
                return uri;
            }
        }

        return null;
    }

    public static Uri? TryExtractProtocolUri(string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments)) return null;

        var tokens = arguments.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return TryExtractProtocolUri(tokens);
    }

    public static int? TryExtractWaitPid(string[]? args)
    {
        if (args is null) return null;

        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], WaitPidArg, StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(args[i + 1], out var pid) &&
                pid > 0)
            {
                return pid;
            }
        }

        return null;
    }

    public static void WaitForPreviousProcessIfRequested(string[]? args, int timeoutMilliseconds = 5000)
    {
        var pid = TryExtractWaitPid(args);
        if (!pid.HasValue) return;

        try
        {
            using var process = Process.GetProcessById(pid.Value);
            process.WaitForExit(timeoutMilliseconds);
        }
        catch
        {
            // Previous process has already exited or cannot be opened.
        }
    }
}
