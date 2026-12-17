using NexoPad._02back;
using NexoPad._02back.recursos;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace NexoPad._01view.editor_notas
{
    public partial class EditorNotas
    {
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

            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Seleccionar carpeta de destino",
                Multiselect = false,
                InitialDirectory = Directory.Exists(notaSeleccionada!.CarpetaPadre)
                    ? notaSeleccionada.CarpetaPadre
                    : AppContext.BaseDirectory
            };

            if (dialog.ShowDialog() != true)
                return;

            if (!PedirConfirmacion($"¿Trasladar '{notaSeleccionada.NombreCompleto}' a '{dialog.FolderName}'?"))
                return;

            int codigoProceso = gestor.CambiarRuta(notaSeleccionada, dialog.FolderName);
            if (codigoProceso == -1)
            {
                MessageBox.Show("La ruta no es válida o faltan permisos", "Error de traslado");
                return;
            }

            tbxCarpetaPadre.Text = notaSeleccionada.CarpetaPadre;
            ActualizarCamposYPropiedades();
            MessageBox.Show("Archivo movido con éxito", "Traslado exitoso");
        }

        #endregion

        private void AbrirLogActividad_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Abriendo log de actividad desde el editor.", NivelLog.Info);
            RegistroLogs.AbrirLog(RutasLogs.RutaLogApp);
        }

        private void AbrirLogErrores_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Abriendo log de errores desde el editor.", NivelLog.Info);
            RegistroLogs.AbrirLog(RutasLogs.RutaLogErrores);
        }

        private void LimpiarLogs_Click(object sender, RoutedEventArgs e)
        {
            if (!PedirConfirmacion("¿Seguro que deseas borrar los archivos de log actuales?"))
                return;

            RegistroLogs.BorrarLog(RutasLogs.RutaLogApp);
            RegistroLogs.BorrarLog(RutasLogs.RutaLogErrores);
            RegistroLogs.Registrar("Logs limpiados desde el editor.", NivelLog.Info);
        }

        private void AcercaDe_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "NexoPad — Editor de notas en WPF/C#.\nGestión no bloqueante con trazabilidad de estados y logs.",
                "Acerca de NexoPad",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void DescartarCambios_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            if (!PedirConfirmacion($"¿Descartar los cambios no guardados en '{notaSeleccionada!.NombreCompleto}'?"))
                return;

            notaSeleccionada.ContenidoEditado = notaSeleccionada.ContenidoOriginal;

            ActualizarStatus(cargandoNota: true);
            try
            {
                tbxEditorTexto.Text = notaSeleccionada.ContenidoEditado;
            }
            finally
            {
                ActualizarStatus(cargandoNota: false);
            }

            if (lbxListaNotas.SelectedItem is ListBoxItem itemSeleccionado)
                RefrescarEstiloItem(itemSeleccionado);

            RefrescarEstadoEnPropiedades(notaSeleccionada);
            RegistroLogs.Registrar($"Cambios descartados en '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
        }
    }
}
