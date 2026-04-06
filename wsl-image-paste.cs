using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

class WslImagePaste : Form
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    const int HOTKEY_ID = 1;
    const uint MOD_CTRL = 0x0002;
    const uint MOD_ALT = 0x0001;
    const uint VK_V = 0x56;
    const string APP_NAME = "WslImagePaste";
    const string STARTUP_REG = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    NotifyIcon trayIcon;

    public WslImagePaste()
    {
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        Visible = false;

        trayIcon = new NotifyIcon();
        trayIcon.Icon = SystemIcons.Application;
        trayIcon.Text = "WSL Image Paste (Ctrl+Alt+V)";
        trayIcon.Visible = true;

        var menu = new ContextMenuStrip();
        menu.Items.Add("Start with Windows", null, OnToggleStartup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (s, e) => { Close(); });

        // Check current startup state
        ((ToolStripMenuItem)menu.Items[0]).Checked = IsInStartup();
        trayIcon.ContextMenuStrip = menu;

        bool registered = RegisterHotKey(Handle, HOTKEY_ID, MOD_CTRL | MOD_ALT, VK_V);
        if (!registered)
            MessageBox.Show("Failed to register Ctrl+Alt+V.\nAnother app may be using it.", APP_NAME);
        else
            ShowBalloon("Ready! Ctrl+Alt+V to capture, then Ctrl+V to paste.");
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && m.WParam.ToInt32() == HOTKEY_ID)
        {
            HandleCapture();
            return;
        }
        base.WndProc(ref m);
    }

    void HandleCapture()
    {
        if (!Clipboard.ContainsImage())
        {
            ShowBalloon("No image in clipboard.");
            return;
        }

        if (!IsWslRunning())
        {
            ShowBalloon("WSL is not running. Start it first.");
            return;
        }

        try
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string fileName = "clip_" + timestamp + ".png";
            string winTmp = Path.Combine(Path.GetTempPath(), fileName);
            string wslPath = "/tmp/" + fileName;

            using (Image img = Clipboard.GetImage())
            {
                img.Save(winTmp, ImageFormat.Png);
            }

            string drive = winTmp.Substring(0, 1).ToLower();
            string rest = winTmp.Substring(2).Replace("\\", "/");
            string wslWinPath = "/mnt/" + drive + rest;

            var psi = new ProcessStartInfo
            {
                FileName = "wsl.exe",
                Arguments = "-e cp \"" + wslWinPath + "\" " + wslPath,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                proc.WaitForExit(5000);
            }

            try { File.Delete(winTmp); } catch {}

            Clipboard.SetText(wslPath);
            ShowBalloon("Ready to paste: " + wslPath);
        }
        catch (Exception ex)
        {
            ShowBalloon("Error: " + ex.Message);
        }
    }

    bool IsWslRunning()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "wsl.exe",
                Arguments = "-e echo ok",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var proc = Process.Start(psi))
            {
                string output = proc.StandardOutput.ReadToEnd().Trim();
                proc.WaitForExit(3000);
                return output == "ok";
            }
        }
        catch
        {
            return false;
        }
    }

    // Startup management
    bool IsInStartup()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REG, false))
        {
            return key != null && key.GetValue(APP_NAME) != null;
        }
    }

    void SetStartup(bool enable)
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REG, true))
        {
            if (enable)
            {
                string exePath = Application.ExecutablePath;
                key.SetValue(APP_NAME, "\"" + exePath + "\"");
            }
            else
            {
                key.DeleteValue(APP_NAME, false);
            }
        }
    }

    void OnToggleStartup(object sender, EventArgs e)
    {
        var item = (ToolStripMenuItem)sender;
        bool enable = !item.Checked;
        SetStartup(enable);
        item.Checked = enable;
        ShowBalloon(enable ? "Will start with Windows." : "Removed from startup.");
    }

    void ShowBalloon(string msg)
    {
        trayIcon.BalloonTipTitle = APP_NAME;
        trayIcon.BalloonTipText = msg;
        trayIcon.ShowBalloonTip(2000);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        UnregisterHotKey(Handle, HOTKEY_ID);
        trayIcon.Visible = false;
        base.OnFormClosing(e);
    }

    protected override void SetVisibleCore(bool value)
    {
        base.SetVisibleCore(false);
    }

    [STAThread]
    static void Main(string[] args)
    {
        // CLI flags for silent install/uninstall
        if (args.Length > 0)
        {
            if (args[0] == "--install")
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REG, true))
                {
                    key.SetValue(APP_NAME, "\"" + Application.ExecutablePath + "\"");
                }
                Console.WriteLine("Added to startup.");
                return;
            }
            if (args[0] == "--uninstall")
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(STARTUP_REG, true))
                {
                    key.DeleteValue(APP_NAME, false);
                }
                Console.WriteLine("Removed from startup.");
                return;
            }
        }

        Application.EnableVisualStyles();
        Application.Run(new WslImagePaste());
    }
}
