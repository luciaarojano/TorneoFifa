using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Maui.Storage;        // Para FileSystem (carpeta de datos de la app)
using SQLite;                       // NUEVO: paquete sqlite-net-pcl (SQLiteConnection)
using TorneoFifa.Enums;             // Para poder usar la enumeración TipoTorneo
using TorneoFifa.Models;            // Para poder usar Torneo, Participante y Partido
using TorneoFifa.Models.Tablas;     // Para poder usar las clases de las tablas

namespace TorneoFifa.Services
{
    /// <summary>
    /// API-Gestión BD de la pizarra: clase estática que guarda y carga los datos
    /// del torneo en una base de datos SQLite (un archivo dentro del dispositivo).
    /// Las páginas y los servicios llaman a estos métodos cada vez que cambia algo.
    /// </summary>
    public static class GestionBD
    {
        // CONSTANTES
        private const string NOMBRE_FICHERO = "torneofifa.db3";

        // MIEMBROS PRIVADOS
        private static SQLiteConnection? _conexion = null;     // Se abre la primera vez que se usa

        // PROPIEDADES
        /// <summary>
        /// Ruta completa del archivo de la base de datos.
        /// NUEVO: FileSystem.AppDataDirectory es la carpeta de datos de la app en cada plataforma.
        /// </summary>
        public static string RutaBD
        {
            get { return Path.Combine(FileSystem.AppDataDirectory, NOMBRE_FICHERO); }
        }

        #region METODOS PUBLICOS

        /// <summary>
        /// Comprueba si ya existe en la BD un torneo con ese nombre y año (UNIQUE)
        /// </summary>
        /// <param name="nombre">Tipo de torneo</param>
        /// <param name="anio">Año</param>
        /// <returns>true si ya existe</returns>
        public static bool ExisteTorneo(TipoTorneo nombre, string anio)
        {
            // Recursos
            List<TablaTorneos> encontrados;

            encontrados = Conectar().Query<TablaTorneos>(
                "SELECT * FROM TORNEOS WHERE nombre = ? AND anio = ?", nombre.ToString(), anio);

            return encontrados.Count > 0;
        }

        /// <summary>
        /// Guarda el torneo: si es nuevo lo inserta (y le asigna su código),
        /// si ya existía actualiza sus datos (plazas, rondas, activo)
        /// </summary>
        /// <param name="torneo">Torneo a guardar</param>
        public static void GuardarTorneo(Torneo torneo)
        {
            // Recursos
            TablaTorneos fila = new TablaTorneos();

            // 1.- Se pasan los datos del objeto a la fila de la tabla
            fila.CodTorneo = torneo.CodTorneo;
            fila.Nombre = torneo.Nombre.ToString();
            fila.Anio = torneo.Anio;
            fila.NumParticipantes = torneo.NumParticipantes;
            fila.NumRondas = torneo.NumRondas;
            fila.Activo = torneo.Activo;

            // 2.- Nuevo (código 0): INSERT y se guarda el código que le da la BD
            //     Ya existe: UPDATE
            if (torneo.CodTorneo == 0)
            {
                Conectar().Insert(fila);
                torneo.CodTorneo = fila.CodTorneo;
            }
            else
            {
                Conectar().Update(fila);
            }
        }

        /// <summary>
        /// Guarda la inscripción de un participante en un torneo (tablas PARTICIPANTES y TOR_PAR).
        /// Si el alumno ya estaba en la BD de otro torneo, se reutiliza (relación N:N).
        /// </summary>
        /// <param name="torneo">Torneo (ya guardado)</param>
        /// <param name="participante">Participante inscrito</param>
        public static void GuardarInscripcion(Torneo torneo, Participante participante)
        {
            // Recursos
            TablaTorPar torPar = new TablaTorPar();

            // 1.- Código del participante en la tabla PARTICIPANTES (se inserta si no está)
            torPar.CodParticipante = ObtenerCodParticipante(participante);
            torPar.CodTorneo = torneo.CodTorneo;

            // 2.- Se guarda la relación en TOR_PAR
            Conectar().Insert(torPar);
        }

        /// <summary>
        /// Quita la inscripción de un participante en un torneo (solo de TOR_PAR:
        /// el alumno se queda en PARTICIPANTES por si está en otros torneos)
        /// </summary>
        /// <param name="torneo">Torneo</param>
        /// <param name="geducaand">Correo de educaand del participante</param>
        public static void EliminarInscripcion(Torneo torneo, string geducaand)
        {
            Conectar().Execute(
                "DELETE FROM TOR_PAR WHERE cod_torneo = ? AND cod_participante IN " +
                "(SELECT cod_participante FROM PARTICIPANTES WHERE geducaand = ?)",
                torneo.CodTorneo, geducaand);
        }

        /// <summary>
        /// Guarda todos los partidos del torneo (emparejamientos y resultados).
        /// Se borran los que había y se vuelven a insertar todos: así siempre coinciden
        /// con lo que hay en memoria. También actualiza el torneo (por si se reajustó).
        /// </summary>
        /// <param name="torneo">Torneo con sus partidos</param>
        public static void GuardarPartidos(Torneo torneo)
        {
            // Recursos
            TablaPartidos fila;

            // 1.- Datos del torneo (plazas y rondas pueden haber cambiado en el caso 3)
            GuardarTorneo(torneo);

            // 2.- Se borran los partidos antiguos del torneo
            Conectar().Execute("DELETE FROM PARTIDOS WHERE cod_torneo = ?", torneo.CodTorneo);

            // 3.- Se insertan todos los partidos en orden
            foreach (Partido partido in torneo.Partidos)
            {
                fila = new TablaPartidos();
                fila.CodTorneo = torneo.CodTorneo;
                fila.Ronda = partido.Ronda;
                fila.Jugador1 = partido.Jugador1.Geducaand;

                if (partido.Jugador2 != null)
                    fila.Jugador2 = partido.Jugador2.Geducaand;

                if (partido.Ganador != null)
                    fila.Ganador = partido.Ganador.Geducaand;

                Conectar().Insert(fila);
            }
        }

        /// <summary>
        /// NUEVO: Carga de la BD TODOS los torneos (del más antiguo al más nuevo),
        /// cada uno con sus participantes y sus partidos.
        /// Se usa al abrir la app, para seguir donde se quedó.
        /// </summary>
        /// <returns>Lista de torneos (vacía si la BD no tiene ninguno)</returns>
        public static List<Torneo> CargarTorneos()
        {
            // Recursos
            List<TablaTorneos> filas;
            List<Torneo> torneos = new List<Torneo>();
            Torneo torneo;
            TipoTorneo tipo;

            // 1.- Todos los torneos ordenados por código (el último es el más nuevo)
            filas = Conectar().Query<TablaTorneos>("SELECT * FROM TORNEOS ORDER BY cod_torneo");

            // 2.- Cada fila se convierte en un objeto Torneo
            foreach (TablaTorneos fila in filas)
            {
                // 2.1.- Constructor de carga
                //       Enum.Parse convierte el texto "Navidad" en TipoTorneo.Navidad
                tipo = (TipoTorneo)Enum.Parse(typeof(TipoTorneo), fila.Nombre);
                torneo = new Torneo(fila.CodTorneo, tipo, fila.Anio, fila.NumParticipantes, fila.NumRondas, fila.Activo);

                // 2.2.- Participantes y partidos
                CargarParticipantes(torneo);
                CargarPartidos(torneo);

                torneos.Add(torneo);
            }

            return torneos;
        }
        /// <summary>
        /// NUEVO: Elimina el torneo de la BD junto con sus inscripciones (TOR_PAR)
        /// y sus partidos. Se borran primero las tablas que apuntan al torneo
        /// y al final la fila de TORNEOS.
        /// Los alumnos se quedan en PARTICIPANTES por si están en otros torneos.
        /// </summary>
        /// <param name="torneo">Torneo a eliminar</param>
        public static void EliminarTorneo(Torneo torneo)
        {
            // 1.- Partidos del torneo
            Conectar().Execute("DELETE FROM PARTIDOS WHERE cod_torneo = ?", torneo.CodTorneo);

            // 2.- Inscripciones del torneo
            Conectar().Execute("DELETE FROM TOR_PAR WHERE cod_torneo = ?", torneo.CodTorneo);

            // 3.- El torneo
            Conectar().Execute("DELETE FROM TORNEOS WHERE cod_torneo = ?", torneo.CodTorneo);
        }

        #endregion

        #region METODOS PRIVADOS

        /// <summary>
        /// Abre la conexión la primera vez y crea las tablas si no existen
        /// </summary>
        /// <returns>Conexión abierta</returns>
        private static SQLiteConnection Conectar()
        {
            if (_conexion == null)
            {
                // 1.- Se abre (o se crea) el archivo de la base de datos
                _conexion = new SQLiteConnection(RutaBD);

                // 2.- CreateTable crea la tabla solo si no existe todavía
                _conexion.CreateTable<TablaTorneos>();
                _conexion.CreateTable<TablaParticipantes>();
                _conexion.CreateTable<TablaTorPar>();
                _conexion.CreateTable<TablaPartidos>();
            }
            return _conexion;
        }

        /// <summary>
        /// Devuelve el código del participante en PARTICIPANTES; si no está, lo inserta
        /// </summary>
        /// <param name="participante">Participante</param>
        /// <returns>cod_participante</returns>
        private static int ObtenerCodParticipante(Participante participante)
        {
            // Recursos
            List<TablaParticipantes> encontrados;
            TablaParticipantes fila;

            // 1.- Búsqueda por el correo de educaand (UNIQUE)
            encontrados = Conectar().Query<TablaParticipantes>(
                "SELECT * FROM PARTICIPANTES WHERE geducaand = ?", participante.Geducaand);

            // 2.- Si ya estaba se reutiliza su fila; si no, se crea una nueva
            if (encontrados.Count > 0)
                fila = encontrados[0];
            else
                fila = new TablaParticipantes();

            // 3.- Datos actuales del participante (por si ha cambiado de curso)
            fila.Geducaand = participante.Geducaand;
            fila.Nombre = participante.Nombre;
            fila.Apellidos = participante.Apellidos;
            fila.Curso = participante.Curso;

            // 4.- UPDATE si ya existía, INSERT si es nuevo (Insert rellena CodParticipante)
            if (encontrados.Count > 0)
                Conectar().Update(fila);
            else
                Conectar().Insert(fila);

            return fila.CodParticipante;
        }

        /// <summary>
        /// Carga los participantes inscritos en el torneo (JOIN de PARTICIPANTES y TOR_PAR)
        /// </summary>
        /// <param name="torneo">Torneo ya creado</param>
        private static void CargarParticipantes(Torneo torneo)
        {
            // Recursos
            List<TablaParticipantes> filas;
            string usuario;

            filas = Conectar().Query<TablaParticipantes>(
                "SELECT P.* FROM PARTICIPANTES P JOIN TOR_PAR T ON P.cod_participante = T.cod_participante " +
                "WHERE T.cod_torneo = ? ORDER BY T.cod_tor_par", torneo.CodTorneo);

            foreach (TablaParticipantes fila in filas)
            {
                // El constructor de Participante recibe el usuario sin el @g.educaand.es
                usuario = fila.Geducaand.Replace(Participante.DOMINIO_EDUCAAND, "");
                torneo.Participantes.Add(new Participante(usuario, fila.Nombre, fila.Apellidos, fila.Curso));
            }
        }

        /// <summary>
        /// Carga los partidos del torneo en el mismo orden en que se guardaron
        /// </summary>
        /// <param name="torneo">Torneo con sus participantes ya cargados</param>
        private static void CargarPartidos(Torneo torneo)
        {
            // Recursos
            List<TablaPartidos> filas;
            Participante? jugador1;
            Participante? jugador2;
            Participante? ganador;
            Partido partido;

            filas = Conectar().Query<TablaPartidos>(
                "SELECT * FROM PARTIDOS WHERE cod_torneo = ? ORDER BY cod_partido", torneo.CodTorneo);

            foreach (TablaPartidos fila in filas)
            {
                // 1.- Se buscan los jugadores entre los participantes del torneo
                jugador1 = torneo.BuscarParticipante(fila.Jugador1);
                jugador2 = null;
                if (fila.Jugador2 != "")
                    jugador2 = torneo.BuscarParticipante(fila.Jugador2);

                if (jugador1 == null)
                    throw new ArgumentException($"ERROR: El jugador {fila.Jugador1} no está inscrito en el torneo");

                // 2.- Se crea el partido (si no tiene rival, el jugador 1 pasa directo solo)
                partido = new Partido(fila.Ronda, jugador1, jugador2);

                // 3.- Si ya se jugó, se pone el ganador
                if (fila.Ganador != "" && jugador2 != null)
                {
                    ganador = torneo.BuscarParticipante(fila.Ganador);
                    if (ganador != null)
                        partido.EstablecerGanador(ganador);
                }

                torneo.Partidos.Add(partido);
            }
        }

        #endregion
    }
}