using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Minecraft_Ponte
{
    internal class Program
    {
        // Importações para simular teclado/mouse
        [DllImport("user32.dll")]
        static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

        [DllImport("user32.dll")]
        static extern bool GetAsyncKeyState(Keys vKey);

        [DllImport("user32.dll")]
        static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        // Constantes para eventos de teclado
        const uint KEYEVENTF_KEYDOWN = 0x0000;
        const uint KEYEVENTF_KEYUP = 0x0002;
        const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        const uint MOUSEEVENTF_RIGHTUP = 0x0010;

        static bool building = false;
        static readonly int mouseX = 640;
        static readonly int mouseY = 360;
        static readonly int shiftPressDuration = 200; // quanto tempo segura o shift em ms
        static readonly int delayBetweenShifts = 140; // tempo entre cada ação de shift

        static void Main()
        {
            Console.WriteLine("Aguardando CapsLock para iniciar a construção...");

            while (true)
            {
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
                    {
                        building = false;
                    }
                }

                Thread.Sleep(50);
            }
        }

        static void BuildBridge()
        {
            Console.WriteLine("Construção iniciada!");

            // Pressionar S e D constantes
            keybd_event((byte)Keys.S, 0, KEYEVENTF_KEYDOWN, 0);
            keybd_event((byte)Keys.D, 0, KEYEVENTF_KEYDOWN, 0);

            // Primeiro bloco (sem shift inicial)
            SetCursorPos(mouseX, mouseY);
            ClicarDireito();
            Thread.Sleep(delayBetweenShifts);

            while (Control.IsKeyLocked(Keys.CapsLock))
            {
                SetCursorPos(mouseX, mouseY);

                // Pressiona SHIFT
                keybd_event((byte)Keys.ShiftKey, 0, KEYEVENTF_KEYDOWN, 0);

                Thread.Sleep(shiftPressDuration); // Segura shift

                // Clica botão direito enquanto SHIFT ainda pressionado
                ClicarDireito();

                // Solta SHIFT
                keybd_event((byte)Keys.ShiftKey, 0, KEYEVENTF_KEYUP, 0);

                Thread.Sleep(delayBetweenShifts); // Aguarda antes do próximo shift
            }

            // Soltar teclas ao finalizar
            keybd_event((byte)Keys.S, 0, KEYEVENTF_KEYUP, 0);
            keybd_event((byte)Keys.D, 0, KEYEVENTF_KEYUP, 0);

            Console.WriteLine("Construção finalizada!");
        }

        static void ClicarDireito()
        {
            mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
            Thread.Sleep(20); // Pequeno tempo para o clique
            mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
        }
    }
}