using NexoPad._02back;
using NexoPad._02back.recursos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NexoPad._01view.editor_notas
{
    public partial class EditorNotas
    {
        private NotaItem? _notaActiva;

        private readonly Dictionary<EstadoNota, (string Titulo, Brush Fondo)> _configuracionEstados = new()
        {
            [EstadoNota.Guardada] = ("Guardada", Brushes.Transparent),
            [EstadoNota.SinGuardar] = ("Sin guardar", new SolidColorBrush(Color.FromArgb(110, 255, 193, 7))),
            [EstadoNota.NuevaSinGuardar] = ("Nueva sin guardar", new SolidColorBrush(Color.FromArgb(110, 255, 152, 0))),
            [EstadoNota.ExternamenteModificada] = ("Modificada fuera", new SolidColorBrush(Color.FromArgb(110, 33, 150, 243))),
            [EstadoNota.Error] = ("Error", new SolidColorBrush(Color.FromArgb(120, 244, 67, 54)))
        };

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

        private void ListarFicheros()
        {
            lbxListaNotas.Items.Clear();

            var notas = gestor.NotasListadas;
            int cantidad = notas.Count;

            if (cantidad > 0)
            {
                notas.Sort((n1, n2) => string.Compare(n1.NombreSimple, n2.NombreSimple, StringComparison.OrdinalIgnoreCase));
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
        /// Cambia el fondo del nombre en la lista según su estado.
        /// </summary>
        /// <param name="item">Elemento de la lista cuyo fondo se actualiza.</param>
        private void RefrescarEstiloItem(ListBoxItem item)
        {
            if (item.Tag is not NotaItem nota)
                return;

            item.Background = _configuracionEstados.TryGetValue(nota.Estado, out var info)
                ? info.Fondo
                : Brushes.Transparent;
        }

        /// <summary>
        /// Obtiene la nota seleccionada actualmente en la lista o <c>null</c> si no hay selección.
        /// </summary>
        private NotaItem? GetNotaSeleccionada()
        {
            return lbxListaNotas.SelectedItem is ListBoxItem { Tag: NotaItem nota }
                ? nota
                : null;
        }

        /// <summary>
        /// Comprueba si hay una nota seleccionada para acciones iniciadas por el usuario y muestra aviso si no existe.
        /// </summary>
        /// <param name="nota">Nota seleccionada o <c>null</c> si no hay ninguna.</param>
        /// <returns><c>true</c> si hay nota seleccionada; <c>false</c> en caso contrario.</returns>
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
    }
}