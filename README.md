# WSL Image Paste

Paste Windows screenshots into WSL terminal apps (like Claude Code) that only accept file paths.

## The Problem

When you take a screenshot on Windows (Win+Shift+S), WSL terminal apps can't access the Windows clipboard image directly. This tool bridges that gap.

## How It Works

1. Press **Ctrl+Alt+V** — saves the clipboard image as PNG to `/tmp/` in WSL and copies the path to your clipboard
2. Press **Ctrl+V** — pastes the file path into your terminal

That's it. No daemon, no background sync, just a lightweight hotkey handler (~130 lines of C#).

## Install

### Download

Grab `wsl-image-paste.exe` from [Releases](../../releases).

### Build from source

No dependencies needed — uses the C# compiler built into Windows:

```cmd
build.cmd
```

Or manually:

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32manifest:app.manifest /out:wsl-image-paste.exe wsl-image-paste.cs
```

## Usage

1. Run `wsl-image-paste.exe`
2. Take a screenshot (Win+Shift+S)
3. In your terminal: **Ctrl+Alt+V** then **Ctrl+V**

### Auto-start with Windows

Right-click the tray icon → "Start with Windows"

Or via command line:

```cmd
wsl-image-paste.exe --install
wsl-image-paste.exe --uninstall
```

## SmartScreen Warning

On first run, Windows SmartScreen may block the app because it's unsigned. Click **"More info"** → **"Run anyway"**. This only happens once.

## Requirements

- Windows 10/11
- WSL with any Linux distribution
- .NET Framework 4.x (pre-installed on Windows)

## How it works (technical)

1. Registers a global hotkey (Ctrl+Alt+V)
2. On trigger, checks if Windows clipboard contains an image
3. Verifies WSL is running
4. Saves the image as PNG to Windows temp directory
5. Copies to WSL `/tmp/` via `wsl.exe -e cp`
6. Places the WSL path (`/tmp/clip_*.png`) in the clipboard as text
7. You paste it with Ctrl+V

## License

MIT
