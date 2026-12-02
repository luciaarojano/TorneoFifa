using System;
using System.Collections.Generic;
using System.Text;
using TorneoFifa.Models;    // Para poder usar Torneo, Participante y Partido

namespace TorneoFifa.Services
{
    /// <summary>
    /// Clase estática con el SISTEMA DE EMPAREJAMIENTOS (pizarra del 27 de noviembre).
    /// No tiene interfaz: la página que la use solo llama a sus métodos.
    /// Si algo va mal, LANZA una excepción y la página la captura.
    ///
    /// Premisas (datos de partida): el torneo registrado + sus participantes inscritos.
    /// Casos, con R = número de rondas del torneo:
    ///   1.- Participantes igual a 2^R                     -> juegan todos en la ronda 1
    ///   2.- Participantes entre 2^(R-1) y 2^R (sin llegar) -> mismas rondas, con huecos (alguno pasa directo)
    ///   3.- Participantes menor o igual que 2^(R-1)       -> se reajusta el torneo a R-1 rondas
    /// </summary>
    public static class GestionEmparejamientos
    {
        // CONSTANTES
        private const int MIN_INSCRITOS = 2;    // Como mínimo una final

        // MIEMBROS PRIVADOS
        // NUEVO: Random genera números al azar (para el sorteo de la ronda 1)
        private static Random _azar = new Random();

        #region METODOS PUBLICOS

        /// <summary>
        /// Explica qué caso de la pizarra se va a aplicar con los inscritos actuales
        /// (para mostrarlo en la pantalla antes de sortear)
        /// </summary>
        /// <param name="torneo">Torneo con sus inscritos</param>
        /// <returns>Texto con el caso</returns>
        public static string DescribirCaso(Torneo torneo)
        {
            // Recursos
            int inscritos = torneo.Participantes.Count;
            int plazas = torneo.NumParticipantes;
            int huecos = plazas - inscritos;

            // Sin jugadores suficientes no se puede sortear
            if (inscritos < MIN_INSCRITOS)
                return $"Faltan jugadores: tiene que haber al menos {MIN_INSCRITOS} inscritos.";

            // CASO 1: inscritos = 2^R
            if (inscritos == plazas)
                return $"Caso 1 · {inscritos} inscritos para {plazas} plazas: juegan todos en la ronda 1.";

            // CASO 2: 2^(R-1) < inscritos < 2^R
            if (inscritos > plazas / 2)
                return $"Caso 2 · {inscritos} inscritos para {plazas} plazas: {huecos} jugador(es) pasan directo a la ronda 2.";

            // CASO 3: inscritos <= 2^(R-1)
            return $"Caso 3 · {inscritos} inscritos caben en la mitad de las plazas: el torneo se reajustará a menos rondas.";
        }

        /// <summary>
        /// Genera los partidos de la ronda 1 del torneo con sus participantes inscritos
        /// </summary>
        /// <param name="torneo">Torneo registrado con sus participantes</param>
        /// <returns>Lista de partidos de la ronda 1</returns>
        /// <exception cref="ArgumentException"></exception>
        public static List<Partido> GenerarPrimeraRonda(Torneo torneo)
        {
            // Recursos
            List<Partido> partidos = new List<Partido>();
            List<Participante> sorteados;
            int inscritos = torneo.Participantes.Count;
            int numPartidos;
            int huecos;
            Participante? rival;

            // 1.- Comprobación de que hay suficientes inscritos
            if (inscritos < MIN_INSCRITOS)
                throw new ArgumentException($"ERROR: Debe haber al menos {MIN_INSCRITOS} participantes inscritos");

            // 2.- Comprobación de que no hay más inscritos que plazas
            if (inscritos > torneo.NumParticipantes)
                throw new ArgumentException("ERROR: Hay más inscritos que plazas en el torneo");

            // 2.1.- NUEVO (resultados): si ya hay resultados, no se puede volver a sortear
            if (torneo.HayResultados())
                throw new ArgumentException("ERROR: Ya hay resultados registrados, no se puede volver a sortear");

            // 3.- CASO 3: si los inscritos caben en la mitad de las plazas, sobra una ronda.
            //     Opción 1 de la pizarra (automático): se reajusta el torneo a R-1 rondas.
            //     Se repite por si sobran varias rondas (ej: 2 inscritos en un torneo de 8 plazas)
            while (inscritos <= torneo.NumParticipantes / 2)
            {
                torneo.ReajustarRondas();
            }

            // 4.- Sorteo: se mezclan los participantes al azar
            sorteados = Sortear(torneo.Participantes);

            // 5.- Cálculo de partidos y huecos
            //     Ej: 6 inscritos en 8 plazas -> 4 partidos y 2 huecos
            numPartidos = torneo.NumParticipantes / 2;
            huecos = torneo.NumParticipantes - inscritos;

            // 6.- Creación de los partidos
            //     Los "numPartidos" primeros sorteados son el jugador 1 de cada partido.
            //     Los siguientes son los rivales; cuando se acaban, el partido queda con hueco
            //     (el jugador 1 pasa directo). CASOS 1 y 2.
            for (int i = 0; i < numPartidos; i++)
            {
                if (i < numPartidos - huecos)
                    rival = sorteados[numPartidos + i];
                else
                    rival = null;   // Hueco vacío

                partidos.Add(new Partido(1, sorteados[i], rival));
            }

            // 7.- Se guardan los partidos en el torneo (si ya había, se sustituyen: volver a sortear)
            torneo.Partidos.Clear();
            torneo.Partidos.AddRange(partidos);

            // 8.- NUEVO (BD): se guardan en la base de datos (y el torneo, por si se reajustó)
            GestionBD.GuardarPartidos(torneo);

            return partidos;
        }

        /// <summary>
        /// NUEVO (resultados): crea la ronda siguiente del torneo con los ganadores
        /// de la ronda actual y la añade a la lista de partidos del torneo
        /// </summary>
        /// <param name="torneo">Torneo con la ronda actual terminada</param>
        /// <exception cref="ArgumentException"></exception>
        public static void AvanzarRonda(Torneo torneo)
        {
            // Recursos
            int rondaActual = torneo.RondaActual;
            List<Partido> nuevaRonda;

            // 1.- Comprobación de que ya se ha hecho el sorteo
            if (rondaActual == 0)
                throw new ArgumentException("ERROR: Primero hay que sortear los emparejamientos");

            // 2.- Comprobación de que no se ha jugado ya la final
            if (rondaActual >= torneo.NumRondas)
                throw new ArgumentException("ERROR: La final ya se ha generado, no hay más rondas");

            // 3.- Comprobación de que todos los partidos de la ronda actual tienen ganador
            if (!torneo.RondaTerminada(rondaActual))
                throw new ArgumentException($"ERROR: Faltan resultados de la ronda {rondaActual}");

            // 4.- Se emparejan los ganadores y se añaden los partidos al torneo
            nuevaRonda = GenerarSiguienteRonda(torneo.PartidosDeRonda(rondaActual));
            torneo.Partidos.AddRange(nuevaRonda);

            // 5.- NUEVO (BD): se guardan en la base de datos
            GestionBD.GuardarPartidos(torneo);
        }

        /// <summary>
        /// Genera los partidos de la ronda siguiente con los ganadores de la ronda anterior.
        /// El ganador del partido 1 juega contra el del partido 2, el del 3 contra el del 4, etc.
        /// (lo usará la parte de Resultados)
        /// </summary>
        /// <param name="rondaAnterior">Partidos de la ronda anterior (todos con ganador)</param>
        /// <returns>Lista de partidos de la ronda siguiente</returns>
        /// <exception cref="ArgumentException"></exception>
        public static List<Partido> GenerarSiguienteRonda(List<Partido> rondaAnterior)
        {
            // Recursos
            List<Partido> partidos = new List<Partido>();
            int numRonda;
            Participante? ganador1;

            // 1.- Comprobación de que hay ronda siguiente (la final no tiene)
            if (rondaAnterior.Count < 2)
                throw new ArgumentException("ERROR: La ronda anterior era la final");

            // 2.- Comprobación de que todos los partidos tienen ganador
            foreach (Partido partido in rondaAnterior)
            {
                if (partido.Ganador == null)
                    throw new ArgumentException("ERROR: Faltan resultados de la ronda anterior");
            }

            // 3.- Número de la nueva ronda
            numRonda = rondaAnterior[0].Ronda + 1;

            // 4.- Emparejamiento de los ganadores de dos en dos
            for (int i = 0; i < rondaAnterior.Count; i = i + 2)
            {
                // Ganador del partido i (el paso 2 ya comprobó que no está vacío)
                ganador1 = rondaAnterior[i].Ganador;
                if (ganador1 != null)
                    partidos.Add(new Partido(numRonda, ganador1, rondaAnterior[i + 1].Ganador));
            }

            return partidos;
        }

        #endregion

        #region METODOS PRIVADOS

        /// <summary>
        /// Devuelve una lista nueva con los participantes en orden aleatorio.
        /// Es como en la pizarra: se va sacando uno al azar y se "tacha" de la lista.
        /// </summary>
        /// <param name="participantes">Participantes inscritos</param>
        /// <returns>Participantes mezclados</returns>
        private static List<Participante> Sortear(List<Participante> participantes)
        {
            // Recursos
            List<Participante> pendientes = new List<Participante>(participantes);  // Copia (no se toca la original)
            List<Participante> sorteados = new List<Participante>();
            int posicion;

            // Mientras queden participantes sin sortear
            while (pendientes.Count > 0)
            {
                // 1.- Se elige una posición al azar entre 0 y Count-1
                posicion = _azar.Next(pendientes.Count);

                // 2.- Se pasa a la lista de sorteados y se "tacha" de pendientes
                sorteados.Add(pendientes[posicion]);
                pendientes.RemoveAt(posicion);
            }

            return sorteados;
        }

        #endregion
    }
}