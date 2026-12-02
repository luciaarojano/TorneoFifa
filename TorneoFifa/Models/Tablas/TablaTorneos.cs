using System;
using System.Collections.Generic;
using System.Text;
using SQLite;   // NUEVO: paquete sqlite-net-pcl (atributos [Table], [PrimaryKey]...)

namespace TorneoFifa.Models.Tablas
{
    /// <summary>
    /// Tabla TORNEOS de la base de datos (pizarra del 30 de octubre).
    /// Cada propiedad es una columna. sqlite-net crea la tabla a partir de esta clase.
    /// </summary>
    [Table("TORNEOS")]
    public class TablaTorneos
    {
        /// <summary>
        /// PK artificial autoincremental
        /// </summary>
        [PrimaryKey, AutoIncrement, Column("cod_torneo")]
        public int CodTorneo { get; set; }

        /// <summary>
        /// Navidad, SemanaSanta o FinCurso. Junto con el año forma la UNIQUE "UK_TORNEO"
        /// </summary>
        [Column("nombre"), NotNull, Indexed(Name = "UK_TORNEO", Order = 1, Unique = true)]
        public string Nombre { get; set; } = "";

        [Column("anio"), NotNull, Indexed(Name = "UK_TORNEO", Order = 2, Unique = true)]
        public string Anio { get; set; } = "";

        [Column("num_participantes")]
        public int NumParticipantes { get; set; }

        [Column("num_rondas")]
        public int NumRondas { get; set; }

        [Column("activo")]
        public bool Activo { get; set; }
    }
}
