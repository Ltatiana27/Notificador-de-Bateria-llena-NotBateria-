//importación de Namespaces
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Media;

namespace NotBateria
{
    public partial class BatteryWarningForm : Form
    {
        private void BatteryWarningForm_Load(object sender, EventArgs e)
        {
            
        }

        //ventana de advertencia con valores recibidos
        public BatteryWarningForm(int porcentaje, int limite)
        {
            InitializeComponent();

            // Configurar propiedades
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.ControlBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.TopMost = true;
            this.Width = 450;  
            this.Height = 180; 
            this.Text = "Alerta de batería";
            this.ShowInTaskbar = false;

            // Título (centrado aproximado)
            Label lblTitulo = new Label();
            lblTitulo.Text = "⚠️ BATERÍA CASI LLENA";
            lblTitulo.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblTitulo.ForeColor = Color.DarkOrange;
            lblTitulo.Location = new Point(20, 20);
            lblTitulo.AutoSize = true;

            // Mensaje
            Label lblMensaje = new Label();
            lblMensaje.Text = $"La batería está al {porcentaje}%.\n" +
                              "Desconecta el cargador para cuidarla.";
            lblMensaje.Location = new Point(20, 60);
            lblMensaje.AutoSize = true;

            // Botón - centrado en la parte inferior
            Button btnCerrar = new Button();
            btnCerrar.Text = "Entendido";
            btnCerrar.Size = new Size(100, 30);

            // Calcular posición centrada horizontalmente
            int xCentrado = (this.Width - btnCerrar.Width) / 2;
            btnCerrar.Location = new Point(xCentrado, 105);

            btnCerrar.Click += (s, e) => this.Close();

            this.Controls.Add(lblTitulo);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(btnCerrar);

            this.AcceptButton = btnCerrar;

            try
            {
                // Obtiene el ensamblado actual y busca el sonido incrustado
                System.Reflection.Assembly a = System.Reflection.Assembly.GetExecutingAssembly();
                
                using (System.IO.Stream s = a.GetManifestResourceStream("NotBateria.Campana-6.wav"))
                {
                    if (s != null)
                    {
                        SoundPlayer player = new SoundPlayer(s);
                        player.Play(); 
                    }
                }
            }
            catch (Exception ex)
            {
                // Si no se encuentra el sonido o hay un error, simplemente no suena.
                Console.WriteLine("Error al reproducir sonido: " + ex.Message);
            }
        }
        protected override bool ShowWithoutActivation
        {
            get { return true; } // No roba el foco
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
        }

        private void btnEntendido_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
