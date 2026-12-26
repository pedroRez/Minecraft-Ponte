using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Minecraft_Ponte
{
    internal static class Program
    {
        private const string SingleInstanceMutexName = "Local\\MinecraftPonte_AutoClick_SingleInstance";

        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "O Minecraft Ponte ja esta aberto na bandeja do sistema (perto do relogio).",
                        "Minecraft Ponte",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new AutoClickTrayContext());
            }
        }
    }

    internal sealed class AutoClickTrayContext : ApplicationContext
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;

        private readonly AutoClickConfig config;
        private readonly Icon appIcon;
        private readonly NotifyIcon trayIcon;
        private readonly System.Windows.Forms.Timer pollingTimer;
        private readonly ToolStripMenuItem xButton1Status;
        private readonly ToolStripMenuItem xButton2Status;
        private readonly ToolStripMenuItem storageStatusItem;

        private DateTime nextXButton1ClickUtc = DateTime.MinValue;
        private DateTime nextXButton2ClickUtc = DateTime.MinValue;
        private bool isDisposed;

        public AutoClickTrayContext()
        {
            config = AutoClickConfig.LoadOrCreate();
            appIcon = LoadApplicationIcon();

            xButton1Status = new ToolStripMenuItem { Enabled = false };
            xButton2Status = new ToolStripMenuItem { Enabled = false };
            storageStatusItem = new ToolStripMenuItem { Enabled = false };

            ContextMenuStrip menu = CreateMenu();

            trayIcon = new NotifyIcon
            {
                Icon = appIcon,
                Text = "Minecraft Ponte",
                ContextMenuStrip = menu,
                Visible = true
            };

            trayIcon.DoubleClick += (_, __) => ShowCurrentConfig();

            pollingTimer = new System.Windows.Forms.Timer { Interval = 10 };
            pollingTimer.Tick += OnPollingTick;
            pollingTimer.Start();

            SystemEvents.SessionEnding += OnSessionEnding;

            UpdateStatusLabels();
            trayIcon.ShowBalloonTip(
                2500,
                "Minecraft Ponte Ativo",
                string.Format(
                    "XButton1: {0} CPS | XButton2: {1} CPS (salvo automaticamente).",
                    config.XButton1Cps,
                    config.XButton2Cps),
                ToolTipIcon.Info);
        }

        private ContextMenuStrip CreateMenu()
        {
            ToolStripMenuItem xButton1Menu = new ToolStripMenuItem("Velocidade XButton1 (Esq.)");
            xButton1Menu.DropDownItems.Add(xButton1Status);
            xButton1Menu.DropDownItems.Add(new ToolStripSeparator());
            xButton1Menu.DropDownItems.Add("Aumentar (+1 CPS)", null, (_, __) => AdjustXButton1Speed(1));
            xButton1Menu.DropDownItems.Add("Diminuir (-1 CPS)", null, (_, __) => AdjustXButton1Speed(-1));
            xButton1Menu.DropDownItems.Add("Aumentar (+5 CPS)", null, (_, __) => AdjustXButton1Speed(5));
            xButton1Menu.DropDownItems.Add("Diminuir (-5 CPS)", null, (_, __) => AdjustXButton1Speed(-5));

            ToolStripMenuItem xButton2Menu = new ToolStripMenuItem("Velocidade XButton2 (Dir.)");
            xButton2Menu.DropDownItems.Add(xButton2Status);
            xButton2Menu.DropDownItems.Add(new ToolStripSeparator());
            xButton2Menu.DropDownItems.Add("Aumentar (+1 CPS)", null, (_, __) => AdjustXButton2Speed(1));
            xButton2Menu.DropDownItems.Add("Diminuir (-1 CPS)", null, (_, __) => AdjustXButton2Speed(-1));
            xButton2Menu.DropDownItems.Add("Aumentar (+5 CPS)", null, (_, __) => AdjustXButton2Speed(5));
            xButton2Menu.DropDownItems.Add("Diminuir (-5 CPS)", null, (_, __) => AdjustXButton2Speed(-5));

            ToolStripMenuItem resetItem = new ToolStripMenuItem("Restaurar padrao (12 / 10 CPS)", null, (_, __) => ResetDefaults());
            ToolStripMenuItem openFolderItem = new ToolStripMenuItem("Abrir pasta da configuracao", null, (_, __) => OpenConfigFolder());
            ToolStripMenuItem showConfigItem = new ToolStripMenuItem("Mostrar configuracao", null, (_, __) => ShowCurrentConfig());
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Sair", null, (_, __) => ExitThread());

            return new ContextMenuStrip
            {
                Items =
                {
                    new ToolStripMenuItem("Minecraft Ponte ativo") { Enabled = false },
                    storageStatusItem,
                    new ToolStripSeparator(),
                    xButton1Menu,
                    xButton2Menu,
                    new ToolStripSeparator(),
                    showConfigItem,
                    openFolderItem,
                    resetItem,
                    new ToolStripSeparator(),
                    exitItem
                }
            };
        }

        private void OnPollingTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.UtcNow;

            if (IsKeyDown(Keys.XButton1))
            {
                if (now >= nextXButton1ClickUtc)
                {
                    ClickLeftMouse();
                    nextXButton1ClickUtc = now.AddMilliseconds(CalculateIntervalMs(config.XButton1Cps));
                }
            }
            else
            {
                nextXButton1ClickUtc = now;
            }

            if (IsKeyDown(Keys.XButton2))
            {
                if (now >= nextXButton2ClickUtc)
                {
                    ClickRightMouse();
                    nextXButton2ClickUtc = now.AddMilliseconds(CalculateIntervalMs(config.XButton2Cps));
                }
            }
            else
            {
                nextXButton2ClickUtc = now;
            }
        }

        private static bool IsKeyDown(Keys key)
        {
            return (GetAsyncKeyState((int)key) & 0x8000) != 0;
        }

        private void AdjustXButton1Speed(int delta)
        {
            config.XButton1Cps = AutoClickConfig.Clamp(
                config.XButton1Cps + delta,
                AutoClickConfig.MinCps,
                AutoClickConfig.MaxCps);
            config.Save();
            UpdateStatusLabels();
        }

        private void AdjustXButton2Speed(int delta)
        {
            config.XButton2Cps = AutoClickConfig.Clamp(
                config.XButton2Cps + delta,
                AutoClickConfig.MinCps,
                AutoClickConfig.MaxCps);
            config.Save();
            UpdateStatusLabels();
        }

        private void ResetDefaults()
        {
            config.XButton1Cps = AutoClickConfig.DefaultXButton1Cps;
            config.XButton2Cps = AutoClickConfig.DefaultXButton2Cps;
            config.Save();
            UpdateStatusLabels();
            ShowCurrentConfig();
        }

        private void OpenConfigFolder()
        {
            try
            {
                if (!string.IsNullOrEmpty(config.ActiveFilePath) && File.Exists(config.ActiveFilePath))
                {
                    Process.Start("explorer.exe", "/select,\"" + config.ActiveFilePath + "\"");
                    return;
                }

                string directory = Path.GetDirectoryName(config.ActiveFilePath);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    Process.Start("explorer.exe", "\"" + directory + "\"");
                }
            }
            catch
            {
                // Ignore shell open errors.
            }
        }

        private void UpdateStatusLabels()
        {
            xButton1Status.Text = BuildSpeedText("XButton1", config.XButton1Cps);
            xButton2Status.Text = BuildSpeedText("XButton2", config.XButton2Cps);
            storageStatusItem.Text = config.IsPortableStorage
                ? "Modo portatil (config.json local)"
                : "Configuracao salva em AppData";

            // NotifyIcon.Text must be shorter than 64 characters.
            trayIcon.Text = string.Format(
                "Minecraft Ponte | X1:{0} X2:{1} CPS",
                config.XButton1Cps,
                config.XButton2Cps);
        }

        private static string BuildSpeedText(string buttonName, int cps)
        {
            double interval = CalculateIntervalMs(cps);
            return string.Format("{0}: {1} CPS (~{2:0.#} ms)", buttonName, cps, interval);
        }

        private void ShowCurrentConfig()
        {
            trayIcon.ShowBalloonTip(
                2500,
                "Configuracao salva",
                string.Format(
                    "XButton1: {0} CPS | XButton2: {1} CPS\nArquivo: {2}",
                    config.XButton1Cps,
                    config.XButton2Cps,
                    config.ActiveFilePath),
                ToolTipIcon.None);
        }

        private static double CalculateIntervalMs(int cps)
        {
            return 1000.0 / cps;
        }

        private static void ClickLeftMouse()
        {
            mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
            mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
        }

        private static void ClickRightMouse()
        {
            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
        }

        private static Icon LoadApplicationIcon()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                using (Stream stream = assembly.GetManifestResourceStream("Minecraft_Ponte.Assets.app.ico"))
                {
                    if (stream != null)
                    {
                        return new Icon(stream, SystemInformation.SmallIconSize);
                    }
                }
            }
            catch
            {
                // Fallback to associated executable icon.
            }

            try
            {
                Icon associated = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (associated != null)
                {
                    return associated;
                }
            }
            catch
            {
                // Fallback to default system icon.
            }

            return (Icon)SystemIcons.Application.Clone();
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            config.Save();
            Application.Exit();
        }

        protected override void ExitThreadCore()
        {
            if (!isDisposed)
            {
                isDisposed = true;
                SystemEvents.SessionEnding -= OnSessionEnding;

                config.Save();

                pollingTimer.Stop();
                pollingTimer.Dispose();

                trayIcon.Visible = false;
                trayIcon.Dispose();

                if (appIcon != null)
                {
                    appIcon.Dispose();
                }
            }

            base.ExitThreadCore();
        }
    }
}
