using System.IO;

namespace NexoPad._02back.recursos
{
    /// <summary>
    /// Centraliza las rutas de almacenamiento de los archivos de registro (logs) de la aplicación.
    /// </summary>
    public class RutasLogs
    {
        /// <summary>
        /// Obtiene la ruta absoluta del directorio donde se guardan los archivos de log.
        /// Se construye a partir del directorio base del ejecutable para evitar fallos con rutas relativas.
        /// </summary>
        public static string CarpetaLogs => Path.Combine(AppContext.BaseDirectory, "03data", "logs");

        /// <summary>
        /// Obtiene la ruta completa del archivo de log para la actividad general de la aplicación.
        /// </summary>
        public static string RutaLogApp => Path.Combine(CarpetaLogs, "nexopad.log");

        /// <summary>
        /// Obtiene la ruta completa del archivo de log destinado exclusivamente a errores y excepciones.
        /// </summary>
        public static string RutaLogErrores => Path.Combine(CarpetaLogs, "errores.log");
    }
}
