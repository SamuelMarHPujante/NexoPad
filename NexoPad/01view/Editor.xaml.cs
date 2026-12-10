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
        private static readonly Brush BrushGuardada = Brushes.Transparent;
        private static readonly Brush BrushSinGuardar = new SolidColorBrush(Color.FromArgb(60, 255, 193, 7));           // Ámbar suave
        private static readonly Brush BrushNuevaSinGuardar = new SolidColorBrush(Color.FromArgb(60, 255, 152, 0));      // Naranja suave
        private static readonly Brush BrushModificadaExterna = new SolidColorBrush(Color.FromArgb(60, 33, 150, 243));   // Azul suave
        private static readonly Brush BrushError = new SolidColorBrush(Color.FromArgb(70, 244, 67, 54));                // Rojo suave

        private readonly Dictionary<string, TextBlock> _camposPropiedades = new();
        private static string? FormatearEstado(EstadoNota? estado) => estado switch
        {
            EstadoNota.Guardada                     =>      "Guardada",
            EstadoNota.SinGuardar                   =>      "Sin guardar",
            EstadoNota.NuevaSinGuardar              =>      "Nueva sin guardar",
            EstadoNota.ExternamenteModificada       =>      "Modificada fuera",
            EstadoNota.Error                        =>      "Error",
            _                                       =>      null
        };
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


        #region MÉTODOS VARIOS

        private void init()
        {
            InitializeComponent();
            gestor = new GestionEditor();
            InicializarCamposPropiedades();
        }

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
            GestionarNotasSinGuardar();
            EscanearCarpeta(escanearHijas);
        }

        private void ProcesarGuardado(NotaItem notaSeleccionada)
        {
            int codigoProceso = gestor.GuardarNota(notaSeleccionada);
            if (codigoProceso == -1)
                MessageBox.Show($"Hubo un error al guardar {notaSeleccionada.Nombre}", "Error de guardado");
        }

        #endregion


        #region CAMPOS Y PROPIEDADES

        private void InicializarCamposPropiedades()
        {
            var definicionCampos = new[]
            {
                (Clave: "Tipo", Titulo: "Tipo: ", SeparadorDespues: false),
                (Clave: "Categoria", Titulo: "Categoría: ", SeparadorDespues: false),
                (Clave: "Tamanyo", Titulo: "Tamaño: ", SeparadorDespues: true),
                (Clave: "Creado", Titulo: "Creado: ", SeparadorDespues: false),
                (Clave: "Modificado", Titulo: "Modificado: ", SeparadorDespues: false),
                (Clave: "UltimoAcceso", Titulo: "Último acceso: ", SeparadorDespues: true),
                (Clave: "Estado", Titulo: "Estado: ", SeparadorDespues: false)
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

        private void ActualizarCamposYPropiedades()
        {
            NotaItem? notaSeleccionada = GetNotaSeleccionada();
            string? estadoNota = FormatearEstado(notaSeleccionada?.Estado);

            var valores = new Dictionary<string, string?>
            {
                ["Tipo"] = notaSeleccionada?.Tipo,
                ["Categoria"] = notaSeleccionada?.Categoria,
                ["Tamanyo"] = notaSeleccionada?.Tamanyo,
                ["Creado"] = notaSeleccionada?.Creado,
                ["Modificado"] = notaSeleccionada?.Modificado,
                ["UltimoAcceso"] = notaSeleccionada?.UltimoAcceso,
                ["Estado"] = estadoNota
            };

            foreach (var (clave, textBlock) in _camposPropiedades)
            {
                valores.TryGetValue(clave, out string? dato);
                EscribirCampo(textBlock, dato);
            }

            _cargandoNota = true;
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
                _cargandoNota = false;
            }
        }

        private void EscribirCampo(TextBlock? txtCampo, string? dato)
        {
            string? titulo = txtCampo.Tag as string ?? string.Empty;
            txtCampo.Text = string.IsNullOrWhiteSpace(dato)
                ? titulo + "<sin datos>"
                : titulo + dato;

        }

        private void RefrescarEstadoEnPropiedades(NotaItem? nota)
        {
            if (!_camposPropiedades.TryGetValue("Estado", out TextBlock? txtEstado))
                return;

            string? dato = FormatearEstado(nota?.Estado);
            EscribirCampo(txtEstado, dato);
        }

        private void GestionarNotasSinGuardar()
        {
            List<NotaItem> sinGuardar = gestor.Notas
                .FindAll(n => n.Estado is not EstadoNota.Guardada)
                .ToList();

            if (sinGuardar.Count == 0) 
                return;

            if (PedirConfirmacion($"Tienes {sinGuardar.Count} notas sin guardar. ¿Seguro que deseas proceder sin guardar?"))
                return;

            foreach (NotaItem item in sinGuardar)
            {
                //TODO: guardar cambios
            }
        }

        #endregion


        #region LISTA Y SELECCIÓN

        private void ListarFicheros()
        {
            lbxListaNotas.Items.Clear();

            var notas = gestor.Notas;
            int cantidad = notas.Count();

            if (cantidad > 0) {
                notas.Sort((n1, n2) => n1.Nombre.CompareTo(n2.Nombre));    
                foreach (var nota in notas)
                {
                    string nombreNota = string.IsNullOrEmpty(nota.Nombre)
                        ? "<sin título>"
                        : nota.Nombre;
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

        private void RefrescarEstiloItem(ListBoxItem item)
        {
            if (item.Tag is not NotaItem nota)
                return;

            item.Background = nota.Estado switch
            {
                EstadoNota.Guardada                 =>      BrushGuardada,
                EstadoNota.SinGuardar               =>      BrushSinGuardar,
                EstadoNota.NuevaSinGuardar          =>      BrushNuevaSinGuardar,
                EstadoNota.ExternamenteModificada   =>      BrushModificadaExterna,
                EstadoNota.Error                    =>      BrushError,
                _                                   =>      BrushGuardada
            };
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
        /// Para uso en eventos iniciados activamente por el usuario, si hay nota en la selección, devuelve true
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


        #region EVENTOS MENU

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            ProcesarGuardado(notaSeleccionada);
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


        #region EVENTOS EDITOR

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

        private void ListaNotas_SelectionChanged(object sender, SelectionChangedEventArgs e) => ActualizarCamposYPropiedades();

        private void CopiarRuta_Click(object sender, RoutedEventArgs e) => Clipboard.SetText(tbxCarpetaPadre.Text);

        private void PegarRuta_Click(object sender, RoutedEventArgs e) => tbxCarpetaPadre.Text = Clipboard.GetText(); 

        private void BorrarRuta_Click(object sender, RoutedEventArgs e) => tbxCarpetaPadre.Clear();

        private void RefrescarPropiedades_Click(object sender, RoutedEventArgs e) => ActualizarCamposYPropiedades();

        private void TextoEditorCambiado_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_cargandoNota)
                return;

            if (lbxListaNotas.SelectedItem is not ListBoxItem { Tag: NotaItem notaSeleccionada } itemSeleccionado)
                return;

            notaSeleccionada.ContenidoEditado = tbxEditorTexto.Text;
            RefrescarEstiloItem(itemSeleccionado);
            RefrescarEstadoEnPropiedades(notaSeleccionada);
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
