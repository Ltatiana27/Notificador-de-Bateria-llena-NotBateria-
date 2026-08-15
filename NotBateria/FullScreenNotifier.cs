//importación de namespaces
using System;
using System.Drawing;
using System.Runtime.InteropServices; //sirve para que el código C# se comunique con las API nativas de Windows
using System.Windows.Forms;
using System.Media;

namespace NotBateria
{
    public partial class FullScreenNotifier : Form
    {
        // DECLARACIONES P/Invoke
        
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        //constantes de orden Z
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        
        //Flags para SetWindowPos
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_FRAMECHANGED = 0x0020;

        //Estilos extendidos de ventana
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TRANSPARENT = 0x00000020;

        //Otras constantes
        private const int GWL_EXSTYLE = -20;
        private const int SW_SHOWNA = 0x0008; // Show window without activating
        private const int SW_SHOWNOACTIVATE = 0x0004;

        //Variables de instancia
        private Timer keepOnTopTimer;
        private Timer fadeTimer;
        private double opacity = 1.0;

        //Constructor
        public FullScreenNotifier()
        {
            InitializeComponent();
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;

        }

        //Propiedades especiales
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_LAYERED;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // Aplicar estilos adicionales
            int currentStyle = GetWindowLong(this.Handle, GWL_EXSTYLE);
            SetWindowLong(this.Handle, GWL_EXSTYLE,currentStyle | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_LAYERED | WS_EX_TRANSPARENT);

            // Posicionar
            Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(
                workingArea.Right - this.Width - 20,
                workingArea.Bottom - this.Height - 20
            );

            // FORZAR a estar al frente
            SetWindowPos(this.Handle, HWND_TOPMOST, this.Location.X, this.Location.Y, this.Width, this.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);

            ShowWindow(this.Handle, SW_SHOWNA);

            BringWindowToTop(this.Handle);

            // Forzar repaint
            this.Refresh();
            Application.DoEvents();
        }

        //Evita interacción de usuario con ventana de alerta
        protected override void WndProc(ref Message m)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 0x0003;
            

            if (m.Msg == WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)MA_NOACTIVATE;
                return;
            }

            base.WndProc(ref m);
        }

        public void ShowWithoutActivating()
        {
            ShowWindow(this.Handle, SW_SHOWNA);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        //muestra notificacipon sobre aplicaciones
        public void StartFadeOut(int seconds)
        {

            keepOnTopTimer = new Timer();
            keepOnTopTimer.Interval = 100; // cada 100ms fuerza a estar al frente
            keepOnTopTimer.Tick += (s, e) =>
            {
                if (!this.IsDisposed && this.Visible)
                {
                    SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                    BringWindowToTop(this.Handle);
                    this.Refresh();
                }
            };

            keepOnTopTimer.Start();

            //Timer de desvanecimiento
            fadeTimer = new Timer();
            fadeTimer.Interval = 50;
            fadeTimer.Tick += (s, e) =>
            {
                opacity -= 0.01; //1%
                if (opacity <= 0)
                {
                    keepOnTopTimer.Stop();
                    keepOnTopTimer.Dispose();
                    
                    fadeTimer.Stop();
                    fadeTimer.Dispose();

                    this.Close();
                }
                else
                {
                    this.Opacity = opacity;
                }
            };

            //Timer antes de comenzar desvanecimiento
            Timer delayTimer = new Timer();
            delayTimer.Interval = seconds * 1000;
            delayTimer.Tick += (s, e) =>
            {
                delayTimer.Stop();
                delayTimer.Dispose();
                fadeTimer.Start();
            };
            delayTimer.Start();

            this.BringToFront();
            this.Refresh();
            Application.DoEvents();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            keepOnTopTimer?.Stop();
            keepOnTopTimer?.Dispose();
            fadeTimer?.Stop();
            fadeTimer?.Dispose();
            base.OnFormClosing(e);
        }
        // Evento que se dispara cuando el formulario está completamente visible
        public event EventHandler FormularioVisible;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // Disparar el evento cuando el formulario ya se mostró
            FormularioVisible?.Invoke(this, EventArgs.Empty);

            SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            BringWindowToTop(this.Handle);

            // Forzar visibilidad
            this.BringToFront();
            this.Refresh();
        }
    }
}