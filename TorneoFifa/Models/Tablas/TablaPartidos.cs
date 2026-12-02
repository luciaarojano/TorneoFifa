using System;
using System.Collections.Generic;
using System.Text;
using SQLite;   // NUEVO: paquete sqlite-net-pcl

namespace TorneoFifa.Models.Tablas
{
    /// <summary>
    /// Tabla PARTIDOS: guarda los emparejamientos y los resultados de cada ronda.
    /// No sale en la pizarra, pero hace falta para no perder los resultados
    /// y para que la app del alumno pueda ver el cuadro.
    /// Los jugadores se guardan por su correo de educaand.
    /// </summary>
    [Table("PARTIDOS")]
    public class TablaPartidos
    {
        [PrimaryKey, AutoIncrement, Column("cod_partido")]
        public int CodPartido { get; set; }

        [Column("cod_torneo"), Indexed]
        public int CodTorneo { get; set; }

        [Column("ronda")]
        public int Ronda { get; set; }

        [Column("jugador1"), NotNull]
        public string Jugador1 { get; set; } = "";

        /// <summary>
        /// Vacío ("") si el jugador 1 pasa directo
        /// </summary>
        [Column("jugador2")]
        public string Jugador2 { get; set; } = "";

        /// <summary>
        /// Vacío ("") mientras no se ha jugado
        /// </summary>
        [Column("ganador")]
        public string Ganador { get; set; } = "";
    }
}
