using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Astreis.Setup;

public partial class MainWindow : Window {
    private static readonly string InstallDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Astreis");
    private static readonly string AppExecutable = Path.Combine(InstallDirectory, "Astreis.exe");
    private static readonly string LegacyExecutable = Path.Combine(InstallDirectory, "Astreis.UI.exe");
    private bool _installing;
    private bool _completed;

    public MainWindow() {
        InitializeComponent();
        InstallPathLabel.Text = InstallDirectory;
        string? version = typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0];
        VersionLabel.Text = (version ?? "Astreis").Replace("-beta.", " Beta ", StringComparison.Ordinal) + " · Windows x64";
        if (File.Exists(AppExecutable) || File.Exists(LegacyExecutable)) {
            Headline.Text = "Update Astreis";
            InstallButton.Content = "_Update Astreis";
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
        if (!SystemParameters.ClientAreaAnimation)
            return;

        SolarScale.BeginAnimation(ScaleTransform.ScaleXProperty, SolarMotion(1.045, 9));
        SolarScale.BeginAnimation(ScaleTransform.ScaleYProperty, SolarMotion(1.045, 9));
        CoronaRotation.BeginAnimation(RotateTransform.AngleProperty, SolarMotion(18, 11));
        Corona.BeginAnimation(OpacityProperty, SolarMotion(0.73, 4));
    }

    private static DoubleAnimation SolarMotion(double to, double seconds) {
        var motion = new DoubleAnimation {
            To = to,
            Duration = TimeSpan.FromSeconds(seconds),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Timeline.SetDesiredFrameRate(motion, 30);
        return motion;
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
            if (!File.Exists(AppExecutable)) {
                SetStatus("Windows finished setup, but the installed app could not be found.", error: true);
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
