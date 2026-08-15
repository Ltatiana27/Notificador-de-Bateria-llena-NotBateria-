//importación de namespaces
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NotBateria
{
    public partial class ConfigForm : Form
    {
        //controles y se carga el valor guardado
        public ConfigForm()
        {
            InitializeComponent();
            CargarConfiguracion();
        }

        //asigna límite guardado al control
        private void CargarConfiguracion()
        {
            numericUpDown1.Value = Properties.Settings.Default.BatteryLimit;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.BatteryLimit = (int)numericUpDown1.Value;
            Properties.Settings.Default.Save();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
