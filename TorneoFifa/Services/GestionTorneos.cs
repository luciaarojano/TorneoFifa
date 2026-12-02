using System;
using System.Collections.Generic;
using System.Text;
using TorneoFifa.Models;    // Para poder usar la clase Torneo

namespace TorneoFifa.Services
{
    /// <summary>
    /// Clase estática que guarda los torneos registrados mientras la app está abierta
    /// y cuál es el TORNEO ACTUAL (el que se está usando: el último registrado
    /// o el que se haya elegido en la lista de "Mis torneos").
    /// Así todas las páginas (Registro, Inscripción...) trabajan con el mismo torneo.
    /// Es "static" para que haya una sola lista para toda la app.
    /// Los datos se guardan en la base de datos SQLite a través de GestionBD.
    /// </summary>
    public static class GestionTorneos
    {
        // MIEMBROS PRIVADOS
        private static List<Torneo> _torneos = new List<Torneo>();    // Torneos registrados
        private static Torneo? _torneoActual = null;                   // El "?" indica que puede estar vacío
        private static bool _cargados = false;                         // NUEVO: true cuando ya se han leído de la BD

        // PROPIEDADES
        /// <summary>
        /// Lista de todos los torneos registrados
        /// (la primera vez se cargan de la BD)
        /// </summary>
        public static List<Torneo> Torneos
        {
            get
            {
                CargarDeBD();
                return _torneos;
            }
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
            // 0.- NUEVO: se cargan antes los torneos que ya había en la BD
            CargarDeBD();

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
        /// Devuelve el torneo actual (el que se está usando)
        /// </summary>
        /// <returns>Torneo actual</returns>
        /// <exception cref="ArgumentException"></exception>
        public static Torneo ObtenerTorneoActual()
        {
            // 1.- NUEVO (BD): la primera vez se cargan los torneos de la BD
            CargarDeBD();

            // 2.- Si no hay ninguno elegido, pasa a ser actual el último de la lista (el más nuevo)
            if (_torneoActual == null && _torneos.Count > 0)
                _torneoActual = _torneos[_torneos.Count - 1];

            // 3.- Comprobación de que hay algún torneo registrado
            if (_torneoActual == null)
                throw new ArgumentException("ERROR: Primero debe registrar un torneo");

            return _torneoActual;
        }

        /// <summary>
        /// NUEVO: Cambia el torneo actual por otro de la lista
        /// (las demás páginas pasan a trabajar con ese torneo)
        /// </summary>
        /// <param name="codTorneo">Código del torneo</param>
        /// <exception cref="ArgumentException"></exception>
        public static void SeleccionarTorneo(int codTorneo)
        {
            _torneoActual = BuscarTorneo(codTorneo);
        }

        /// <summary>
        /// NUEVO: Elimina un torneo (por ejemplo si se creó con un dato mal).
        /// Solo se puede mientras no se hayan generado los emparejamientos.
        /// Se borra de la BD y de la lista; si era el actual, deja de serlo.
        /// </summary>
        /// <param name="codTorneo">Código del torneo</param>
        /// <exception cref="ArgumentException"></exception>
        public static void EliminarTorneo(int codTorneo)
        {
            // Recursos
            Torneo torneo;

            // 1.- Búsqueda del torneo (lanza excepción si no está)
            torneo = BuscarTorneo(codTorneo);

            // 2.- Comprobación de que todavía no se ha empezado a jugar
            if (torneo.Partidos.Count > 0)
                throw new ArgumentException("ERROR: No se puede eliminar un torneo que ya tiene emparejamientos");

            // 3.- Se borra de la BD (torneo, inscripciones y partidos)
            GestionBD.EliminarTorneo(torneo);

            // 4.- Se quita de la lista
            _torneos.Remove(torneo);

            // 5.- Si era el actual, deja de haber torneo actual
            //     (la próxima vez que se pida, pasa a ser actual el más nuevo que quede)
            if (_torneoActual == torneo)
                _torneoActual = null;
        }

        /// <summary>
        /// NUEVO: Busca un torneo de la lista por su código
        /// </summary>
        /// <param name="codTorneo">Código del torneo</param>
        /// <returns>El torneo</returns>
        /// <exception cref="ArgumentException"></exception>
        public static Torneo BuscarTorneo(int codTorneo)
        {
            // Recursos
            Torneo? encontrado = null;
            int i = 0;

            // 1.- Se recorre la lista hasta encontrarlo o llegar al final
            CargarDeBD();
            while (encontrado == null && i < _torneos.Count)
            {
                if (_torneos[i].CodTorneo == codTorneo)
                    encontrado = _torneos[i];
                i++;
            }

            // 2.- Comprobación de que existe
            if (encontrado == null)
                throw new ArgumentException("ERROR: No se ha encontrado el torneo");

            return encontrado;
        }

        #endregion

        #region METODOS PRIVADOS

        /// <summary>
        /// NUEVO: La primera vez que se usa la clase se leen todos los torneos de la BD
        /// </summary>
        private static void CargarDeBD()
        {
            if (!_cargados)
            {
                _torneos = GestionBD.CargarTorneos();
                _cargados = true;
            }
        }

        #endregion
    }
}