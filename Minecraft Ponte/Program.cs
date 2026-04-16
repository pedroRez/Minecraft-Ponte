using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Minecraft_Ponte
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AutoClickTrayContext());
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

        private const int MinCps = 1;
        private const int MaxCps = 40;

        private readonly NotifyIcon trayIcon;
        private readonly Timer pollingTimer;
        private readonly ToolStripMenuItem xButton1Status;
        private readonly ToolStripMenuItem xButton2Status;

        private int xButton1Cps = 12;
        private int xButton2Cps = 10;

        private DateTime nextXButton1ClickUtc = DateTime.MinValue;
        private DateTime nextXButton2ClickUtc = DateTime.MinValue;

        public AutoClickTrayContext()
        {
            xButton1Status = new ToolStripMenuItem();
            xButton2Status = new ToolStripMenuItem();

            ContextMenuStrip menu = CreateMenu();

            trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "AutoClick Auxiliares",
                ContextMenuStrip = menu,
                Visible = true
            };

            trayIcon.DoubleClick += (_, __) => ShowCurrentConfig();

            pollingTimer = new Timer { Interval = 10 };
            pollingTimer.Tick += OnPollingTick;
            pollingTimer.Start();

            UpdateStatusLabels();
            trayIcon.ShowBalloonTip(
                2500,
                "AutoClick Ativo",
                "Segure XButton1 (clique esquerdo) ou XButton2 (clique direito).",
                ToolTipIcon.Info);
        }

        private ContextMenuStrip CreateMenu()
        {
            ToolStripMenuItem xButton1Menu = new ToolStripMenuItem("Velocidade XButton1");
            xButton1Status.Enabled = false;
            xButton1Menu.DropDownItems.Add(xButton1Status);
            xButton1Menu.DropDownItems.Add("Aumentar (+1 CPS)", null, (_, __) => AdjustXButton1Speed(1));
            xButton1Menu.DropDownItems.Add("Diminuir (-1 CPS)", null, (_, __) => AdjustXButton1Speed(-1));

            ToolStripMenuItem xButton2Menu = new ToolStripMenuItem("Velocidade XButton2");
            xButton2Status.Enabled = false;
            xButton2Menu.DropDownItems.Add(xButton2Status);
            xButton2Menu.DropDownItems.Add("Aumentar (+1 CPS)", null, (_, __) => AdjustXButton2Speed(1));
            xButton2Menu.DropDownItems.Add("Diminuir (-1 CPS)", null, (_, __) => AdjustXButton2Speed(-1));

            ToolStripMenuItem showConfigItem = new ToolStripMenuItem("Mostrar configuracao", null, (_, __) => ShowCurrentConfig());
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Sair", null, (_, __) => ExitThread());

            return new ContextMenuStrip
            {
                Items =
                {
                    new ToolStripMenuItem("AutoClick ativo") { Enabled = false },
                    new ToolStripSeparator(),
                    xButton1Menu,
                    xButton2Menu,
                    new ToolStripSeparator(),
                    showConfigItem,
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
                    nextXButton1ClickUtc = now.AddMilliseconds(CalculateIntervalMs(xButton1Cps));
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
                    nextXButton2ClickUtc = now.AddMilliseconds(CalculateIntervalMs(xButton2Cps));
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
            xButton1Cps = Clamp(xButton1Cps + delta, MinCps, MaxCps);
            UpdateStatusLabels();
        }

        private void AdjustXButton2Speed(int delta)
        {
            xButton2Cps = Clamp(xButton2Cps + delta, MinCps, MaxCps);
            UpdateStatusLabels();
        }

        private void UpdateStatusLabels()
        {
            xButton1Status.Text = BuildSpeedText("XButton1", xButton1Cps);
            xButton2Status.Text = BuildSpeedText("XButton2", xButton2Cps);
            trayIcon.Text = string.Format("AutoClick X1:{0} CPS | X2:{1} CPS", xButton1Cps, xButton2Cps);
        }

        private static string BuildSpeedText(string buttonName, int cps)
        {
            double interval = CalculateIntervalMs(cps);
            return string.Format("{0}: {1} CPS (~{2:0.#} ms)", buttonName, cps, interval);
        }

        private void ShowCurrentConfig()
        {
            trayIcon.ShowBalloonTip(
                2000,
                "Configuracao atual",
                string.Format("XButton1: {0} CPS | XButton2: {1} CPS", xButton1Cps, xButton2Cps),
                ToolTipIcon.None);
        }

        private static double CalculateIntervalMs(int cps)
        {
            return 1000.0 / cps;
        }

        private static int Clamp(int value, int min, int max)
        {
            return Math.Max(min, Math.Min(max, value));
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

        protected override void ExitThreadCore()
        {
            pollingTimer.Stop();
            pollingTimer.Dispose();

            trayIcon.Visible = false;
            trayIcon.Dispose();

            base.ExitThreadCore();
        }
    }
}
