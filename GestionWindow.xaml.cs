using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;

namespace Peluqueria
{
    /// <summary>
    /// Lógica de interacción para GestionWindow.xaml
    /// </summary>
    public partial class GestionWindow : Window
    {
        private DataClasseUserDataContext db;
        public GestionWindow()
        {
            InitializeComponent();
            try
            {
                // 1. Conexión a la base de datos
                string conStr = ConfigurationManager.ConnectionStrings["Peluqueria.Properties.Settings.BDPeluqueriaConnectionString"].ConnectionString;
                db = new DataClasseUserDataContext(conStr);

                // 2. Cargar los usuarios al iniciar la gestión
                CargarUsuariosListBox();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al conectar o inicializar el DataContext: {ex.Message}", "Error de Conexión");
                // Cierra la ventana si no se puede conectar a la DB
                this.Close();
            }
        }

        // ==========================================
        // MÉTODOS BASE
        // ==========================================

        /// <summary>
        /// Carga todos los usuarios de la base de datos en el ListBox.
        /// </summary>
        private void CargarUsuariosListBox()
        {
            try
            {
                lstBxUsuarios.Items.Clear();

                // Consulta LINQ: Obtener todos los usuarios de la tabla
                var usuariosLogins = from u in db.usuario
                                     select u.usuario_login;

                foreach (var login in usuariosLogins)
                {
                    lstBxUsuarios.Items.Add(login);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar datos: {ex.Message}", "Error");
            }
        }

        // ==========================================
        // MANEJO DE SELECCIÓN DE LISTBOX
        // ==========================================

        private void lstBxUsuarios_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Cargar datos al seleccionar en la lista
            if (lstBxUsuarios.SelectedValue != null)
            {
                string loginSeleccionado = lstBxUsuarios.SelectedValue.ToString();

                // Buscar el usuario completo en la base de datos
                var usuarioSeleccionado = db.usuario
                    .FirstOrDefault(u => u.usuario_login == loginSeleccionado);

                if (usuarioSeleccionado != null)
                {
                    // Mostrar datos
                    txtNombre.Text = usuarioSeleccionado.usuario_login;
                    pwdContra.Password = usuarioSeleccionado.contrasena;
                    // Aquí podrías intentar obtener el correo o ID del empleado si fuera necesario
                }
            }
        }

        // ==========================================
        // MÉTODOS CRUD
        // ==========================================

        private void btnAceptar_Click(object sender, RoutedEventArgs e) // Crear/Añadir Usuario
        {
            try
            {
                string nuevoLogin = txtNombre.Text.Trim();
                string nuevaContrasena = pwdContra.Password.Trim();

                if (string.IsNullOrWhiteSpace(nuevoLogin) || string.IsNullOrWhiteSpace(nuevaContrasena))
                {
                    MessageBox.Show("El Login y la Contraseña son obligatorios.", "Advertencia");
                    return;
                }

                // Crear nueva instancia de Usuario
                usuario nuevoUsuario = new usuario()
                {
                    // ⚠️ AJUSTAR ID_EMPLEADO: Asegúrate de que este ID exista en tu tabla Empleado
                    id_empleado = 6,
                    usuario_login = nuevoLogin,
                    contrasena = nuevaContrasena,
                    cargo = "Empleado"
                };

                // Insertar y guardar cambios
                db.usuario.InsertOnSubmit(nuevoUsuario);
                db.SubmitChanges();

                MessageBox.Show($"Usuario '{nuevoUsuario.usuario_login}' registrado correctamente.", "Éxito");

                // Limpiar y recargar
                txtNombre.Clear();
                pwdContra.Clear();
                CargarUsuariosListBox();
            }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 2627)
            {
                MessageBox.Show("Error: El nombre de usuario (Login) ya existe.", "Error de DB");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar: {ex.Message}", "Error");
            }
        }

        private void btnActualizar_Click(object sender, RoutedEventArgs e) // Actualizar Contraseña
        {
            if (lstBxUsuarios.SelectedIndex == -1)
            {
                MessageBox.Show("Seleccione un usuario para actualizar.", "Advertencia");
                return;
            }

            string loginSeleccionado = lstBxUsuarios.SelectedItem.ToString();
            string nuevaContrasena = pwdContra.Password.Trim();

            if (string.IsNullOrWhiteSpace(nuevaContrasena))
            {
                MessageBox.Show("La contraseña no puede estar vacía.", "Advertencia");
                return;
            }

            try
            {
                // Buscar el objeto Usuario a actualizar
                var usuarioActualizar = db.usuario
                    .FirstOrDefault(u => u.usuario_login == loginSeleccionado);

                if (usuarioActualizar != null)
                {
                    // Modificar la contraseña
                    usuarioActualizar.contrasena = nuevaContrasena;

                    // Enviar los cambios
                    db.SubmitChanges();
                    MessageBox.Show($"Contraseña del usuario '{loginSeleccionado}' actualizada.", "Éxito");

                    // Limpiar campos
                    txtNombre.Clear();
                    pwdContra.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al actualizar: {ex.Message}", "Error");
            }
        }

        private void btnBorrar_Click(object sender, RoutedEventArgs e) // Borrar Usuario
        {
            if (lstBxUsuarios.SelectedIndex == -1)
            {
                MessageBox.Show("Seleccione un usuario para borrar.", "Advertencia");
                return;
            }

            string loginSeleccionado = lstBxUsuarios.SelectedItem.ToString();

            if (MessageBox.Show($"¿Está seguro de borrar al usuario '{loginSeleccionado}'?", "Confirmar borrado", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    // Buscar el objeto Usuario a eliminar
                    var usuarioEliminar = db.usuario
                        .FirstOrDefault(u => u.usuario_login == loginSeleccionado);

                    if (usuarioEliminar != null)
                    {
                        // Eliminar y enviar cambios
                        db.usuario.DeleteOnSubmit(usuarioEliminar);
                        db.SubmitChanges();

                        MessageBox.Show($"Usuario '{loginSeleccionado}' eliminado de la DB.", "Éxito");

                        // Recargar la lista y limpiar
                        CargarUsuariosListBox();
                        txtNombre.Clear();
                        pwdContra.Clear();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error al borrar: {ex.Message}", "Error");
                }
            }
        }

        // ==========================================
        // MÉTODOS DE NAVEGACIÓN
        // ==========================================

        private void btnVolverLogin_Click(object sender, RoutedEventArgs e)
        {
            // Crea y muestra la ventana de Login
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();

            // Cierra la ventana actual de Gestión
            this.Close();
        }
    }
}