using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Win32;

namespace Astreis.Setup;

public partial class MainWindow : Window {
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{4D709700-3164-4E7F-9FEC-EA305A131FE6}_is1";
    private static readonly string InstallDirectory = FindInstallDirectory();
    private static readonly string AppExecutable = Path.Combine(InstallDirectory, "Astreis.exe");
    private static readonly string LegacyExecutable = Path.Combine(InstallDirectory, "Astreis.UI.exe");
    private static readonly string? PackageVersion = typeof(MainWindow).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
    private bool _installing;
    private bool _completed;

    public MainWindow() {
        InitializeComponent();
        InstallPathLabel.Text = InstallDirectory;
        VersionLabel.Text = (PackageVersion ?? "Astreis").Replace("-beta.", " Beta ", StringComparison.Ordinal) + " · Windows x64";
        if (File.Exists(AppExecutable) || File.Exists(LegacyExecutable)) {
            Headline.Text = "Update Astreis";
            InstallButton.Content = "_Update Astreis";
            DesktopShortcut.IsChecked = File.Exists(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Astreis.lnk"));
        }
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) {
            InstallButton.IsEnabled = false;
            DesktopShortcut.IsEnabled = false;
            SetStatus("Astreis requires Windows 11.", error: true);
        } else if (!InstallPayload.IsBundled) {
            InstallButton.IsEnabled = false;
            DesktopShortcut.IsEnabled = false;
            SetStatus("This build has no installation payload.", error: true);
        }

        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - 20));
        Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 20));
    }

    protected override void OnContentRendered(EventArgs args) {
        base.OnContentRendered(args);
        StartSolarMotion();
    }

    internal void StartSolarMotion() {
        if (!SystemParameters.ClientAreaAnimation)
            return;

        Prominences.Opacity = 0.85;
        AnimateFlame(UpperFlame, new Point(1241, 62), new Point(1458, 156), 1.85);
        AnimateFlame(LeftFlame, new Point(753, 363), new Point(763, 222), 1.35);
        AnimateFlame(LowerFlame, new Point(1498, 453), new Point(1406, 661), 2.15);
    }

    private static void AnimateFlame(BezierSegment flame, Point first, Point second, double seconds) {
        flame.BeginAnimation(BezierSegment.Point1Property, FlameMotion(first, seconds));
        flame.BeginAnimation(BezierSegment.Point2Property, FlameMotion(second, seconds * 1.32));
    }

    private static PointAnimation FlameMotion(Point to, double seconds) {
        var motion = new PointAnimation {
            To = to,
            Duration = TimeSpan.FromSeconds(seconds),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(motion, 30);
        return motion;
    }

    private static string FindInstallDirectory() {
        using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var installation = machine.OpenSubKey(UninstallKey);
        return installation?.GetValue("InstallLocation") is string path && Path.IsPathFullyQualified(path)
            ? path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Astreis");
    }

    private async void Install_Click(object sender, RoutedEventArgs args) {
        if (_installing)
            return;
        if (_completed) {
            try {
                using var app = Process.Start(new ProcessStartInfo(AppExecutable) {
                    UseShellExecute = true,
                    WorkingDirectory = InstallDirectory
                });
                Close();
            } catch (Win32Exception error) {
                SetStatus(error.NativeErrorCode == 1223 ? "Launch canceled." : $"Windows could not open Astreis. {error.Message}", error: true);
            }
            return;
        }

        var running = Process.GetProcessesByName("Astreis").Concat(Process.GetProcessesByName("Astreis.UI")).ToArray();
        if (running.Length > 0) {
            foreach (var process in running)
                process.Dispose();
            SetStatus("Close Astreis before installing this version.", error: true);
            return;
        }

        bool desktopShortcut = DesktopShortcut.IsChecked == true;
        SetBusy(true);
        SetStatus("Verifying the bundled installer…");
        try {
            int exitCode = await InstallPayload.RunAsync(desktopShortcut, new Progress<string>(text => SetStatus(text)));
            if (exitCode != 0) {
                SetStatus($"Setup stopped with Windows installer code {exitCode}. You can try again.", error: true);
                return;
            }
            if (!File.Exists(AppExecutable) || !File.Exists(Path.Combine(InstallDirectory, "Astreis.pri")) ||
                FileVersionInfo.GetVersionInfo(AppExecutable).ProductVersion?.Split('+')[0] != PackageVersion) {
                SetStatus("Setup could not verify that the new version was installed.", error: true);
                return;
            }

            _completed = true;
            Headline.Text = "Astreis is ready";
            InstallButton.Content = "_Open Astreis";
            CancelButton.Content = "Close";
            DesktopShortcut.Visibility = Visibility.Collapsed;
            ShortcutDivider.Visibility = Visibility.Collapsed;
            SetStatus("You can also open Astreis from the Start menu.");
        } catch (Win32Exception error) when (error.NativeErrorCode == 1223) {
            SetStatus("Installation canceled. You can try again.");
        } catch (Exception error) when (error is Win32Exception or IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or FormatException) {
            SetStatus(error.Message, error: true);
        } finally {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy) {
        _installing = busy;
        InstallButton.IsEnabled = CancelButton.IsEnabled = CaptionClose.IsEnabled = DesktopShortcut.IsEnabled = !busy;
        Progress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetStatus(string text, bool error = false) {
        StatusLabel.Text = text;
        StatusLabel.Foreground = (Brush)FindResource(error ? "GoldPressed" : "MutedInk");
    }

    private void Close_Click(object sender, RoutedEventArgs args) => Close();

    protected override void OnClosing(CancelEventArgs args) {
        if (_installing)
            args.Cancel = true;
        base.OnClosing(args);
    }
}
