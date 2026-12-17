using Microsoft.Win32;
using NexoPad._02back.recursos;
using System.IO;
using System.Text;

namespace NexoPad._02back
{
    /// <summary>
    /// Gestiona las operaciones de archivo sobre <see cref="NotaItem"/> y devuelve códigos de proceso:
    /// <c>0</c> si la operación se completó correctamente o <c>-1</c> si ocurrió un fallo.
    /// </summary>
    class GestionEditor
    {
        private readonly HashSet<string> _extensiones = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt",
            ".md",
            ".gitignore"
        };

        /// <summary>
        /// Obtiene o establece la colección de notas cargadas actualmente en memoria.
        /// </summary>
        public List<NotaItem> NotasListadas { get; set; } = new();

        #region Lectura y escritura

        /// <summary>
        /// Crea una nueva nota en memoria o en disco. Pendiente de definir parámetros y flujo final.
        /// </summary>
        /// <returns><c>-1</c> mientras no esté implementado.</returns>
        public int CrearNota()
        {
            RegistroLogs.Registrar("CrearNota invocado pero aún no está implementado.", NivelLog.Aviso);
            return -1;
        }

        /// <summary>
        /// Guarda el contenido editado de una nota en su ruta de archivo y actualiza su estado a guardada.
        /// </summary>
        /// <param name="notaPorGuardar">Nota que se va a escribir en disco.</param>
        /// <returns><c>0</c> si se guardó correctamente; <c>-1</c> en caso contrario.</returns>
        public int GuardarNota(NotaItem notaPorGuardar)
        {
            try
            {
                string rutaNota = notaPorGuardar.RutaCompleta;
                if (string.IsNullOrWhiteSpace(rutaNota))
                {
                    RegistroLogs.Registrar($"No se puede guardar '{notaPorGuardar.NombreCompleto}': ruta vacía.", NivelLog.Aviso);
                    return -1;
                }

                File.WriteAllText(rutaNota, notaPorGuardar.ContenidoEditado, Encoding.UTF8);
                notaPorGuardar.MarcarComoGuardada();

                RegistroLogs.Registrar($"Nota guardada: '{rutaNota}'.", NivelLog.Info);
                return 0;
            }
            catch (Exception ex)
            {
                notaPorGuardar.Estado = EstadoNota.Error;
                RegistroLogs.Registrar($"Error al guardar la nota '{notaPorGuardar.NombreCompleto}'.", NivelLog.Error, ex: ex);
                return -1;
            }
        }

        /// <summary>
        /// Elimina del disco el archivo asociado a la nota indicada.
        /// </summary>
        /// <param name="notaPorBorrar">Nota cuyo archivo se desea eliminar.</param>
        /// <returns><c>0</c> si se eliminó correctamente; <c>-1</c> en caso contrario.</returns>
        public int BorrarNota(NotaItem notaPorBorrar)
        {
            try
            {
                string rutaNota = notaPorBorrar.RutaCompleta;
                if (string.IsNullOrWhiteSpace(rutaNota))
                {
                    RegistroLogs.Registrar($"No se puede borrar '{notaPorBorrar.NombreCompleto}': ruta vacía.", NivelLog.Aviso);
                    return -1;
                }

                if (File.Exists(rutaNota))
                    File.Delete(rutaNota);

                notaPorBorrar.MarcarComoGuardada();
                RegistroLogs.Registrar($"Nota eliminada: '{rutaNota}'.", NivelLog.Info);
                return 0;
            }
            catch (Exception ex)
            {
                notaPorBorrar.Estado = EstadoNota.Error;
                RegistroLogs.Registrar($"Error al borrar la nota '{notaPorBorrar.NombreCompleto}'.", NivelLog.Error, ex: ex);
                return -1;
            }
        }

        #endregion

        #region Escaneo, estados y cambio de ruta

        /// <summary>
        /// Aplica o limpia un estado puntual (<see cref="EstadoNota.Error"/> o <see cref="EstadoNota.ExternamenteModificada"/>) en la nota.
        /// </summary>
        /// <param name="nota">Nota objetivo.</param>
        /// <param name="estado">Estado puntual a establecer o <c>null</c> para limpiar el estado forzado.</param>
        public void EstablecerEstadoPuntual(NotaItem nota, EstadoNota? estado)
        {
            if (estado is EstadoNota.Error or EstadoNota.ExternamenteModificada)
            {
                nota.Estado = estado.Value;
                RegistroLogs.Registrar($"Estado puntual '{estado.Value}' aplicado a '{nota.NombreCompleto}'.", NivelLog.Aviso);
            }
            else
            {
                nota.Estado = EstadoNota.Guardada;
            }
        }

        /// <summary>
        /// Abre un selector de carpeta y carga las notas compatibles encontradas según se indiquen subcarpetas o no.
        /// </summary>
        /// <param name="escanearHijas"><c>true</c> para incluir subdirectorios; <c>false</c> solo para la carpeta seleccionada.</param>
        /// <returns><c>0</c> si se cargaron notas o se canceló el diálogo; <c>-1</c> si no hubo archivos o ocurrió un error.</returns>
        public int SeleccionarYEscanearCarpeta(bool escanearHijas)
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    Title = "Escanear carpeta",
                    Multiselect = false
                };

                if (dialog.ShowDialog() != true)
                    return 0;

                string carpetaPath = dialog.FolderName;
                SearchOption opcionEscaneo = escanearHijas
                    ? SearchOption.AllDirectories
                    : SearchOption.TopDirectoryOnly;

                var archivosHallados = Directory.EnumerateFiles(carpetaPath, "*", opcionEscaneo)
                    .Where(ruta => _extensiones.Contains(Path.GetExtension(ruta)))
                    .Select(NotaItem.DesdeArchivo)
                    .ToList();

                if (archivosHallados.Count == 0)
                {
                    RegistroLogs.Registrar($"No se encontraron notas compatibles en '{carpetaPath}'.", NivelLog.Aviso);
                    return -1;
                }

                NotasListadas = archivosHallados;
                RegistroLogs.Registrar($"Escaneadas {archivosHallados.Count} notas en '{carpetaPath}' (hijas={escanearHijas}).", NivelLog.Info);
                return 0;
            }
            catch (Exception ex)
            {
                RegistroLogs.Registrar("Error al escanear carpeta.", NivelLog.Error, ex: ex);
                return -1;
            }
        }

        /// <summary>
        /// Traslada el archivo de una nota a una carpeta de destino y actualiza sus propiedades de ruta.
        /// </summary>
        /// <param name="notaPorMover">Nota a trasladar.</param>
        /// <param name="carpetaDestino">Directorio destino donde se moverá el archivo.</param>
        /// <returns><c>0</c> si se trasladó o la ruta ya coincidía; <c>-1</c> si hubo error de validación, permisos o E/S.</returns>
        public int CambiarRuta(NotaItem notaPorMover, string carpetaDestino)
        {
            try
            {
                string rutaOriginal = notaPorMover.RutaCompleta;
                if (string.IsNullOrWhiteSpace(rutaOriginal) || string.IsNullOrWhiteSpace(carpetaDestino))
                {
                    RegistroLogs.Registrar("Traslado cancelado: ruta original o carpeta destino vacía.", NivelLog.Aviso);
                    return -1;
                }

                if (!File.Exists(rutaOriginal))
                {
                    RegistroLogs.Registrar($"Traslado fallido: no existe el archivo origen '{rutaOriginal}'.", NivelLog.Error);
                    return -1;
                }

                string nombreArchivo = Path.GetFileName(rutaOriginal);
                string rutaArchivoDestino = Path.Combine(carpetaDestino, nombreArchivo);

                if (string.Equals(
                        Path.GetFullPath(rutaOriginal),
                        Path.GetFullPath(rutaArchivoDestino),
                        StringComparison.OrdinalIgnoreCase))
                {
                    RegistroLogs.Registrar($"Traslado omitido: origen y destino son idénticos ('{rutaArchivoDestino}').", NivelLog.Info);
                    return 0;
                }

                string? ubicacionFinal = Path.GetDirectoryName(rutaArchivoDestino);
                if (!string.IsNullOrEmpty(ubicacionFinal))
                    Directory.CreateDirectory(ubicacionFinal);

                File.Move(rutaOriginal, rutaArchivoDestino, overwrite: true);
                notaPorMover.RutaCompleta = rutaArchivoDestino;
                notaPorMover.CarpetaPadre = ubicacionFinal ?? string.Empty;

                RegistroLogs.Registrar($"Nota trasladada de '{rutaOriginal}' a '{rutaArchivoDestino}'.", NivelLog.Info);
                return 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                RegistroLogs.Registrar($"Error al trasladar la nota '{notaPorMover.NombreCompleto}' a '{carpetaDestino}'.", NivelLog.Error, ex: ex);
                return -1;
            }
        }

        #endregion
    }
}