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
    public partial class GestionCitas : Window
    {
        private DataClasseUserDataContext db;

        public GestionCitas()
        {
            InitializeComponent();
            try
            {
                // 1. Conexión DB
                string conStr = ConfigurationManager.ConnectionStrings["Peluqueria.Properties.Settings.BDPeluqueriaConnectionString"].ConnectionString;
                db = new DataClasseUserDataContext(conStr);

                // 2. Cargar Datos Iniciales
                CargarCatalogos();
                CargarCitas();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error de conexión: {ex.Message}");
                this.Close();
            }
        }

        // ===============================================
        // CARGA DE DATOS
        // ===============================================

        private void CargarCatalogos()
        {
            // Llenar ComboBox Cliente
            cmbCliente.ItemsSource = db.cliente.ToList();

            // Llenar ComboBox Empleado
            cmbEmpleado.ItemsSource = db.empleado.ToList();

            // Llenar ListBox Servicios (para selección múltiple)
            lstServicios.ItemsSource = db.servicio.ToList();
        }

        /// <summary>
        /// Consulta Compleja LINQ similar a tu PHP/SQL:
        /// Hace JOINs y luego concatena los servicios en memoria.
        /// </summary>
        private void CargarCitas()
        {
            // 1. Obtenemos los datos planos de la Cita
            // Nota: En LINQ to SQL usamos propiedades de navegación (c.cliente, c.empleado) definidas en el .dbml
            var queryBase = from c in db.cita
                            orderby c.fecha descending
                            select new
                            {
                                c.id_cita,
                                c.fecha, // DateTime
                                c.hora_inicio,
                                c.estado,
                                c.id_cliente,
                                c.id_empleado,
                                NombreCliente = c.cliente.nombre,
                                NombreEmpleado = c.empleado.nombre
                            };

            // 2. Ejecutamos la consulta base (.ToList()) para traer los datos a memoria
            var listaTemporal = queryBase.ToList();

            // 3. Proyección final en Memoria para hacer el "GROUP_CONCAT" de servicios
            // Esto es necesario porque SQL Server/LINQ no soporta string.Join dentro de la consulta traducida.
            var listaVisual = listaTemporal.Select(item => new CitaViewModel
            {
                Id = item.id_cita,
                Fecha = item.fecha,
                FechaStr = item.fecha.ToString("dd/MM/yyyy"),
                Hora = item.hora_inicio,
                Estado = item.estado,
                IdCliente = item.id_cliente,
                IdEmpleado = item.id_empleado,
                Cliente = item.NombreCliente,
                Empleado = item.NombreEmpleado,

                // Subconsulta para obtener nombres de servicios de esta cita
                ServiciosConcatenados = ObtenerServiciosDeCita(item.id_cita)
            }).ToList();

            dgCitas.ItemsSource = listaVisual;
        }

        private string ObtenerServiciosDeCita(int idCita)
        {
            // Buscamos en la tabla intermedia 'citaservicio'
            var nombres = from cs in db.citaservicio
                          where cs.id_cita == idCita
                          select cs.servicio.nombre;

            return string.Join(", ", nombres);
        }

        // ===============================================
        // SELECCIÓN EN DATAGRID
        // ===============================================
        private void dgCitas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgCitas.SelectedItem is CitaViewModel item)
            {
                // Mapear datos simples
                cmbCliente.SelectedValue = item.IdCliente;
                cmbEmpleado.SelectedValue = item.IdEmpleado;
                dpFecha.SelectedDate = item.Fecha;
                txtHora.Text = item.Hora;
                cmbEstado.Text = item.Estado;

                // Mapear selección múltiple de Servicios
                // 1. Limpiar selección
                lstServicios.SelectedItems.Clear();

                // 2. Obtener IDs de servicios de esta cita
                var idsServicios = db.citaservicio
                                     .Where(cs => cs.id_cita == item.Id)
                                     .Select(cs => cs.id_servicio)
                                     .ToList();

                // 3. Seleccionarlos visualmente en el ListBox
                foreach (var serv in lstServicios.Items)
                {
                    // Asumiendo que 'serv' es un objeto de tipo 'servicio'
                    var objServicio = serv as servicio;
                    if (objServicio != null && idsServicios.Contains(objServicio.id_servicio))
                    {
                        lstServicios.SelectedItems.Add(serv);
                    }
                }
            }
        }

        // ===============================================
        // CRUD - OPERACIONES
        // ===============================================

        private void btnCrear_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarEntradas()) return;

            try
            {
                // 1. Crear Objeto Cita
                cita nuevaCita = new cita
                {
                    id_cliente = (int)cmbCliente.SelectedValue,
                    id_empleado = (int)cmbEmpleado.SelectedValue,
                    fecha = dpFecha.SelectedDate.Value,
                    hora_inicio = txtHora.Text,
                    estado = cmbEstado.Text
                };

                // 2. Guardar Cita (para generar el ID)
                db.cita.InsertOnSubmit(nuevaCita);
                db.SubmitChanges(); // Aquí se genera nuevaCita.id_cita

                // 3. Guardar Servicios (Tabla Intermedia)
                foreach (servicio serv in lstServicios.SelectedItems)
                {
                    citaservicio cs = new citaservicio
                    {
                        id_cita = nuevaCita.id_cita,
                        id_servicio = serv.id_servicio
                    };
                    db.citaservicio.InsertOnSubmit(cs);
                }

                db.SubmitChanges();
                MessageBox.Show("Cita agendada correctamente.");
                CargarCitas();
                LimpiarFormulario();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear: " + ex.Message);
            }
        }

        private void btnActualizar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCitas.SelectedItem == null)
            {
                MessageBox.Show("Seleccione una cita para actualizar.");
                return;
            }
            if (!ValidarEntradas()) return;

            var item = (CitaViewModel)dgCitas.SelectedItem;

            try
            {
                // 1. Obtener cita original de la DB
                var citaEditar = db.cita.SingleOrDefault(c => c.id_cita == item.Id);

                if (citaEditar != null)
                {
                    // 2. Actualizar datos base
                    citaEditar.id_cliente = (int)cmbCliente.SelectedValue;
                    citaEditar.id_empleado = (int)cmbEmpleado.SelectedValue;
                    citaEditar.fecha = dpFecha.SelectedDate.Value;
                    citaEditar.hora_inicio = txtHora.Text;
                    citaEditar.estado = cmbEstado.Text;

                    // 3. ACTUALIZAR RELACIÓN N:M (Borrar viejos -> Insertar nuevos)

                    // A) Borrar servicios previos
                    var serviciosPrevios = db.citaservicio.Where(cs => cs.id_cita == item.Id);
                    db.citaservicio.DeleteAllOnSubmit(serviciosPrevios);

                    // B) Insertar nuevos seleccionados
                    foreach (servicio serv in lstServicios.SelectedItems)
                    {
                        citaservicio cs = new citaservicio
                        {
                            id_cita = item.Id,
                            id_servicio = serv.id_servicio
                        };
                        db.citaservicio.InsertOnSubmit(cs);
                    }

                    // 4. Guardar todo
                    db.SubmitChanges();
                    MessageBox.Show("Cita actualizada correctamente.");
                    CargarCitas();
                    LimpiarFormulario();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al actualizar: " + ex.Message);
            }
        }

        private void btnBorrar_Click(object sender, RoutedEventArgs e)
        {
            if (dgCitas.SelectedItem == null)
            {
                MessageBox.Show("Seleccione una cita para borrar.");
                return;
            }

            var item = (CitaViewModel)dgCitas.SelectedItem;

            if (MessageBox.Show("¿Está seguro de eliminar esta cita?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    // 1. Borrar dependencias primero (Servicios asociados)
                    var serviciosAsociados = db.citaservicio.Where(cs => cs.id_cita == item.Id);
                    db.citaservicio.DeleteAllOnSubmit(serviciosAsociados);

                    // 2. Borrar la cita
                    var citaBorrar = db.cita.SingleOrDefault(c => c.id_cita == item.Id);
                    if (citaBorrar != null) db.cita.DeleteOnSubmit(citaBorrar);

                    db.SubmitChanges();
                    CargarCitas();
                    LimpiarFormulario();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al borrar: " + ex.Message);
                }
            }
        }

        private void btnLimpiar_Click(object sender, RoutedEventArgs e)
        {
            LimpiarFormulario();
        }

        private void btnVolver_Click(object sender, RoutedEventArgs e)
        {
            MainWindow login = new MainWindow();
            login.Show();
            this.Close();
        }

        // ===============================================
        // UTILIDADES
        // ===============================================

        private void LimpiarFormulario()
        {
            cmbCliente.SelectedIndex = -1;
            cmbEmpleado.SelectedIndex = -1;
            dpFecha.SelectedDate = DateTime.Today;
            txtHora.Clear();
            cmbEstado.SelectedIndex = 0; // Pendiente
            lstServicios.SelectedItems.Clear();
            dgCitas.SelectedIndex = -1;
        }

        private bool ValidarEntradas()
        {
            if (cmbCliente.SelectedValue == null || cmbEmpleado.SelectedValue == null)
            {
                MessageBox.Show("Debe seleccionar Cliente y Empleado.");
                return false;
            }
            if (dpFecha.SelectedDate == null || string.IsNullOrWhiteSpace(txtHora.Text))
            {
                MessageBox.Show("Debe ingresar Fecha y Hora.");
                return false;
            }
            return true;
        }
    }

    // Clase auxiliar para mostrar datos en el DataGrid de forma limpia
    public class CitaViewModel
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public string FechaStr { get; set; }
        public string Hora { get; set; }
        public string Estado { get; set; }
        public int IdCliente { get; set; }
        public string Cliente { get; set; }
        public int IdEmpleado { get; set; }
        public string Empleado { get; set; }
        public string ServiciosConcatenados { get; set; }
    }
}
