using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NexoPad._02back.recursos
{
    public class ficheros_logs
    {
        private const string _carpetaLogs = "..\\..\\..\\03data\\logs\\";

        //TODO: ajustar
        public const string _rutaLogUsuario = _carpetaLogs + "userLog.log";
        public const string _rutaLogAlumno = _carpetaLogs + "alumnoLog.log";
    }
}
