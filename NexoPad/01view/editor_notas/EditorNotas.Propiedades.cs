using NexoPad._02back;
using NexoPad._02back.recursos;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace NexoPad._01view.editor_notas
{
    public partial class EditorNotas
    {
        private readonly Dictionary<string, TextBlock> _camposPropiedades = new();

        private void InicializarCamposPropiedades()
        {
            lbxPropiedades.Items.Clear();
            _camposPropiedades.Clear();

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

        private void ActualizarCamposYPropiedades()
        {
            NotaItem? notaSeleccionada = GetNotaSeleccionada();
            _notaActiva = notaSeleccionada;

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
            if (txtCampo is null)
                return;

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
    }
}