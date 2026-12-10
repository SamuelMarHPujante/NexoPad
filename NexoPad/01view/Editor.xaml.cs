using NexoPad._02back;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace NexoPad._01view
{
    /// <summary>
    /// Lógica de interacción para Editor.xaml
    /// </summary>
    public partial class Editor : Window
    {
        private readonly Dictionary<EstadoNota, (string Titulo, Brush Fondo)> _configuracionEstados = new()
        {
            [EstadoNota.Guardada]               = ("Guardada",          Brushes.Transparent),
            [EstadoNota.SinGuardar]             = ("Sin guardar",       new SolidColorBrush(Color.FromArgb(110, 255, 193, 7))),
            [EstadoNota.NuevaSinGuardar]        = ("Nueva sin guardar", new SolidColorBrush(Color.FromArgb(110, 255, 152, 0))),
            [EstadoNota.ExternamenteModificada] = ("Modificada fuera",  new SolidColorBrush(Color.FromArgb(110, 33, 150, 243))),
            [EstadoNota.Error]                  = ("Error",             new SolidColorBrush(Color.FromArgb(120, 244, 67, 54)))
        };
        private readonly Dictionary<string, TextBlock> _camposPropiedades = new();
        private GestionEditor gestor = new();
        private bool _cargandoNota;

        public Editor()
        {
            init();
            ListarFicheros();
        }

        public Editor(bool escanearHijas)
        {
            init();
            EscanearCarpeta(escanearHijas);
        }

        private void init()
        {
            InitializeComponent();
            gestor = new GestionEditor();

            InicializarCamposPropiedades();
            InicializarLeyendaEstados();
        }


        #region INICIALIZACIÓN DE ELEMENTOS XAML

        private void InicializarCamposPropiedades()
        {
            var definicionCampos = new[]
            {
                (Clave: "Estado",       Titulo: "Estado: ",        SeparadorDespues: true),
                (Clave: "Tipo",         Titulo: "Tipo: ",          SeparadorDespues: false),
                (Clave: "Categoria",    Titulo: "Categoría: ",     SeparadorDespues: false),
                (Clave: "Tamanyo",      Titulo: "Tamaño: ",        SeparadorDespues: true),
                (Clave: "Creado",       Titulo: "Creado: ",        SeparadorDespues: false),
                (Clave: "Modificado",   Titulo: "Modificado: ",    SeparadorDespues: false),
                (Clave: "UltimoAcceso", Titulo: "Último acceso: ", SeparadorDespues: false)
            };

            foreach (var campo in definicionCampos)
            {
                var textBlock = new TextBlock
                {
                    Text = campo.Titulo,
                    Tag = campo.Titulo
                };

                _camposPropiedades[campo.Clave] = textBlock;
                lbxPropiedades.Items.Add(new ListBoxItem { Content = textBlock });

                if (campo.SeparadorDespues)
                    lbxPropiedades.Items.Add(new Separator());
            }
        }

        private void InicializarLeyendaEstados()
        {
            pnlLeyendaEstados.Children.Clear();

            foreach (var (_, info) in _configuracionEstados)
            {
                var fila = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 2, 0, 2)
                };

                var cuadradito = new Border
                {
                    Width = 12,
                    Height = 12,
                    CornerRadius = new CornerRadius(2),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(153, 153, 153)),
                    BorderThickness = new Thickness(1),
                    Background = info.Fondo,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };

                var etiqueta = new TextBlock
                {
                    Text = info.Titulo,
                    VerticalAlignment = VerticalAlignment.Center
                };

                fila.Children.Add(cuadradito);
                fila.Children.Add(etiqueta);
                pnlLeyendaEstados.Children.Add(fila);
            }
        }

        #endregion


        #region MÉTODOS VARIOS

        private void ActualizarStatus(bool cargandoNota)
        {
            _cargandoNota = cargandoNota;
            txtStatus.Text = cargandoNota
                ? "Cargando..."
                : "Listo";
        }

        /// <summary>
        /// Devuelve true si Result es Yes y false si Result es No
        /// </summary>
        /// <param name="consulta"></param>
        /// <returns></returns>
        private bool PedirConfirmacion(string consulta)
        {
            return MessageBox.Show(
                consulta,
                "Confirmar acción",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No
            ) is MessageBoxResult.Yes;
        }

        private void EscanearCarpeta(bool escanearHijas)
        {
            int codigoProceso = gestor.SeleccionarYEscanearCarpeta(escanearHijas);
            if (codigoProceso == -1) MessageBox.Show("Ha habido un error o no hay archivos de texto en esta carpeta", "Error de escaneado");
            ListarFicheros();
        }

        private void RevisarNotasYEscanearCarpeta(bool escanearHijas)
        {
            GestionarNotasSinGuardar(confirmar: true);
            EscanearCarpeta(escanearHijas);
        }

        private void ProcesarGuardadoDe(NotaItem notaSeleccionada)
        {
            int codigoProceso = gestor.GuardarNota(notaSeleccionada);
            if (codigoProceso == -1)
                MessageBox.Show($"Hubo un error al intentar guardar {notaSeleccionada.NombreCompleto}", "Error de guardado");
        }

        private void GestionarNotasSinGuardar(bool confirmar)
        {
            List<NotaItem> sinGuardar = gestor.Notas
                .FindAll(n => n.Estado is EstadoNota.SinGuardar or EstadoNota.NuevaSinGuardar)
                .ToList();

            if (sinGuardar.Count == 0) 
                return;
            
            if (confirmar && PedirConfirmacion($"Tienes {sinGuardar.Count} notas sin guardar. ¿Seguro que deseas proceder sin guardar?"))
                return;

            foreach (NotaItem nota in sinGuardar)
            {
                Debug.WriteLine("Guardando " + nota.NombreCompleto);
                ProcesarGuardadoDe(nota);
            }
        }

        #endregion


        #region CAMPOS Y PROPIEDADES

        private void ActualizarCamposYPropiedades()
        {
            NotaItem? notaSeleccionada = GetNotaSeleccionada();
            string? estadoNota = FormatearEstado(notaSeleccionada?.Estado);

            var valores = new Dictionary<string, string?>
            {
                ["Tipo"]            = notaSeleccionada?.Tipo,
                ["Categoria"]       = notaSeleccionada?.Categoria,
                ["Tamanyo"]         = notaSeleccionada?.Tamanyo,
                ["Creado"]          = notaSeleccionada?.Creado,
                ["Modificado"]      = notaSeleccionada?.Modificado,
                ["UltimoAcceso"]    = notaSeleccionada?.UltimoAcceso,
                ["Estado"]          = estadoNota
            };

            foreach (var (clave, textBlock) in _camposPropiedades)
            {
                valores.TryGetValue(clave, out string? dato);
                EscribirCampo(textBlock, dato);
            }

            ActualizarStatus(cargandoNota: true);
            try
            {
                if (notaSeleccionada is null)
                {
                    tbxCarpetaPadre.Text = string.Empty;
                    tbxEditorTexto.Text = string.Empty;
                    return;
                }

                tbxCarpetaPadre.Text = notaSeleccionada.CarpetaPadre;
                tbxEditorTexto.Text = notaSeleccionada.ContenidoEditado;
            }
            finally
            {
                ActualizarStatus(cargandoNota: false);
            }
        }

        private void EscribirCampo(TextBlock? txtCampo, string? dato)
        {
            if (txtCampo is null) return;

            string? titulo = txtCampo.Tag as string ?? string.Empty;
            txtCampo.Text = string.IsNullOrWhiteSpace(dato)
                ? titulo + "<sin datos>"
                : titulo + dato;

        }

        private string? FormatearEstado(EstadoNota? estado)
        {
            return estado.HasValue && _configuracionEstados.TryGetValue(estado.Value, out var info)
                ? info.Titulo
                : null;
        }

        private void RefrescarEstadoEnPropiedades(NotaItem? nota)
        {
            if (!_camposPropiedades.TryGetValue("Estado", out TextBlock? txtEstado))
                return;

            string? dato = FormatearEstado(nota?.Estado);
            EscribirCampo(txtEstado, dato);
        }

        #endregion


        #region LISTA Y SELECCIÓN

        private void ListarFicheros()
        {
            lbxListaNotas.Items.Clear();

            var notas = gestor.Notas;
            int cantidad = notas.Count();

            if (cantidad > 0) {
                notas.Sort((n1, n2) => n1.NombreSimple.CompareTo(n2.NombreSimple));    
                foreach (var nota in notas)
                {
                    string nombreNota = string.IsNullOrEmpty(nota.NombreSimple)
                        ? "<sin título>"
                        : nota.NombreSimple;
                    var item = new ListBoxItem
                    {
                        Content = nombreNota,
                        Tag = nota
                    };

                    RefrescarEstiloItem(item);
                    lbxListaNotas.Items.Add(item);
                }
            }
            txtCantidadNotas.Text = $"{cantidad} notas";
            ActualizarCamposYPropiedades();
        }

        /// <summary>
        /// Cambia el fondo del nombre en la lísta según su estado
        /// </summary>
        /// <param name="item"></param>
        private void RefrescarEstiloItem(ListBoxItem item)
        {
            if (item.Tag is not NotaItem nota)
                return;

            item.Background = _configuracionEstados.TryGetValue(nota.Estado, out var info)
                ? info.Fondo
                : Brushes.Transparent;
        }

        /// <summary>
        /// Para uso de eventos automáticos por el sistema, el método padre ejecuta o no según el resultado
        /// </summary>
        /// <returns></returns>
        private NotaItem? GetNotaSeleccionada()
        {
            return lbxListaNotas.SelectedItem is ListBoxItem { Tag: NotaItem nota }
                ? nota
                : null;
        }

        /// <summary>
        /// Para uso en eventos iniciados activamente por el usuario, devuelve true si hay nota en la selección
        /// </summary>
        /// <param name="nota"></param>
        /// <returns></returns>
        private bool TryConGetNotaSeleccionada(out NotaItem? nota)
        {
            nota = GetNotaSeleccionada();
            if (nota is null)
            {
                MessageBox.Show("Por favor, selecciona una nota primero.", "Atención");
                return false;
            }
            return true;
        }

        #endregion


        #region EVENTOS EDICIÓN

        private void Crear_Click(object sender, RoutedEventArgs e)
        {
            throw new NotImplementedException();
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            ProcesarGuardadoDe(notaSeleccionada);
        }

        private void GuardarTodo_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            GestionarNotasSinGuardar(confirmar: false);
        }

        private void Borrar_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            if (!PedirConfirmacion($"¿Seguro que deseas borrar {notaSeleccionada.NombreCompleto}? Esta acción no se puede deshacer."))
                return;

            int codigoProceso = gestor.BorrarNota(notaSeleccionada);
            if (codigoProceso == -1)
                MessageBox.Show($"Hubo un error al intentar borrar {notaSeleccionada.NombreCompleto}", "Error de borrado");
        }

        private void Deshacer_Click(object sender, RoutedEventArgs e)
        {
            if (tbxEditorTexto.CanUndo) 
            { 
                tbxEditorTexto.Undo();
            }
        }

        private void Rehacer_Click(object sender, RoutedEventArgs e)
        {
            if (tbxEditorTexto.CanRedo) 
            { 
                tbxEditorTexto.Redo();
            }
        }

        #endregion


        #region EVENTOS CARPETAS

        private void VerCarpeta_Click(object sender, RoutedEventArgs e)
        {
            string rutaCarpeta = tbxCarpetaPadre.Text.Trim();
            if (!string.IsNullOrEmpty(rutaCarpeta) && Directory.Exists(rutaCarpeta))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = rutaCarpeta,
                    UseShellExecute = true
                });
            }
            else MessageBox.Show("La ruta es inválida o está vacía", "Error");
        }

        private void EscanearCarpetaUnica_Click(object sender, RoutedEventArgs e) => RevisarNotasYEscanearCarpeta(escanearHijas: false);

        private void EscanearCarpetaConHijas_Click(object sender, RoutedEventArgs e) => RevisarNotasYEscanearCarpeta(escanearHijas: true);

        #endregion


        #region EVENTOS ACTIVOS

        private void CopiarRuta_Click(object sender, RoutedEventArgs e) => Clipboard.SetText(tbxCarpetaPadre.Text);

        private void PegarRuta_Click(object sender, RoutedEventArgs e) => tbxCarpetaPadre.Text = Clipboard.GetText(); 

        private void BorrarRuta_Click(object sender, RoutedEventArgs e) => tbxCarpetaPadre.Clear();

        private void RefrescarLista_Click(object sender, RoutedEventArgs e) => ListarFicheros();

        private void RefrescarPropiedades_Click(object sender, RoutedEventArgs e) => ActualizarCamposYPropiedades();

        private void TogglePropiedades_Click(object sender, RoutedEventArgs e) 
        {
            panelPropiedades.Visibility = panelPropiedades.IsVisible
                    ? Visibility.Collapsed
                    : Visibility.Visible;
        }

        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            if (!PedirConfirmacion("¿Seguro que quieres salir? Los datos sin guardar se borrarán."))
                return;

            Environment.Exit(exitCode: 0);
        }

        #endregion


        #region EVENTOS PASIVOS

        private void ListaNotas_SelectionChanged(object sender, SelectionChangedEventArgs e) => ActualizarCamposYPropiedades();

        private void TextoEditorCambiado_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_cargandoNota)
                return;

            if (lbxListaNotas.SelectedItem is not ListBoxItem { Tag: NotaItem notaSeleccionada } itemSeleccionado)
                return;

            notaSeleccionada.ContenidoEditado = tbxEditorTexto.Text;
            RefrescarEstadoEnPropiedades(notaSeleccionada);
            RefrescarEstiloItem(itemSeleccionado);
        }

        private void CambiarRuta_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;
 
            if (!PedirConfirmacion("¿Estás seguro de que deseas cambiar la ruta de este archivo?"))
                return;
            
            string carpetaDestino = tbxCarpetaPadre.Text.Trim();
            int codigoProceso = gestor.CambiarRuta(notaSeleccionada, carpetaDestino);

            if (codigoProceso == -1)
                MessageBox.Show("La ruta no es válida o faltan permisos", "Error de traslado");
            else
            {
                tbxCarpetaPadre.Text = notaSeleccionada.CarpetaPadre;
                MessageBox.Show("Archivo movido con éxito", "Traslado exitoso");
            }
        }

        #endregion
    }
}
