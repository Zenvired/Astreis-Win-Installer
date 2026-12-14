using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Astreis.Setup;

public partial class App : Application {
    protected override async void OnStartup(StartupEventArgs args) {
        base.OnStartup(args);
        if (args.Args is ["--verify-payload"]) {
            try {
                await InstallPayload.VerifyEmbeddedAsync();
                Shutdown(0);
            } catch (Exception error) when (error is IOException or InvalidDataException or InvalidOperationException or FormatException) {
                Shutdown(1);
            }
            return;
        }

        var window = new MainWindow();
        if (args.Args is ["--render-preview", var path]) {
            window.StartSolarMotion();
            await Task.Delay(750);
            WritePreview(window.PreviewRoot, new Size(window.Width, window.Height), path);
            Shutdown(0);
            return;
        }
        MainWindow = window;
        window.Show();
    }

    private static void WritePreview(FrameworkElement root, Size size, string path) {
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var image = new PngBitmapEncoder();
        image.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        image.Save(file);
    }
}
