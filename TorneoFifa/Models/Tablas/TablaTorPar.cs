using System;
using System.Collections.Generic;
using System.Text;
using SQLite;   // NUEVO: paquete sqlite-net-pcl

namespace TorneoFifa.Models.Tablas
{
    /// <summary>
    /// Tabla TOR_PAR de la base de datos: relación N:N entre TORNEOS y PARTICIPANTES
    /// (qué participantes están inscritos en cada torneo)
    /// </summary>
    [Table("TOR_PAR")]
    public class TablaTorPar
    {
        /// <summary>
        /// sqlite-net necesita una PK de una sola columna, así que se pone una artificial
        /// y la pareja (torneo, participante) se hace UNIQUE para que no se repita
        /// </summary>
        [PrimaryKey, AutoIncrement, Column("cod_tor_par")]
        public int CodTorPar { get; set; }

        [Column("cod_torneo"), Indexed(Name = "UK_TOR_PAR", Order = 1, Unique = true)]
        public int CodTorneo { get; set; }

        [Column("cod_participante"), Indexed(Name = "UK_TOR_PAR", Order = 2, Unique = true)]
        public int CodParticipante { get; set; }
    }
}
