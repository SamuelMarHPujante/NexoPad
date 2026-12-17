using NexoPad._01view.editor_notas;
using NexoPad._02back;
using NexoPad._02back.recursos;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace NexoPad._01view
{
    /// <summary>
    /// Ventana principal de inicio de NexoPad con acceso al editor, escaneo de carpetas y gestión rápida de logs.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly Dictionary<Button, Func<Window>> _pantallas;

        /// <summary>
        /// Inicializa la ventana principal y configura las rutas de lanzamiento de las vistas.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();

            _pantallas = new Dictionary<Button, Func<Window>>
            {
                [btnAbrirEditor] = () => new EditorNotas(),
                [btnEscanearYEditar] = () => new EditorNotas(escanearHijas: false),
                [btnEscanearTodasYEditar] = () => new EditorNotas(escanearHijas: true)
            };
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("MainWindow iniciada.", NivelLog.Info);
            btnAbrirLogApp.ToolTip = $"Abrir log de actividad ({RutasLogs.RutaLogApp})";
            btnAbrirLogErrores.ToolTip = $"Abrir log de errores ({RutasLogs.RutaLogErrores})";
        }

        private void Menus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button emisor || !_pantallas.TryGetValue(emisor, out var crearPantalla))
                return;

            RegistroLogs.Registrar($"Abriendo ventana desde '{emisor.Name}'.", NivelLog.Info);

            this.Hide();
            try
            {
                Window pantalla = crearPantalla();
                pantalla.ShowDialog();
            }
            catch (Exception ex)
            {
                RegistroLogs.Registrar($"Error al abrir pantalla desde '{emisor.Name}'.", NivelLog.Error, ex: ex);
                MessageBox.Show("No se pudo abrir la ventana solicitada. Revisa el registro de errores.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                this.Show();
            }
        }

        private void Log_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button emisor)
                return;

            if (emisor == btnAbrirLogApp)
            {
                RegistroLogs.AbrirLog(RutasLogs.RutaLogApp);
            }
            else if (emisor == btnAbrirLogErrores)
            {
                RegistroLogs.AbrirLog(RutasLogs.RutaLogErrores);
            }
            else if (emisor == btnBorrarLogs)
            {
                var confirmacion = MessageBox.Show(
                    "¿Seguro que deseas borrar los archivos de log actuales?",
                    "Confirmar borrado de logs",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);

                if (confirmacion != MessageBoxResult.Yes)
                    return;

                RegistroLogs.BorrarLog(RutasLogs.RutaLogApp);
                RegistroLogs.BorrarLog(RutasLogs.RutaLogErrores);
                RegistroLogs.Registrar("Archivos de log reiniciados por el usuario.", NivelLog.Info);
            }
        }

        private void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            RegistroLogs.Registrar("Cerrando MainWindow y finalizando sesión.", NivelLog.Info);
        }
    }
}