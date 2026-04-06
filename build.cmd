@echo off
echo Building WSL Image Paste...
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
    /target:winexe ^
    /r:System.Windows.Forms.dll ^
    /r:System.Drawing.dll ^
    /win32manifest:app.manifest ^
    /out:wsl-image-paste.exe ^
    wsl-image-paste.cs

if %ERRORLEVEL% EQU 0 (
    echo Build successful: wsl-image-paste.exe
) else (
    echo Build failed.
)
