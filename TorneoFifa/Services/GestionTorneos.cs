using System;
using System.Collections.Generic;
using System.Text;
using TorneoFifa.Models;    // Para poder usar la clase Torneo

namespace TorneoFifa.Services
{
    /// <summary>
    /// Clase estática que guarda los torneos registrados mientras la app está abierta
    /// y cuál es el TORNEO ACTUAL (el último registrado).
    /// Así todas las páginas (Registro, Inscripción...) trabajan con el mismo torneo.
    /// Es "static" para que haya una sola lista para toda la app.
    /// Los datos se guardan en la base de datos SQLite a través de GestionBD.
    /// </summary>
    public static class GestionTorneos
    {
        // MIEMBROS PRIVADOS
        private static List<Torneo> _torneos = new List<Torneo>();    // Torneos registrados
        private static Torneo? _torneoActual = null;                   // El "?" indica que puede estar vacío

        // PROPIEDADES
        /// <summary>
        /// Lista de todos los torneos registrados
        /// </summary>
        public static List<Torneo> Torneos
        {
            get { return _torneos; }
        }

        #region METODOS PUBLICOS

        /// <summary>
        /// Registra un torneo nuevo y lo deja como torneo actual
        /// (la pizarra lo llama RegistrarTorneo(Torneo obj))
        /// </summary>
        /// <param name="torneo">Torneo ya creado y validado</param>
        /// <exception cref="ArgumentException"></exception>
        public static void RegistrarTorneo(Torneo torneo)
        {
            // 1.- Comprobación de que no existe ya un torneo con el mismo nombre y año
            foreach (Torneo registrado in _torneos)
            {
                if (registrado.Nombre == torneo.Nombre && registrado.Anio == torneo.Anio)
                    throw new ArgumentException($"ERROR: Ya existe el torneo {torneo.Nombre} {torneo.Anio}");
            }

            // 1.1.- NUEVO (BD): también se comprueba en la base de datos (UNIQUE nombre + año)
            if (GestionBD.ExisteTorneo(torneo.Nombre, torneo.Anio))
                throw new ArgumentException($"ERROR: Ya existe el torneo {torneo.Nombre} {torneo.Anio}");

            // 2.- NUEVO (BD): se guarda en la tabla TORNEOS (le asigna su código)
            GestionBD.GuardarTorneo(torneo);

            // 3.- Se añade a la lista y pasa a ser el torneo actual
            _torneos.Add(torneo);
            _torneoActual = torneo;
        }

        /// <summary>
        /// Devuelve el torneo actual (el último registrado)
        /// </summary>
        /// <returns>Torneo actual</returns>
        /// <exception cref="ArgumentException"></exception>
        public static Torneo ObtenerTorneoActual()
        {
            // 1.- NUEVO: si se acaba de eliminar el torneo actual y queda alguno en la lista,
            //     pasa a ser actual el último de la lista
            if (_torneoActual == null && _torneos.Count > 0)
                _torneoActual = _torneos[_torneos.Count - 1];

            // 1.1.- NUEVO (BD): al abrir la app no hay torneo en memoria: se carga el último de la BD
            if (_torneoActual == null)
            {
                _torneoActual = GestionBD.CargarUltimoTorneo();
                if (_torneoActual != null)
                    _torneos.Add(_torneoActual);
            }

            // 2.- Comprobación de que hay algún torneo registrado
            if (_torneoActual == null)
                throw new ArgumentException("ERROR: Primero debe registrar un torneo");

            return _torneoActual;
        }

        /// <summary>
        /// NUEVO: Elimina el torneo actual (por ejemplo si se creó con un dato mal).
        /// Solo se puede mientras no se hayan generado los emparejamientos.
        /// Se borra de la BD, de la lista y deja de ser el torneo actual.
        /// </summary>
        /// <exception cref="ArgumentException"></exception>
        public static void EliminarTorneoActual()
        {
            // Recursos
            Torneo torneo;

            // 1.- Torneo actual (lanza excepción si no hay ninguno)
            torneo = ObtenerTorneoActual();

            // 2.- Comprobación de que todavía no se ha empezado a jugar
            if (torneo.Partidos.Count > 0)
                throw new ArgumentException("ERROR: No se puede eliminar un torneo que ya tiene emparejamientos");

            // 3.- Se borra de la BD (torneo, inscripciones y partidos)
            GestionBD.EliminarTorneo(torneo);

            // 4.- Se quita de la lista y deja de haber torneo actual
            //     (la próxima vez que se pida, pasa a ser actual el anterior, si queda alguno)
            _torneos.Remove(torneo);
            _torneoActual = null;
        }

        #endregion
    }
}