using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Minecraft_Ponte
{
    internal class Program
    {
        #region Importações e Constantes
        [DllImport("user32.dll")]
        static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

        [DllImport("user32.dll")]
        static extern bool GetAsyncKeyState(Keys vKey);

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        const uint KEYEVENTF_KEYDOWN = 0x0000;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        const uint MOUSEEVENTF_LEFTUP = 0x0004;
        const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        #endregion

        #region Configurações Gerais
        static readonly int mouseX = 640;
        static readonly int mouseY = 360;
        static readonly int shiftPressDuration = 200; // ms - quanto tempo segura o Shift
        static readonly int delayBetweenShifts = 140; // ms - intervalo entre shifts
        #endregion

        #region Configurações AutoClick PvP
        static readonly int numeroCliquesPvP = 10;
        static readonly int intervaloCliquePvP = 30; // ms entre cada clique (mais rápido = número menor)
        #endregion

        #region Configurações AutoClick GoodBridge
        static readonly int numeroCliquesGoodBridge = 6;
        static readonly int intervaloCliqueGoodBridge = 50; // ms entre cada clique
        static readonly int pausaPuloGoodBridge = 300; // ms - pausa simulando pulo/giro
        #endregion

        static bool building = false;

        static void Main()
        {
            Console.WriteLine("Aguardando CapsLock para iniciar construção...");
            Console.WriteLine("Pressione F9 para ENCERRAR o programa!");

            while (true)
            {
                // Encerrar o programa ao pressionar F9
                if (GetAsyncKeyState(Keys.F9))
                {
                    Console.WriteLine("Encerrando programa...");
                    Environment.Exit(0);
                }

                if (Control.IsKeyLocked(Keys.CapsLock))
                {
                    if (!building)
                    {
                        building = true;
                        Thread ponteThread = new Thread(BuildBridge);
                        ponteThread.IsBackground = true;
                        ponteThread.Start();
                    }
                }
                else
                {
                    if (building)
                        building = false;
                }

                // Verifica clique Botão Auxiliar 1 (XButton1) para AutoClick PvP
                if (GetAsyncKeyState(Keys.XButton1))
                {
                    Thread pvpThread = new Thread(AutoClickPvP);
                    pvpThread.IsBackground = true;
                    pvpThread.Start();
                    Thread.Sleep(200); // evita múltiplas ativações por um mesmo clique
                }

                // Verifica clique Botão Auxiliar 2 (XButton2) para AutoClick GoodBridge
                if (GetAsyncKeyState(Keys.XButton2))
                {
                    Thread goodBridgeThread = new Thread(AutoClickGoodBridge);
                    goodBridgeThread.IsBackground = true;
                    goodBridgeThread.Start();
                    Thread.Sleep(200); // evita múltiplas ativações por um mesmo clique
                }

                Thread.Sleep(50);
            }
        }

        #region Função Construção da Ponte
        static void BuildBridge()
        {
            Console.WriteLine("Construção iniciada!");

            keybd_event((byte)Keys.S, 0, KEYEVENTF_KEYDOWN, 0);
            keybd_event((byte)Keys.D, 0, KEYEVENTF_KEYDOWN, 0);

            SetCursorPos(mouseX, mouseY);
            ClicarDireito();
            Thread.Sleep(delayBetweenShifts);

            while (Control.IsKeyLocked(Keys.CapsLock))
            {
                SetCursorPos(mouseX, mouseY);

                keybd_event((byte)Keys.ShiftKey, 0, KEYEVENTF_KEYDOWN, 0);
                Thread.Sleep(shiftPressDuration);

                ClicarDireito();

                keybd_event((byte)Keys.ShiftKey, 0, KEYEVENTF_KEYUP, 0);
                Thread.Sleep(delayBetweenShifts);
            }

            keybd_event((byte)Keys.S, 0, KEYEVENTF_KEYUP, 0);
            keybd_event((byte)Keys.D, 0, KEYEVENTF_KEYUP, 0);

            Console.WriteLine("Construção finalizada!");
        }
        #endregion

        #region AutoClick PvP
        static void AutoClickPvP()
        {
            Console.WriteLine("AutoClick PvP iniciado!");

            for (int i = 0; i < numeroCliquesPvP; i++)
            {
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
                Thread.Sleep(intervaloCliquePvP);
            }

            Console.WriteLine("AutoClick PvP finalizado!");
        }
        #endregion

        #region AutoClick Good Bridge
        static void AutoClickGoodBridge()
        {
            Console.WriteLine("AutoClick Good Bridge iniciado!");

            for (int i = 0; i < numeroCliquesGoodBridge; i++)
            {
                mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
                mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
                Thread.Sleep(intervaloCliqueGoodBridge);
            }

            Thread.Sleep(pausaPuloGoodBridge); // Simula o tempo de pulo/giro

            for (int i = 0; i < numeroCliquesGoodBridge; i++)
            {
                mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
                mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
                Thread.Sleep(intervaloCliqueGoodBridge);
            }

            Console.WriteLine("AutoClick Good Bridge finalizado!");
        }
        #endregion

        #region Função Clicar Direito
        static void ClicarDireito()
        {
            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
            Thread.Sleep(20);
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
        }
        #endregion
    }
}
