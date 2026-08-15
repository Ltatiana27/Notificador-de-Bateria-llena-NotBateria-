//Importación de namespaces
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;//para API de Windows
using System.Text;
using System.Windows.Forms; //para formulario de Windows
using Microsoft.Win32; //para eventos del sistema
using System.Diagnostics; //Para pruebas diagnosticas
using System.Linq;

namespace NotBateria
{
    public partial class Form1 : Form
    {
        //Importaciones de las API de Windows (P/Invoke)

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, ref RECT rect);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowInfo(IntPtr hWnd, ref WINDOWINFO pwi);

        [DllImport("user32.dll")]

        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        //Constructor Form1
        public Form1()
        {
            InitializeComponent();

            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Hide();

            notifyIcon1.Icon = Properties.Resources.icono_NotBateria; //Ícono personalizado

            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem itemConfig = new ToolStripMenuItem("Configurar límite..."); //opción 1 menú contextual
            itemConfig.Click += ItemConfig_Click;

            ToolStripMenuItem itemSalir = new ToolStripMenuItem("Salir"); //opción 2 menú contextual
            itemSalir.Click += (s, e) => Application.Exit();

            menu.Items.Add(itemConfig);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(itemSalir);

            notifyIcon1.ContextMenuStrip = menu;
            notifyIcon1.Text = $"NotBatería - Límite: {Properties.Settings.Default.BatteryLimit}%"; //texto informativo al colocar el puntero en el ícono

            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;//detecta cambio de energía
        }

        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        } //para medidas de aplicación en ejecución

        public struct WINDOWINFO
        {
            public uint cbSize;
            public RECT rcWindow;
            public RECT rcClient;
            public uint dwStyle;
            public uint dwExStyle;
            public uint dwWindowStatus;
            public uint cxWindowBorders;
            public uint cyWindowBorders;
            public ushort atomWindowType;
            public ushort wCreatorVersion;
        } //para detalles completos

        private bool yaNotifico = false; //evita múltiples notificaciones


        //para título de programa en ejecución
        private string GetWindowText(IntPtr hWnd)
        {
            StringBuilder text = new StringBuilder(256);
            GetWindowText(hWnd, text, text.Capacity);
            return text.ToString();
        }

        //para clase
        private string GetClassName(IntPtr hWnd)
        {
            StringBuilder className = new StringBuilder(256);
            GetClassName(hWnd, className, className.Capacity);
            return className.ToString();
        }

        //para evento de cambio de energía
        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.StatusChange)
            {
                bool estaConectado = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Online;

                if (!estaConectado)
                {
                    CerrarVentanasAdvertencia();
                }
            }
        }

        //para cerrar aviso cuando se desconecta cargador
        private void CerrarVentanasAdvertencia()
        {
            List<Form> formulariosACerrar = new List<Form>();

            foreach (Form form in Application.OpenForms)
            {
                if (form is BatteryWarningForm || form is FullScreenNotifier)
                {
                    formulariosACerrar.Add(form);
                }
            }

            foreach (Form form in formulariosACerrar)
            {
                form.Close();
            }
        }

        //lo que sucede con la opción Configurar límite...
        private void ItemConfig_Click(object sender, EventArgs e)
        {
            ConfigForm configForm = new ConfigForm();

            DialogResult resultado = configForm.ShowDialog();

            if (resultado == DialogResult.OK)
            {
                yaNotifico = false;

                notifyIcon1.Text = $"NotiBatería - Límite: {Properties.Settings.Default.BatteryLimit}%";

                notifyIcon1.ShowBalloonTip(
                    2000,
                    "Configuración guardada",
                    $"Nuevo límite: {Properties.Settings.Default.BatteryLimit}%",
                    ToolTipIcon.Info
                );
            }
        }

        //fragmento de prueba
        private void AbrirConfiguracion()
        {
            ConfigForm configForm = new ConfigForm();
            if (configForm.ShowDialog() == DialogResult.OK)
            {
                yaNotifico = false;
                notifyIcon1.Text = $"NotiBatería - Límite: {Properties.Settings.Default.BatteryLimit}%";
            }
        }

        //Timer principal
        private void timer1_Tick(object sender, EventArgs e)
        {
            IntPtr hWnd = GetForegroundWindow();
            
            int batteryPercent = (int)(SystemInformation.PowerStatus.BatteryLifePercent * 100);

            int limite = Properties.Settings.Default.BatteryLimit;

            if (batteryPercent >= limite && !yaNotifico)
            {
                FullScreenType screenType = DetectFullScreenType();

                switch (screenType)
                {
                    case FullScreenType.Game: //para juegos

                       FullScreenNotifier notifier = new FullScreenNotifier();


                        ProgramarAvisoConSonido(9);
                        notifier.Show();
                        notifier.StartFadeOut(10);
                        break;

                    case FullScreenType.YouTube: //para videos

                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            
                            FullScreenNotifier notifierVideo = new FullScreenNotifier();

                            ProgramarAvisoConSonido(9);
                            notifierVideo.Show();
                            notifierVideo.BringToFront();
                            notifierVideo.Refresh();
                            notifierVideo.StartFadeOut(10);
                        });

                        break;

                    case FullScreenType.None:
                    default:

                        BatteryWarningForm warning = new BatteryWarningForm(batteryPercent, limite);
                        warning.Show();

                        break;
                }

                yaNotifico = true;
            }

            if (batteryPercent < limite)
            {
                yaNotifico = false;
            }
        }

        private enum FullScreenType //contiene las opciones anteriores
        {
            None,
            YouTube,
            Game
        }

        private FullScreenType DetectFullScreenType()
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow(); 
                if (hWnd == IntPtr.Zero)
                    return FullScreenType.None;

                string windowTitle = GetWindowText(hWnd);
                string className = GetClassName(hWnd);
                string tituloLower = windowTitle.ToLower();

                bool isFullScreen = IsTrueFullScreen(); //verifica si ocupa toda la pantalla

                if (!isFullScreen)
                    return FullScreenType.None;


                if (className.Contains("ApplicationFrameWindow") || className.Contains("Windows.UI.Core.CoreWindow"))
                {
                    // Películas y TV
                    if (windowTitle.Contains("Películas") || windowTitle.Contains("Movies"))
                    {
                        Console.WriteLine("Detectado: Películas y TV");
                        return FullScreenType.YouTube;
                    }

                    // Reproductor multimedia
                    if (windowTitle.Contains("Reproductor") || windowTitle.Contains("Media Player"))
                    {
                        Console.WriteLine("Detectado: Reproductor multimedia");
                        return FullScreenType.YouTube;
                    }

                    // Cualquier app moderna en fullscreen (por si acaso)
                    if (isFullScreen)
                    {
                        Console.WriteLine("App moderna en fullscreen detectada");
                        return FullScreenType.YouTube;
                    }
                }

                //por nombre de servicios streaming
                string[] streamingKeywords = {
            "Netflix", "HBO", "Crunchyroll", "Disney+", "Prime Video",
            "Amazon Video", "Paramount+", "Peacock", "Apple TV", "Pluto TV",
            "Viki", "Rakuten", "Funimation", "Hulu", "Max", "Star+",
            "Mubi", "Filmin", "Acorn TV", "BritBox", "Discovery+",
            "ESPN", "DAZN", "Twitch", "Vimeo", "Dailymotion"
        };

                foreach (string keyword in streamingKeywords)
                {
                    if (windowTitle.Contains(keyword))
                        return FullScreenType.YouTube;
                }

                // si es YouTube
                bool isYouTube = windowTitle.Contains("YouTube") ||
                                (className.Contains("Chrome") && windowTitle.Contains("YouTube"));

                if (isYouTube)
                    return FullScreenType.YouTube;

                //Por tipo de reproductor multimedia
                string[] mediaClasses = {
            "VLC", "WMPlayer", "WindowsMediaPlayer", "MediaPlayer",
            "MPC", "mpc-hc", "PotPlayer", "Daum", "KMPlayer"
        };

                foreach (string mediaClass in mediaClasses)
                {
                    if (className.Contains(mediaClass))
                        return FullScreenType.YouTube;
                }

                // por extensión
                string[] mediaTitles = {
            ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".mpg", ".mpeg"
        };

                foreach (string mediaTitle in mediaTitles)
                {
                    if (windowTitle.Contains(mediaTitle))
                        return FullScreenType.YouTube;
                }

                //por títulos de juegos
                bool esSims4 = tituloLower.Contains("sims") ||
                       tituloLower.Contains("sims 4") ||
                       tituloLower.Contains("the sims");

                bool esJuegoConocido = esSims4 ||
                                       tituloLower.Contains("game") ||
                                       tituloLower.Contains("play") ||
                                       tituloLower.Contains(" - ") ||
                                       tituloLower.Contains("™") ||
                                       tituloLower.Contains("®") ||
                                       tituloLower.Contains("epic") ||
                                       tituloLower.Contains("steam") ||
                                       tituloLower.Contains("origin") ||
                                       tituloLower.Contains("ubisoft") ||
                                       tituloLower.Contains("rockstar") ||
                                       tituloLower.Contains("blizzard") ||
                                       tituloLower.Contains("riot") ||
                                       tituloLower.Contains("valorant") ||
                                       tituloLower.Contains("league") ||
                                       tituloLower.Contains("lol") ||
                                       tituloLower.Contains("dota") ||
                                       tituloLower.Contains("csgo") ||
                                       tituloLower.Contains("fortnite") ||
                                       tituloLower.Contains("minecraft") ||
                                       tituloLower.Contains("roblox") ||
                                       tituloLower.Contains("palia") ||
                                       tituloLower.Contains("overcooked") ||
                                       tituloLower.Contains("poppy") ||
                                       tituloLower.Contains("sky");

                // Detección por clase de ventana (motores gráficos)
                string[] gameClasses = {
            "UnityWndClass", "UnrealWindow", "UnrealWnd", "SDL_app", "SDLWindow",
            "GLFW", "OpenGL", "DirectX", "D3D", "Valve001", "CEF",
            "ApplicationFrameWindow", "Windows.UI.Core.CoreWindow", "GxWindow",
            "Win32Window", "Qt5QWindow", "Qt5QWindowIcon", "wxWindow", "FNWND"
        };

                bool esJuegoPorClase = false;
                foreach (string gameClass in gameClasses)
                {
                    if (className.Contains(gameClass))
                    {
                        esJuegoPorClase = true;
                        break;
                    }
                }

                // Detección por ventana sin bordes
                int style = GetWindowLong(hWnd, GWL_STYLE);
                const int WS_CAPTION = 0x00C00000;
                const int WS_THICKFRAME = 0x00040000;
                bool hasBorders = (style & WS_CAPTION) != 0 || (style & WS_THICKFRAME) != 0;
                bool probableJuego = !hasBorders && isFullScreen;

                // Decisión final para juegos
                if (esSims4 || esJuegoConocido || esJuegoPorClase || probableJuego)
                {
                    return FullScreenType.Game;
                }

                //Última verificación
                string[] gameTitles = {
            "Sims", "Sim", "Game", "Play", "DirectX", "OpenGL", "Render"
        };

                foreach (string gameTitle in gameTitles)
                {
                    if (windowTitle.Contains(gameTitle))
                        return FullScreenType.Game;
                }

                
                return FullScreenType.Game;
            }
            catch (Exception ex) //en caso de error
            {
                Console.WriteLine($"Error en DetectFullScreenType: {ex.Message}");
                return FullScreenType.None;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            timer1.Start(); //activa el timer
        }
        //fragmento de pruebas
        private void ShowWindowsStyleNotification()
        {
            notifyIcon1.ShowBalloonTip(
                5000,
                "Batería casi llena",
                $"La batería ha alcanzado el {Properties.Settings.Default.BatteryLimit}%. Desconecta el cargador para prolongar su vida útil.",
                ToolTipIcon.Info
            );
        }

        //comprobar que realmente esté en pantalla completa y no pantalla maximizada 
        private bool IsTrueFullScreen()
        {
            try
            {
                IntPtr hWnd = GetForegroundWindow();
                if (hWnd == IntPtr.Zero)
                    return false;

                RECT windowRect = new RECT();
                GetWindowRect(hWnd, ref windowRect);

                int windowWidth = windowRect.Right - windowRect.Left;
                int windowHeight = windowRect.Bottom - windowRect.Top;

                Rectangle screenBounds = Screen.PrimaryScreen.Bounds;

                bool exactFullSize = (Math.Abs(windowWidth - screenBounds.Width) <= 5 &&
                                      Math.Abs(windowHeight - screenBounds.Height) <= 5);

                if (!exactFullSize)
                    return false;

                int style = GetWindowLong(hWnd, GWL_STYLE);
                const int WS_CAPTION = 0x00C00000;
                const int WS_THICKFRAME = 0x00040000;

                bool hasBorders = (style & WS_CAPTION) != 0 || (style & WS_THICKFRAME) != 0;

                return !hasBorders;
            }
            catch
            {
                return false;
            }
        }

        //fragmento que evita que usuario cierre por error el programa
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                this.Hide();

                notifyIcon1.ShowBalloonTip(2000, "NotiBatería",
                    "El programa sigue ejecutándose en segundo plano. Usa 'Salir' del menú para cerrarlo.",
                    ToolTipIcon.Info);
            }
            else
            {
                base.OnFormClosing(e);
            }
        }
        private void ProgramarAvisoConSonido(int segundosRetraso)
        {
            // Este timer es SOLO para el sonido
            Timer timerSonido = new Timer();
            timerSonido.Interval = segundosRetraso * 1000; 
            timerSonido.Tick += (s, e) =>
            {
                ((Timer)s).Stop();
                ((Timer)s).Dispose();

                // Reproducir sonido después del retraso
                try
                {
                    System.Reflection.Assembly a = System.Reflection.Assembly.GetExecutingAssembly();
                    using (System.IO.Stream stream = a.GetManifestResourceStream("NotBateria.Campana-6.wav"))
                    {
                        if (stream != null)
                        {
                            System.Media.SoundPlayer player = new System.Media.SoundPlayer(stream);
                            player.Play();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error al reproducir sonido: " + ex.Message);
                }
            };
            timerSonido.Start();

            // El aviso se muestra 10 segundos antes del desvanecimiento
            FullScreenNotifier notifier = new FullScreenNotifier();
            notifier.Show();
            notifier.StartFadeOut(10);
        }
    }
}