using System;
using System.Collections.Generic;
using System.Text;
using TorneoFifa.Enums;     // Para poder usar la enumeración TipoTorneo

namespace TorneoFifa.Models
{
    /// <summary>
    /// Clase del modelo de datos que representa un torneo
    /// (campos de la tabla TORNEOS de la pizarra).
    /// Las propiedades VALIDAN los datos: si un dato no es correcto lanzan una
    /// excepción y la página la captura para mostrar el error.
    /// </summary>
    public class Torneo
    {
        // CONSTANTES
        private const int LONGITUD_ANIO = 4;        // El año tiene 4 dígitos
        private const int MIN_PARTICIPANTES = 2;    // Como mínimo una final (2 jugadores)

        // MIEMBROS PRIVADOS
        private int _codTorneo = 0;                 // NUEVO (BD): código en la tabla TORNEOS (0 = aún no guardado)
        private TipoTorneo _nombre;                 // Navidad, SemanaSanta o FinCurso
        private string _anio = "";                  // Año como String (pizarra)
        private int _numParticipantes;              // Plazas del torneo: potencia de 2 (2^n)
        private int _numRondas;                     // Es la n de 2^n
        private bool _activo;
        private List<Participante> _participantes;  // Relación Torneo 1 -> (2,n) Participante
        private List<Partido> _partidos;            // NUEVO (emparejamientos): partidos de todas las rondas

        // CONSTRUCTORES
        public Torneo(TipoTorneo nombre, string anio, int numParticipantes)
        {
            // Inicialización de los miembros
            // Se asignan a través de las propiedades para que se validen
            Nombre = nombre;
            Anio = anio;
            NumParticipantes = numParticipantes;

            // Un torneo nuevo empieza activo y sin participantes inscritos
            _activo = true;
            _participantes = new List<Participante>();
            _partidos = new List<Partido>();
        }

        /// <summary>
        /// NUEVO (BD): constructor para CARGAR un torneo guardado en la base de datos.
        /// No se vuelve a validar el año porque ya se validó al registrarlo
        /// (si no, un torneo de un año pasado no se podría volver a abrir).
        /// </summary>
        public Torneo(int codTorneo, TipoTorneo nombre, string anio, int numParticipantes, int numRondas, bool activo)
        {
            _codTorneo = codTorneo;
            _nombre = nombre;
            _anio = anio;
            _numParticipantes = numParticipantes;
            _numRondas = numRondas;
            _activo = activo;
            _participantes = new List<Participante>();
            _partidos = new List<Partido>();
        }

        // PROPIEDADES
        /// <summary>
        /// NUEVO (BD): código del torneo en la tabla TORNEOS (lo asigna GestionBD al guardarlo)
        /// </summary>
        public int CodTorneo
        {
            get { return _codTorneo; }
            set { _codTorneo = value; }
        }

        public TipoTorneo Nombre
        {
            get { return _nombre; }
            private set { _nombre = value; }
        }

        public string Anio
        {
            get { return _anio; }
            private set
            {
                // Validación antes de guardar el valor
                ValidarAnio(value);
                _anio = value;
            }
        }

        public int NumParticipantes
        {
            get { return _numParticipantes; }
            private set
            {
                // Al calcular las rondas se comprueba que es potencia de 2
                _numRondas = CalcularRondas(value);
                _numParticipantes = value;
            }
        }

        /// <summary>
        /// Número de rondas del torneo (solo lectura: se calcula a partir de los participantes)
        /// </summary>
        public int NumRondas
        {
            get { return _numRondas; }
        }

        public bool Activo
        {
            get { return _activo; }
            set { _activo = value; }
        }

        /// <summary>
        /// Lista de participantes inscritos (List&lt;Participante&gt; de la pizarra del modelo de datos)
        /// </summary>
        public List<Participante> Participantes
        {
            get { return _participantes; }
        }

        /// <summary>
        /// NUEVO (emparejamientos): partidos generados por el sistema de emparejamientos
        /// </summary>
        public List<Partido> Partidos
        {
            get { return _partidos; }
        }

        /// <summary>
        /// NUEVO (resultados): ronda que se está jugando (0 si todavía no hay partidos)
        /// </summary>
        public int RondaActual
        {
            get
            {
                // Recursos
                int ronda = 0;

                // La ronda actual es la más alta que hay en la lista de partidos
                foreach (Partido partido in _partidos)
                {
                    if (partido.Ronda > ronda)
                        ronda = partido.Ronda;
                }

                return ronda;
            }
        }

        /// <summary>
        /// NUEVO (resultados): campeón del torneo (null mientras no se haya jugado la final)
        /// </summary>
        public Participante? Campeon
        {
            get
            {
                // Recursos
                Participante? campeon = null;
                List<Partido> final;

                // Solo hay campeón si ya se ha llegado a la última ronda:
                // es el ganador de la final (la última ronda tiene un solo partido)
                if (_partidos.Count > 0 && RondaActual == _numRondas)
                {
                    final = PartidosDeRonda(RondaActual);
                    campeon = final[0].Ganador;
                }

                return campeon;
            }
        }

        /// <summary>
        /// NUEVO (inscripción): plazas que quedan libres en el torneo (solo lectura)
        /// </summary>
        public int PlazasLibres
        {
            get { return _numParticipantes - _participantes.Count; }
        }

        #region METODOS PUBLICOS

        /// <summary>
        /// Inscribe un participante en el torneo
        /// </summary>
        /// <param name="participante">Participante que se inscribe</param>
        /// <exception cref="ArgumentException"></exception>
        public void InscribirParticipante(Participante participante)
        {
            // 1.- Comprobación de que el torneo está activo
            if (!_activo)
                throw new ArgumentException("ERROR: El torneo no está activo");

            // 1.1.- NUEVO (emparejamientos): si ya hay partidos, las inscripciones están cerradas
            if (_partidos.Count > 0)
                throw new ArgumentException("ERROR: Las inscripciones están cerradas: ya se han hecho los emparejamientos");

            // 2.- Comprobación de que quedan plazas libres
            if (PlazasLibres == 0)
                throw new ArgumentException($"ERROR: El torneo está completo ({_numParticipantes} plazas)");

            // 3.- Comprobación de que el usuario de educaand no está ya inscrito (UNIQUE en la BD)
            if (BuscarParticipante(participante.Geducaand) != null)
                throw new ArgumentException($"ERROR: El usuario {participante.Usuario} ya está inscrito");

            // 4.- Comprobación de que no hay otro jugador con el mismo nombre y apellidos
            //     (sin tener en cuenta mayúsculas, minúsculas ni espacios)
            if (ExisteNombre(participante.NombreCompleto))
                throw new ArgumentException($"ERROR: {participante.NombreCompleto} ya está inscrito");

            // 5.- Se añade a la lista de participantes
            _participantes.Add(participante);
        }

        /// <summary>
        /// Quita del torneo al participante con ese correo de educaand
        /// </summary>
        /// <param name="geducaand">Correo de educaand del participante</param>
        /// <exception cref="ArgumentException"></exception>
        public void EliminarParticipante(string geducaand)
        {
            // Recursos
            Participante? participante;    // El "?" indica que puede quedar vacío (null) si no se encuentra

            // 1.- Comprobación de que se ha indicado un usuario
            if (string.IsNullOrEmpty(geducaand))
                throw new ArgumentException("ERROR: No ha indicado el usuario de educaand");

            // 1.1.- NUEVO (emparejamientos): con los partidos hechos no se puede quitar a nadie
            if (_partidos.Count > 0)
                throw new ArgumentException("ERROR: No se puede quitar a nadie: ya se han hecho los emparejamientos");

            // 2.- Búsqueda del participante
            participante = BuscarParticipante(geducaand);
            if (participante == null)
                throw new ArgumentException($"ERROR: El usuario {geducaand} no está inscrito");

            // 3.- Se quita de la lista
            _participantes.Remove(participante);
        }

        /// <summary>
        /// Busca un participante por su correo de educaand
        /// (sin distinguir mayúsculas de minúsculas y sin tener en cuenta los espacios)
        /// </summary>
        /// <param name="geducaand">Correo de educaand a buscar</param>
        /// <returns>El participante, o null si no está inscrito</returns>
        public Participante? BuscarParticipante(string geducaand)
        {
            // Recursos
            Participante? encontrado = null;
            int i = 0;

            // Se recorre la lista hasta encontrarlo o llegar al final (centinela)
            while (encontrado == null && i < _participantes.Count)
            {
                if (Normalizar(_participantes[i].Geducaand) == Normalizar(geducaand))
                    encontrado = _participantes[i];
                i++;
            }

            return encontrado;
        }

        /// <summary>
        /// NUEVO (resultados): devuelve los partidos de una ronda
        /// </summary>
        /// <param name="ronda">Número de ronda (1, 2, 3...)</param>
        /// <returns>Lista con los partidos de esa ronda</returns>
        public List<Partido> PartidosDeRonda(int ronda)
        {
            // Recursos
            List<Partido> partidosRonda = new List<Partido>();

            foreach (Partido partido in _partidos)
            {
                if (partido.Ronda == ronda)
                    partidosRonda.Add(partido);
            }

            return partidosRonda;
        }

        /// <summary>
        /// NUEVO (resultados): true si todos los partidos de la ronda tienen ganador
        /// </summary>
        /// <param name="ronda">Número de ronda</param>
        /// <returns>true si la ronda está terminada</returns>
        public bool RondaTerminada(int ronda)
        {
            // Recursos
            List<Partido> partidosRonda = PartidosDeRonda(ronda);
            bool terminada = partidosRonda.Count > 0;      // Una ronda sin partidos no está terminada
            int i = 0;

            // Se recorre hasta encontrar un partido sin ganador (centinela)
            while (terminada && i < partidosRonda.Count)
            {
                if (partidosRonda[i].Ganador == null)
                    terminada = false;
                i++;
            }

            return terminada;
        }

        /// <summary>
        /// NUEVO (resultados): true si ya se ha registrado algún resultado
        /// (los que pasan directo no cuentan, porque no han jugado)
        /// </summary>
        public bool HayResultados()
        {
            // Recursos
            bool hayResultados = false;
            int i = 0;

            // Se recorre hasta encontrar un partido jugado (centinela)
            while (!hayResultados && i < _partidos.Count)
            {
                if (_partidos[i].Jugador2 != null && _partidos[i].Ganador != null)
                    hayResultados = true;
                i++;
            }

            return hayResultados;
        }

        /// <summary>
        /// NUEVO (resultados): registra el ganador de un partido de la ronda actual
        /// </summary>
        /// <param name="partido">Partido jugado</param>
        /// <param name="ganador">Jugador que ha ganado</param>
        /// <exception cref="ArgumentException"></exception>
        public void RegistrarGanador(Partido partido, Participante ganador)
        {
            // 1.- Solo se pueden tocar los partidos de la ronda que se está jugando
            if (partido.Ronda != RondaActual)
                throw new ArgumentException("ERROR: Solo se pueden cambiar los resultados de la ronda actual");

            // 2.- Si ya hay campeón, el torneo ha terminado
            if (Campeon != null)
                throw new ArgumentException("ERROR: El torneo ya ha terminado");

            // 3.- El partido comprueba que el ganador es uno de sus dos jugadores
            partido.EstablecerGanador(ganador);
        }

        /// <summary>
        /// NUEVO (emparejamientos): reajusta el torneo a una ronda menos (caso 3):
        /// la mitad de plazas y una ronda menos. Ej: 8 plazas y 3 rondas -> 4 plazas y 2 rondas
        /// </summary>
        /// <exception cref="ArgumentException"></exception>
        public void ReajustarRondas()
        {
            // 1.- Comprobación de que queda más de una ronda (la final no se puede quitar)
            if (_numRondas <= 1)
                throw new ArgumentException("ERROR: El torneo ya tiene una sola ronda");

            // 2.- La mitad de plazas y una ronda menos
            _numParticipantes = _numParticipantes / 2;
            _numRondas = _numRondas - 1;
        }

        #endregion

        #region METODOS PRIVADOS

        /// <summary>
        /// Comprueba si ya hay un jugador inscrito con ese nombre completo
        /// </summary>
        /// <param name="nombreCompleto">Nombre y apellidos</param>
        /// <returns>true si ya existe</returns>
        private bool ExisteNombre(string nombreCompleto)
        {
            // Recursos
            bool existe = false;
            int i = 0;

            // Se recorre hasta encontrarlo o llegar al final (centinela)
            while (!existe && i < _participantes.Count)
            {
                if (Normalizar(_participantes[i].NombreCompleto) == Normalizar(nombreCompleto))
                    existe = true;
                i++;
            }

            return existe;
        }
        /// <summary>
        /// Prepara un texto para compararlo: sin espacios y en mayúsculas
        /// (ej. " lucia  Rojano" y "Lucia Rojano" quedan iguales: "LUCIAROJANO")
        /// </summary>
        /// <param name="texto">Texto original</param>
        /// <returns>Texto preparado para comparar</returns>
        private string Normalizar(string texto)
        {
            return texto.Replace(" ", "").ToUpper();
        }

        /// <summary>
        /// Validación del año del torneo: 4 dígitos y año actual o posterior
        /// </summary>
        /// <param name="anio">Año introducido</param>
        /// <exception cref="ArgumentException"></exception>
        /// <exception cref="FormatException"></exception>
        private void ValidarAnio(string anio)
        {
            // 1.- Comprobación de si la cadena es nula o vacía
            if (string.IsNullOrEmpty(anio))
                throw new ArgumentException("ERROR: No ha introducido el año");

            // 2.- Comprobación de la longitud (4 caracteres)
            if (anio.Length != LONGITUD_ANIO)
                throw new FormatException($"ERROR: El año debe tener {LONGITUD_ANIO} dígitos");

            // 3.- Comprobación de que todos los caracteres son dígitos
            foreach (char caracter in anio)
            {
                if (!Char.IsDigit(caracter))
                    throw new FormatException("ERROR: El año solo puede contener dígitos");
            }

            // 4.- Comprobación de que es el año actual o posterior
            //     DateTime.Now.Year devuelve el año de hoy (por ejemplo 2026)
            if (int.Parse(anio) < DateTime.Now.Year)
                throw new ArgumentException($"ERROR: El año debe ser {DateTime.Now.Year} o posterior");
        }

        /// <summary>
        /// Comprueba que el número de participantes es potencia de 2 (2^n)
        /// y devuelve el número de rondas (n)
        /// </summary>
        /// <param name="numParticipantes">Número de participantes</param>
        /// <returns>Número de rondas</returns>
        /// <exception cref="ArgumentException"></exception>
        private int CalcularRondas(int numParticipantes)
        {
            // Recursos
            int rondas = 0;
            int jugadores = numParticipantes;   // Copia para ir dividiendo sin perder el original

            // 1.- Comprobación del mínimo de participantes
            if (numParticipantes < MIN_PARTICIPANTES)
                throw new ArgumentException($"ERROR: Debe haber al menos {MIN_PARTICIPANTES} participantes");

            // 2.- Se divide entre 2 hasta llegar a 1 (el ganador): cada división es una ronda
            //     Ej: 8 -> 4 -> 2 -> 1  => 3 rondas (2^3 = 8)
            while (jugadores > 1)
            {
                // 2.1.- Si en algún momento es impar, no es potencia de 2
                if (jugadores % 2 != 0)
                    throw new ArgumentException("ERROR: El número de participantes debe ser potencia de 2 (2, 4, 8, 16, 32...)");

                // 2.2.- Paso a la siguiente ronda
                jugadores = jugadores / 2;
                rondas++;
            }

            return rondas;
        }

        #endregion
    }
}

