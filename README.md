# Checksum Verifier

<img width="699" height="542" alt="image" src="https://github.com/user-attachments/assets/1696de83-10aa-4638-9239-0d5ffe6afc9d" />

A lightweight Windows desktop tool for computing and verifying file checksums. Drop a file in, pick an algorithm, paste an expected checksum, and get an instant green ✓ / red ✗ verdict.

![Windows](https://img.shields.io/badge/platform-Windows-0078D6) ![.NET](https://img.shields.io/badge/.NET_Framework-4.7.2-512BD4) ![Version](https://img.shields.io/badge/version-1.1.0-blue)

## Features

- **Drag & drop or Browse** — drop a file anywhere on the window, or use the Browse button
- **Six algorithms** — MD5, SHA1, SHA256, SHA384, SHA512, and CRC32
- **Verify against an expected value** — paste the checksum you have, compare it with the computed one
- **Instant match indicator** — green check on MATCH, red cross on NO MATCH (case-insensitive compare)
- **Background computation** — large files are hashed on a worker thread; the UI never freezes
- **Reset button** — clear everything and start over without restarting
- **Dark theme** — modern dark UI throughout

## Requirements

- Windows 10/11
- .NET Framework 4.7.2 (built into Windows 10 1803+ and Windows 11)

## Building

Open `ChecksumVerifier.csproj` in Visual Studio 2022 and press F5, or build from the command line:

```
dotnet restore
msbuild ChecksumVerifier.csproj -p:Configuration=Release
```

The executable lands in `bin\Release\net472\ChecksumVerifier.exe`.

## Usage

1. Drag a file onto the window (or click **Browse...**)
2. Pick a checksum type from the dropdown (MD5 is the default)
3. The computed checksum appears automatically
4. Paste your expected checksum into the top box
5. The banner turns green if they match, red if they don't
6. Hit **Reset** to clear and start over

## Project structure

| File | Purpose |
|---|---|
| `ChecksumVerifier.csproj` | Project file (SDK-style, .NET Framework 4.7.2) |
| `App.xaml` / `App.xaml.cs` | Application entry point and dark theme resources |
| `MainWindow.xaml` / `MainWindow.xaml.cs` | Main window: layout, hashing, match logic |
| `app.ico` | Application icon |

## Version

Current version: **1.1.0** — shown in the title bar (e.g. `Checksum Verifier v1.1.0`). The version is defined once in `ChecksumVerifier.csproj` (`<Version>`) and flows into the title bar and the executable's file properties automatically.

## License

Personal use. Add a license file before publishing if you want to share it.
