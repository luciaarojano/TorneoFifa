using System;
using System.Collections.Generic;
using System.Text;

namespace TorneoFifa.Models
{
    /// <summary>
    /// Clase del modelo de datos que representa un partido del cuadro:
    /// dos jugadores que se enfrentan en una ronda.
    /// Si no hay segundo jugador (hueco vacío), el jugador 1 pasa directo a la siguiente ronda.
    /// </summary>
    public class Partido
    {
        // MIEMBROS PRIVADOS
        private int _ronda;                 // Ronda en la que se juega (1, 2, 3...)
        private Participante _jugador1;
        private Participante? _jugador2;    // El "?" indica que puede estar vacío (null) = hueco
        private Participante? _ganador;     // Vacío hasta que se juega el partido

        // CONSTRUCTORES
        public Partido(int ronda, Participante jugador1, Participante? jugador2)
        {
            // Inicialización de los miembros
            _ronda = ronda;
            _jugador1 = jugador1;
            _jugador2 = jugador2;
            _ganador = null;

            // Si no tiene rival, gana directamente el jugador 1 (pasa a la siguiente ronda)
            if (_jugador2 == null)
                _ganador = _jugador1;
        }

        // PROPIEDADES
        public int Ronda
        {
            get { return _ronda; }
        }

        public Participante Jugador1
        {
            get { return _jugador1; }
        }

        public Participante? Jugador2
        {
            get { return _jugador2; }
        }

        public Participante? Ganador
        {
            get { return _ganador; }
        }

        /// <summary>
        /// true si el jugador 1 no tiene rival y pasa directo
        /// </summary>
        public bool PasaDirecto
        {
            get { return _jugador2 == null; }
        }

        /// <summary>
        /// Texto del partido. Ej: "Ana vs Luis"  o  "Ana pasa directo"
        /// </summary>
        public string Descripcion
        {
            get
            {
                if (_jugador2 == null)
                    return $"{_jugador1.Nombre} pasa directo";
                else
                    return $"{_jugador1.Nombre} vs {_jugador2.Nombre}";
            }
        }

        #region METODOS PUBLICOS

        /// <summary>
        /// Guarda el ganador del partido (lo usará la parte de Resultados)
        /// </summary>
        /// <param name="ganador">Jugador que ha ganado</param>
        /// <exception cref="ArgumentException"></exception>
        public void EstablecerGanador(Participante ganador)
        {
            // 1.- NUEVO (resultados): si no tiene rival, el jugador 1 ya pasa directo
            if (_jugador2 == null)
                throw new ArgumentException($"ERROR: {_jugador1.NombreCompleto} pasa directo, no hay partido");

            // 2.- Comprobación de que el ganador es uno de los dos jugadores del partido
            if (ganador != _jugador1 && ganador != _jugador2)
                throw new ArgumentException("ERROR: El ganador debe ser uno de los jugadores del partido");

            // 3.- Se guarda el ganador
            _ganador = ganador;
        }

        #endregion
    }
}