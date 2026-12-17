using NexoPad._02back;
using NexoPad._02back.recursos;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace NexoPad._01view.editor_notas
{
    public partial class EditorNotas
    {
        #region EVENTOS VARIOS

        private void Salir_Click(object sender, RoutedEventArgs e)
        {
            if (!PedirConfirmacion("¿Seguro que quieres salir? Los datos sin guardar se borrarán."))
            {
                RegistroLogs.Registrar("Salida cancelada por el usuario desde el editor.", NivelLog.Info);
                return;
            }

            RegistroLogs.Registrar("Saliendo del editor por solicitud del usuario.", NivelLog.Info);
            Environment.Exit(exitCode: 0);
        }

        private void AcercaDe_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Abierto diálogo 'Acerca de'.", NivelLog.Info);
            MessageBox.Show(
                "NexoPad — Editor de notas en WPF/C#.\nGestión no bloqueante con trazabilidad de estados y logs.",
                "Acerca de NexoPad",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        #endregion

        #region EVENTOS CON CARPETAS

        private void VerCarpeta_Click(object sender, RoutedEventArgs e)
        {
            string rutaCarpeta = tbxCarpetaPadre.Text.Trim();
            string origen = sender is Button btn && !string.IsNullOrWhiteSpace(btn.Name)
                ? btn.Name
                : nameof(VerCarpeta_Click);

            RegistroLogs.Registrar($"Abriendo directorio desde '{origen}'.", NivelLog.Info);

            if (!string.IsNullOrEmpty(rutaCarpeta) && Directory.Exists(rutaCarpeta))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = rutaCarpeta,
                    UseShellExecute = true
                });
                RegistroLogs.Registrar($"Directorio abierto desde el editor: '{rutaCarpeta}'.", NivelLog.Info);
            }
            else
            {
                RegistroLogs.Registrar($"No se pudo abrir el directorio: '{rutaCarpeta}'.", NivelLog.Aviso);
                MessageBox.Show("La ruta del archivo es inválida o está vacía.", "Error al abrir directorio");
            }
        }

        private void EscanearCarpetaUnica_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Solicitado escaneo de carpeta única.", NivelLog.Info);
            RevisarNotasYEscanearCarpeta(escanearHijas: false);
        }

        private void EscanearCarpetaConHijas_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Solicitado escaneo de carpeta con subcarpetas.", NivelLog.Info);
            RevisarNotasYEscanearCarpeta(escanearHijas: true);
        }

        private void CambiarRutaNota_Click(object sender, RoutedEventArgs e)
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
            {
                RegistroLogs.Registrar($"Selección de carpeta cancelada al trasladar '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
                return;
            }

            if (!PedirConfirmacion($"¿Trasladar '{notaSeleccionada.NombreCompleto}' a '{dialog.FolderName}'?"))
            {
                RegistroLogs.Registrar($"Traslado cancelado por el usuario para '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
                return;
            }

            int codigoProceso = gestor.CambiarRuta(notaSeleccionada, dialog.FolderName);
            if (codigoProceso == -1)
            {
                RegistroLogs.Registrar($"Error al trasladar '{notaSeleccionada.NombreCompleto}' a '{dialog.FolderName}'.", NivelLog.Error);
                MessageBox.Show("La ruta no es válida o faltan permisos", "Error de traslado");
                return;
            }

            tbxCarpetaPadre.Text = notaSeleccionada.CarpetaPadre;
            ActualizarCamposYPropiedades();
            RegistroLogs.Registrar($"Nota '{notaSeleccionada.NombreCompleto}' trasladada a '{notaSeleccionada.CarpetaPadre}'.", NivelLog.Info);
            MessageBox.Show("Archivo movido con éxito", "Traslado exitoso");
        }

        #endregion

        #region EVENTOS CON NOTAS

        private void Crear_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Pulsado 'Crear nota' (funcionalidad pendiente de implementar).", NivelLog.Aviso);
            MessageBox.Show("La creación de nuevas notas aún está en desarrollo.", "Próximamente", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Guardar_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            RegistroLogs.Registrar($"Guardando nota '{notaSeleccionada!.NombreCompleto}'.", NivelLog.Info);
            ProcesarGuardadoDe(notaSeleccionada);

            if (lbxListaNotas.SelectedItem is ListBoxItem itemSeleccionado)
                RefrescarEstiloItem(itemSeleccionado);

            RefrescarEstadoEnPropiedades(notaSeleccionada);
        }

        private void GuardarTodo_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Solicitado 'Guardar todo'.", NivelLog.Info);
            GestionarNotasSinGuardar(confirmar: false);

            foreach (var item in lbxListaNotas.Items.OfType<ListBoxItem>())
                RefrescarEstiloItem(item);

            RefrescarEstadoEnPropiedades(GetNotaSeleccionada());
        }

        private void Borrar_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            if (!PedirConfirmacion($"¿Seguro que deseas borrar {notaSeleccionada!.NombreCompleto}? Esta acción no se puede deshacer."))
            {
                RegistroLogs.Registrar($"Borrado cancelado para '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
                return;
            }

            RegistroLogs.Registrar($"Borrando nota '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
            int codigoProceso = gestor.BorrarNota(notaSeleccionada);
            if (codigoProceso == -1)
            {
                RegistroLogs.Registrar($"Fallo al borrar la nota '{notaSeleccionada.NombreCompleto}'.", NivelLog.Error);
                MessageBox.Show($"Hubo un error al intentar borrar {notaSeleccionada.NombreCompleto}", "Error de borrado");
            }
            else
            {
                ListarFicheros();
            }
        }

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

        private void Deshacer_Click(object sender, RoutedEventArgs e)
        {
            NotaItem? notaActual = GetNotaSeleccionada();
            if (!tbxEditorTexto.CanUndo)
            {
                RegistroLogs.Registrar("Deshacer omitido: no hay acciones pendientes en el editor.", NivelLog.Info);
                return;
            }

            if (notaActual is not null && tbxEditorTexto.Text == notaActual.ContenidoOriginal)
            {
                RegistroLogs.Registrar($"Deshacer detenido en el contenido original de '{notaActual.NombreCompleto}'.", NivelLog.Info);
                return;
            }

            tbxEditorTexto.Undo();
            RegistroLogs.Registrar("Acción de deshacer ejecutada en el editor.", NivelLog.Info);
        }

        private void Rehacer_Click(object sender, RoutedEventArgs e)
        {
            if (!tbxEditorTexto.CanRedo)
            {
                RegistroLogs.Registrar("Rehacer omitido: no hay acciones para rehacer en el editor.", NivelLog.Info);
                return;
            }

            tbxEditorTexto.Redo();
            RegistroLogs.Registrar("Acción de rehacer ejecutada en el editor.", NivelLog.Info);
        }

        #endregion

        #region EVENTOS CON LA LISTA

        private void RefrescarLista_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Refrescando lista de notas.", NivelLog.Info);
            ListarFicheros();
        }

        private void ListaNotas_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            NotaItem? seleccionada = GetNotaSeleccionada();
            RegistroLogs.Registrar(
                seleccionada is null
                    ? "Selección de nota limpiada."
                    : $"Nota seleccionada: '{seleccionada.NombreCompleto}'.",
                NivelLog.Info);

            ActualizarCamposYPropiedades();
        }

        #endregion

        #region EVENTOS CON LAS PROPIEDADES

        private void TogglePropiedades_Click(object sender, RoutedEventArgs e)
        {
            panelPropiedades.Visibility = panelPropiedades.IsVisible
                ? Visibility.Collapsed
                : Visibility.Visible;

            RegistroLogs.Registrar($"Alterada visibilidad de propiedades a '{panelPropiedades.IsVisible}'.", NivelLog.Info);
        }

        private void RefrescarPropiedades_Click(object sender, RoutedEventArgs e)
        {
            RegistroLogs.Registrar("Refrescando panel de propiedades.", NivelLog.Info);
            ActualizarCamposYPropiedades();
        }

        private void DescartarCambios_Click(object sender, RoutedEventArgs e)
        {
            if (!TryConGetNotaSeleccionada(out NotaItem? notaSeleccionada))
                return;

            if (!PedirConfirmacion($"¿Descartar los cambios no guardados en '{notaSeleccionada!.NombreCompleto}'?"))
            {
                RegistroLogs.Registrar($"Descarte de cambios cancelado en '{notaSeleccionada.NombreCompleto}'.", NivelLog.Info);
                return;
            }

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

        #endregion

        #region EVENTOS DE LOGS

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
            {
                RegistroLogs.Registrar("Limpieza de logs cancelada por el usuario.", NivelLog.Info);
                return;
            }

            RegistroLogs.BorrarLog(RutasLogs.RutaLogApp);
            RegistroLogs.BorrarLog(RutasLogs.RutaLogErrores);
            RegistroLogs.Registrar("Logs limpiados desde el editor.", NivelLog.Info);
        }

        #endregion
    }
}