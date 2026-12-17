using NexoPad._02back.recursos;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace NexoPad._02back
{
    /// <summary>
    /// Define los niveles de gravedad disponibles para clasificar las entradas del log.
    /// </summary>
    public enum NivelLog
    {
        /// <summary>
        /// Eventos informativos sobre el flujo normal de la aplicación.
        /// </summary>
        Info,

        /// <summary>
        /// Situaciones inusuales o advertencias que no impiden continuar la ejecución.
        /// </summary>
        Aviso,

        /// <summary>
        /// Fallos críticos o excepciones que interrumpen una operación.
        /// </summary>
        Error
    }

    /// <summary>
    /// Proporciona utilidades seguras para escribir, abrir y eliminar archivos de registro (logs).
    /// </summary>
    public static class RegistroLogs
    {
        private static readonly object _lock = new();

        /// <summary>
        /// Escribe una nueva línea en el archivo de log indicado, creando la carpeta contenedora si no existe.
        /// Es seguro para uso concurrente y no lanza excepciones si falla la escritura.
        /// </summary>
        /// <param name="mensaje">Texto descriptivo del evento que se desea registrar.</param>
        /// <param name="nivel">Nivel de gravedad del registro (por defecto, <see cref="NivelLog.Info"/>).</param>
        /// <param name="rutaArchivo">
        /// Ruta del archivo destino. Si es nula o vacía, se enruta automáticamente a <see cref="RutasLogs.RutaLogErrores"/>
        /// para errores o a <see cref="RutasLogs.RutaLogApp"/> para el resto de niveles.
        /// </param>
        /// <param name="ex">Excepción opcional asociada al evento; si se proporciona, se añade su tipo y mensaje.</param>
        public static void Registrar(
            string mensaje,
            NivelLog nivel = NivelLog.Info,
            string? rutaArchivo = null,
            Exception? ex = null)
        {
            string destino = string.IsNullOrWhiteSpace(rutaArchivo)
                ? (nivel == NivelLog.Error ? RutasLogs.RutaLogErrores : RutasLogs.RutaLogApp)
                : rutaArchivo;

            try
            {
                string? carpeta = Path.GetDirectoryName(destino);
                if (!string.IsNullOrWhiteSpace(carpeta))
                    Directory.CreateDirectory(carpeta);

                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                string linea = $"{timestamp} [{nivel}] {mensaje}";
                if (ex is not null)
                    linea += $"{Environment.NewLine}    Exception: {ex.GetType().Name}: {ex.Message}";

                lock (_lock)
                {
                    using var writer = new StreamWriter(destino, append: true, Encoding.UTF8);
                    writer.WriteLine(linea);
                }
            }
            catch (Exception falloLog)
            {
                Debug.WriteLine($"Error escribiendo en log '{destino}': {falloLog.Message}");
            }
        }

        /// <summary>
        /// Abre el archivo de log especificado utilizando la aplicación predeterminada del sistema operativo.
        /// Si el archivo no existe, registra una advertencia.
        /// </summary>
        /// <param name="rutaArchivo">
        /// Ruta del archivo de log a abrir. Si es nula o vacía, se abre <see cref="RutasLogs.RutaLogApp"/>.
        /// </param>
        public static void AbrirLog(string? rutaArchivo = null)
        {
            string destino = string.IsNullOrWhiteSpace(rutaArchivo)
                ? RutasLogs.RutaLogApp
                : rutaArchivo;

            if (!File.Exists(destino))
            {
                Registrar("Se intentó abrir un archivo de log que no existe.", NivelLog.Aviso, destino);
                return;
            }

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = destino,
                    UseShellExecute = true
                };
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                Registrar($"Error al abrir el log '{destino}'.", NivelLog.Error, RutasLogs.RutaLogErrores, ex);
            }
        }

        /// <summary>
        /// Elimina el archivo de log especificado si existe en el disco.
        /// </summary>
        /// <param name="rutaArchivo">
        /// Ruta del archivo de log a eliminar. Si es nula o vacía, se elimina <see cref="RutasLogs.RutaLogApp"/>.
        /// </param>
        public static void BorrarLog(string? rutaArchivo = null)
        {
            string destino = string.IsNullOrWhiteSpace(rutaArchivo)
                ? RutasLogs.RutaLogApp
                : rutaArchivo;

            if (!File.Exists(destino))
                return;

            try
            {
                lock (_lock)
                {
                    File.Delete(destino);
                }
            }
            catch (Exception ex)
            {
                Registrar($"Error al borrar el log '{destino}'.", NivelLog.Error, RutasLogs.RutaLogErrores, ex);
            }
        }
    }
}