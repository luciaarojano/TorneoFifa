using System;
using System.Collections.Generic;
using System.Text;
using SQLite;   // NUEVO: paquete sqlite-net-pcl

namespace TorneoFifa.Models.Tablas
{
    /// <summary>
    /// Tabla PARTICIPANTES de la base de datos (pizarra del 30 de octubre)
    /// </summary>
    [Table("PARTICIPANTES")]
    public class TablaParticipantes
    {
        /// <summary>
        /// PK artificial autoincremental
        /// </summary>
        [PrimaryKey, AutoIncrement, Column("cod_participante")]
        public int CodParticipante { get; set; }

        /// <summary>
        /// Correo de educaand: identifica al alumno (UNIQUE)
        /// </summary>
        [Column("geducaand"), NotNull, Unique]
        public string Geducaand { get; set; } = "";

        [Column("nombre"), NotNull]
        public string Nombre { get; set; } = "";

        [Column("apellidos"), NotNull]
        public string Apellidos { get; set; } = "";

        [Column("curso"), NotNull]
        public string Curso { get; set; } = "";
    }
}
