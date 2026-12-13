using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Astreis.Setup;

internal static class InstallPayload {
    private const string ExecutableResource = "Astreis.Setup.Payload.exe";
    private const string DigestResource = "Astreis.Setup.Payload.sha256";

    internal static bool IsBundled => Assembly.GetExecutingAssembly().GetManifestResourceInfo(ExecutableResource) is not null;

    internal static async Task VerifyEmbeddedAsync() {
        using var source = Open(ExecutableResource);
        await VerifyAsync(source).ConfigureAwait(false);
    }

    internal static async Task<int> RunAsync(bool desktopShortcut, IProgress<string> status) {
        string temporary = Directory.CreateTempSubdirectory("Astreis-Setup-").FullName;
        string path = Path.Combine(temporary, "Astreis.Install.exe");
        try {
            using (var payload = Open(ExecutableResource))
            await using (var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, useAsync: true))
                await payload.CopyToAsync(destination).ConfigureAwait(false);

            // Keep a read-only handle open so the verified bytes cannot be replaced before elevation.
            await using var verified = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, useAsync: true);
            await VerifyAsync(verified).ConfigureAwait(false);
            status.Report("Approve the Windows prompt to install Astreis.");
            var start = new ProcessStartInfo(path) { UseShellExecute = true, Verb = "runas", WorkingDirectory = temporary };
            string[] flags = ["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/NOCLOSEAPPLICATIONS", "/SP-",
                desktopShortcut ? "/TASKS=desktopicon" : "/TASKS="];
            foreach (string flag in flags)
                start.ArgumentList.Add(flag);
            using var process = Process.Start(start) ?? throw new IOException("Windows could not start the installer.");
            status.Report("Installing Astreis and registering it with Windows…");
            await process.WaitForExitAsync().ConfigureAwait(false);
            return process.ExitCode;
        } finally {
            try {
                File.Delete(path);
                Directory.Delete(temporary);
            } catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
                Debug.WriteLine(error);
            }
        }
    }

    private static async Task VerifyAsync(Stream payload) {
        using var digest = new StreamReader(Open(DigestResource));
        byte[] expected = Convert.FromHexString((await digest.ReadToEndAsync().ConfigureAwait(false)).Trim());
        byte[] actual = await SHA256.HashDataAsync(payload).ConfigureAwait(false);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
            throw new InvalidDataException("The bundled setup failed verification. Download a fresh copy from the release page.");
    }

    private static Stream Open(string resource) => Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
        ?? throw new InvalidOperationException("This setup was built without its executable payload.");
}
