using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;

class Program
{
    [DllImport("Shcore.dll")]
    private static extern int SetProcessDpiAwareness(ProcessDpiAwareness value);

    enum ProcessDpiAwareness
    {
        Process_DPI_Unaware = 0,
        Process_System_DPI_Aware = 1,
        Process_Per_Monitor_DPI_Aware = 2
    }

    static string SettingsFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                     "OverlayTool", "settings.txt");

    [STAThread]
    static void Main(string[] args)
    {
        string imagePath = null;

        if (File.Exists(SettingsFile))
            imagePath = File.ReadAllText(SettingsFile).Trim();

        if ((args.Length == 0 || !File.Exists(args[0])) && string.IsNullOrEmpty(imagePath))
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                Title = "Select Overlay Image"
            };
            if (ofd.ShowDialog() != DialogResult.OK)
                return;

            imagePath = ofd.FileName;
            SaveImagePath(imagePath);
        }
        else if (args.Length > 0 && File.Exists(args[0]))
        {
            imagePath = args[0];
            SaveImagePath(imagePath);
        }

        Bitmap bmp = new Bitmap(imagePath);

        SetProcessDpiAwareness(ProcessDpiAwareness.Process_Per_Monitor_DPI_Aware);

        Form[] overlays = new Form[Screen.AllScreens.Length];
        for (int i = 0; i < Screen.AllScreens.Length; i++)
        {
            var screen = Screen.AllScreens[i];
            overlays[i] = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                Bounds = screen.WorkingArea, // exclude taskbar
                ShowInTaskbar = false,
                TopMost = false,
                BackgroundImage = bmp,
                BackgroundImageLayout = ImageLayout.Stretch,
                Opacity = 1,
                AutoScaleMode = AutoScaleMode.None
            };
        }

        // System tray icon
        NotifyIcon trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "Overlay Tool"
        };

        ContextMenuStrip menu = new ContextMenuStrip();
        ToolStripMenuItem toggleItem = new ToolStripMenuItem("Hide Overlay");
        ToolStripMenuItem changeImageItem = new ToolStripMenuItem("Change Image");
        ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
        menu.Items.Add(toggleItem);
        menu.Items.Add(changeImageItem);
        menu.Items.Add(exitItem);
        trayIcon.ContextMenuStrip = menu;

        toggleItem.Click += (s, e) =>
        {
            bool anyVisible = false;
            foreach (var overlay in overlays)
            {
                overlay.Visible = !overlay.Visible;
                if (overlay.Visible) anyVisible = true;
            }
            toggleItem.Text = anyVisible ? "Hide Overlay" : "Show Overlay";
        };

        changeImageItem.Click += (s, e) =>
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
                Title = "Select Overlay Image"
            };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                Bitmap newBmp = new Bitmap(ofd.FileName);
                foreach (var overlay in overlays)
                    overlay.BackgroundImage = newBmp;
                bmp.Dispose();
                bmp = newBmp;

                SaveImagePath(ofd.FileName);
            }
        };

        exitItem.Click += (s, e) =>
        {
            trayIcon.Visible = false;
            foreach (var overlay in overlays)
                overlay.Close();
            Application.Exit();
        };

        foreach (var overlay in overlays)
        {
            overlay.FormClosing += (s, e) => trayIcon.Visible = false;
            overlay.Show();
        }

        Application.Run();
    }

    static void SaveImagePath(string path)
    {
        string folder = Path.GetDirectoryName(SettingsFile);
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);
        File.WriteAllText(SettingsFile, path);
    }
}
