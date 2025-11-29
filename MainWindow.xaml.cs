using System;
using System.Collections.Generic;
//AUMENTAR EL USO DE ESTE workspace
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Peluqueria
{
    /// <summary>
    /// Lógica de interacción para MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private DataClasseUserDataContext db;
        public MainWindow()
        {
            InitializeComponent();
            try
            {
                // 1. Conexión a la base de datos
                string conStr = ConfigurationManager.ConnectionStrings["Peluqueria.Properties.Settings.BDPeluqueriaConnectionString"].ConnectionString;
                db = new DataClasseUserDataContext(conStr);

                // NOTA: No se llama a CargarUsuariosListBox aquí, ya que no se necesita en el Login.
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al conectar o inicializar el DataContext: {ex.Message}", "Error de Conexión");
                this.Close();
            }
        }

        // ==========================================
        // MÉTODOS DE LOGIN Y NAVEGACIÓN
        // ==========================================

        /// <summary>
        /// Maneja el proceso de ingreso (autenticación).
        /// </summary>
        private void btnIngresar_Click(object sender, RoutedEventArgs e)
        {
            string login = txtNombre.Text.Trim();
            string password = pwdContra.Password.Trim();

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Ingrese el Login y la Contraseña para intentar ingresar.", "Faltan Datos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Consulta LINQ: Buscar el usuario que coincida con el login Y la contraseña
                var usuarioEncontrado = db.usuario
                    .FirstOrDefault(u => u.usuario_login == login && u.contrasena == password);

                if (usuarioEncontrado != null)
                {
                    // INGRESO EXITOSO
                    MessageBox.Show($"¡Bienvenido, {usuarioEncontrado.usuario_login}!\nCargo: {usuarioEncontrado.cargo}",
                                    "Ingreso Exitoso",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);

                    // Abrir la ventana de GESTIÓN
                    GestionWindow gestionWindow = new GestionWindow();
                    gestionWindow.Show();

                    // Ocultar la ventana de Login
                    this.Hide();
                }
                else
                {
                    // INGRESO FALLIDO
                    MessageBox.Show("Login o contraseña incorrectos.",
                                    "Fallo de Autenticación",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al intentar ingresar: {ex.Message}", "Error de DB");
            }
        }

        /// <summary>
        /// Botón "Abrir Gestión" (simula un acceso directo o un registro).
        /// </summary>
        private void btnAbrirGestion_Click(object sender, RoutedEventArgs e)
        {
            // Oculta la ventana actual de Login
            this.Hide();

            // Crea y muestra la ventana de Gestión
            GestionWindow gestionWindow = new GestionWindow();
            gestionWindow.Show();
        }

        private void btnSalir_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}