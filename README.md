# Astreis for Windows · Setup

Astreis is a native Windows 11 desktop utility for live hardware monitoring and diagnostics. This repository contains the installer interface, installation script, and setup artwork. The Astreis application source lives in a separate private repository.

![Astreis light-mode setup window with the solar artwork](docs/setup-preview.png)

## Install the beta

Download `Astreis-Win-Setup-0.1.0-beta.1-x64.exe` from [Releases](https://github.com/Zenvired/Astreis-Win-Installer/releases). Open it and select **Install Astreis**. Windows asks for administrator access when setup installs to Program Files. The beta setup is unsigned.

Setup includes the app and its runtime. It creates a Start menu shortcut, and a desktop shortcut if selected. Remove Astreis from Windows **Settings → Apps → Installed apps**.

To check the download, compare its SHA-256 hash to the `.sha256` file attached to the same release:

```powershell
Get-FileHash .\Astreis-Win-Setup-0.1.0-beta.1-x64.exe -Algorithm SHA256
```

The setup window verifies the hash of its embedded installation package before asking Windows to elevate. Check the outer installer hash against the official release when downloading from another location.

## Build the installer

On Windows, install the .NET 10 SDK and [Inno Setup 6](https://jrsoftware.org/inno-setup/downloads). Provide a self-contained Astreis application publish directory for `win-x64` and the matching version:

```powershell
.\Build-Installer.ps1 -AppPublishDir C:\path\to\app-publish -InnoCompiler C:\path\to\ISCC.exe -Version 0.1.0-beta.1
```

The output goes to `artifacts/release`. Building the release requires a compiled app payload supplied separately. The installer assets include Nunito, distributed under the [SIL Open Font License](Setup/Assets/Nunito-OFL.txt).
