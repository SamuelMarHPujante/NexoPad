using NexoPad._02back;
using NexoPad._02back.recursos;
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

namespace NexoPad._01view.editor_notas
{
    /// <summary>
    /// Lógica de interacción para EditorNotas.xaml
    /// </summary>
    public partial class EditorNotas : Window
    {
        private GestionEditor gestor = new();
        private bool _cargandoNota;

        public EditorNotas()
        {
            init();
            ListarFicheros();
        }

        public EditorNotas(bool escanearHijas)
        {
            init();
            EscanearCarpeta(escanearHijas);
        }

        private void init()
        {
            InitializeComponent();
            gestor = new GestionEditor();

            InicializarCamposPropiedades();
            InicializarLeyendaEstados();
        }

        private void ActualizarStatus(bool cargandoNota)
        {
            _cargandoNota = cargandoNota;
            txtStatus.Text = cargandoNota
                ? "Cargando..."
                : "Listo";
        }

        /// <summary>
        /// Lanza un <c>MessageBox</c> para consultar al usuario si proceder ante un proceso 
        /// </summary>
        /// <param name="consulta">Pregunta que muestra al usuario en el <c>MessageBox</c></param>
        /// <returns>
        /// <c>true</c> si <c>MessageBoxResult</c> es Yes y <c>false</c> si es No
        /// </returns>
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

        #region CARPETAS

        private void EscanearCarpeta(bool escanearHijas)
        {
            int codigoProceso = gestor.SeleccionarYEscanearCarpeta(escanearHijas);
            if (codigoProceso == -1) MessageBox.Show("Ha habido un error o no hay archivos de texto en esta carpeta", "Error de escaneado");
            ListarFicheros();
        }

        private void RevisarNotasYEscanearCarpeta(bool escanearHijas)
        {
            GestionarNotasSinGuardar(confirmar: true);
            EscanearCarpeta(escanearHijas);
        }

        #endregion


        #region GUARDADO

        private void ProcesarGuardadoDe(NotaItem notaSeleccionada)
        {
            int codigoProceso = gestor.GuardarNota(notaSeleccionada);
            if (codigoProceso == -1)
                MessageBox.Show($"Hubo un error al intentar guardar {notaSeleccionada.NombreCompleto}", "Error de guardado");
        }

        private void GestionarNotasSinGuardar(bool confirmar)
        {
            List<NotaItem> sinGuardar = gestor.NotasListadas
                .FindAll(n => n.Estado is EstadoNota.SinGuardar or EstadoNota.NuevaSinGuardar)
                .ToList();

            if (sinGuardar.Count == 0) 
                return;
            
            if (confirmar && PedirConfirmacion($"Tienes {sinGuardar.Count} notas sin guardar. ¿Seguro que deseas proceder sin guardar?"))
                return;

            foreach (NotaItem nota in sinGuardar)
            {
                Debug.WriteLine("Guardando " + nota.NombreCompleto);
                ProcesarGuardadoDe(nota);
            }
        }
        
        #endregion
    }
}
