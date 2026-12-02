using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace NexoPad._02back
{
    class NotaItem
    {
        private EstadoNota? _estadoForzado;

        public string RutaCompleta { get; set; } = string.Empty;
        public string CarpetaPadre { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string ContenidoOriginal { get; set; } = string.Empty;
        public string ContenidoEditado { get; set; } = string.Empty;
        public EstadoNota Estado
        {
            get
            {
                if (_estadoForzado is EstadoNota.Error or EstadoNota.ExternamenteModificada)
                    return _estadoForzado.Value;

                if (string.IsNullOrWhiteSpace(RutaCompleta))
                    return EstadoNota.NuevaSinGuardar;

                return ContenidoOriginal != ContenidoEditado
                    ? EstadoNota.SinGuardar
                    : EstadoNota.Guardada;
            }
            set
            {
                _estadoForzado = value is EstadoNota.Error or EstadoNota.ExternamenteModificada
                    ? value
                    : null;
            }
        }
        public string Tipo { get; set; } = string.Empty;
        public string Categoria { get; set; } = "General";
        public string Tamanyo { get; set; } = string.Empty;
        public string Creado { get; set; } = string.Empty;
        public string Modificado { get; set; } = string.Empty;
        public string UltimoAcceso { get; set; } = string.Empty;

        public static NotaItem DesdeArchivo(string ruta)
        {
            var info = new FileInfo(ruta);
            string texto = File.ReadAllText(ruta);

            return new NotaItem
            {
                RutaCompleta = ruta,
                CarpetaPadre = info.DirectoryName ?? string.Empty,
                Nombre = Path.GetFileNameWithoutExtension(ruta).Trim(), // o Path.GetFileName(ruta) si quieres la extensión, 
                ContenidoOriginal = texto,
                ContenidoEditado = texto,
                Tipo = string.IsNullOrWhiteSpace(info.Extension) ? "Archivo" : info.Extension.ToUpperInvariant(),
                Categoria = "Nota",
                Tamanyo = $"{info.Length} bytes",
                Creado = info.CreationTime.ToString("g"),
                Modificado = info.LastWriteTime.ToString("g"),
                UltimoAcceso = info.LastAccessTime.ToString("g")
            };
        }

        public void MarcarComoGuardada()
        {
            ContenidoOriginal = ContenidoEditado;
            _estadoForzado = null;
        }
    }
}
