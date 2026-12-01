using System;
using System.Collections.Generic;
using System.Text;
using TorneoFifa.Models;    // Para poder usar Torneo, Participante y Partido

namespace TorneoFifa.Services
{
    /// <summary>
    /// Clase estática con la CLASIFICACIÓN del torneo (paso 4 de la pizarra: "Mostrar la clasificación").
    /// En un torneo de eliminación directa, la clasificación depende de la ronda
    /// a la que ha llegado cada jugador: el campeón primero, luego el finalista,
    /// luego los semifinalistas, etc.
    /// No tiene interfaz: la página que la use solo llama a sus métodos.
    /// </summary>
    public static class GestionClasificacion
    {
        #region METODOS PUBLICOS

        /// <summary>
        /// Devuelve la ronda más alta en la que ha jugado (o pasado directo) un participante
        /// </summary>
        /// <param name="torneo">Torneo con sus partidos</param>
        /// <param name="participante">Jugador a buscar</param>
        /// <returns>Número de ronda (0 si no está en ningún partido)</returns>
        public static int RondaAlcanzada(Torneo torneo, Participante participante)
        {
            // Recursos
            int ronda = 0;

            // Se recorren todos los partidos y se guarda la ronda más alta en la que aparece
            foreach (Partido partido in torneo.Partidos)
            {
                if ((partido.Jugador1 == participante || partido.Jugador2 == participante) && partido.Ronda > ronda)
                    ronda = partido.Ronda;
            }
            return ronda;
        }

        /// <summary>
        /// Indica si el participante sigue vivo en el torneo
        /// (está en la ronda actual y no ha perdido su partido)
        /// </summary>
        /// <param name="torneo">Torneo con sus partidos</param>
        /// <param name="participante">Jugador a comprobar</param>
        /// <returns>true si sigue en juego</returns>
        public static bool SigueEnJuego(Torneo torneo, Participante participante)
        {
            // 1.- Si ya hay campeón, nadie sigue en juego
            if (torneo.Campeon != null)
                return false;

            // 2.- Se busca su partido en la ronda actual
            foreach (Partido partido in torneo.PartidosDeRonda(torneo.RondaActual))
            {
                if (partido.Jugador1 == participante || partido.Jugador2 == participante)
                {
                    // Sigue si el partido no se ha jugado o si lo ha ganado
                    return partido.Ganador == null || partido.Ganador == participante;
                }
            }

            // 3.- No está en la ronda actual: ya fue eliminado
            return false;
        }

        /// <summary>
        /// Texto con la situación del participante: Campeón, Subcampeón,
        /// En juego o la ronda en la que fue eliminado
        /// </summary>
        /// <param name="torneo">Torneo con sus partidos</param>
        /// <param name="participante">Jugador</param>
        /// <returns>Texto para la interfaz</returns>
        public static string Estado(Torneo torneo, Participante participante)
        {
            // Recursos
            int ronda = RondaAlcanzada(torneo, participante);

            if (torneo.Campeon == participante)
                return "Campeón";

            if (SigueEnJuego(torneo, participante))
                return "En juego";

            if (ronda == torneo.NumRondas)
                return "Subcampeón";

            return $"Eliminado en {NombreRonda(torneo, ronda)}";
        }

        /// <summary>
        /// Devuelve la lista de participantes ordenada por clasificación:
        /// primero el campeón y después los que han llegado más lejos
        /// </summary>
        /// <param name="torneo">Torneo con sus partidos</param>
        /// <returns>Participantes ordenados</returns>
        public static List<Participante> ObtenerClasificacion(Torneo torneo)
        {
            // Recursos
            List<Participante> clasificacion = new List<Participante>();
            Participante? campeon = torneo.Campeon;

            // 1.- El campeón va el primero
            if (campeon != null)
                clasificacion.Add(campeon);

            // 2.- Se recorren las rondas de la última a la primera:
            //     en cada vuelta se añaden los que llegaron hasta esa ronda
            for (int ronda = torneo.NumRondas; ronda >= 1; ronda--)
            {
                // 2.1.- Primero los que siguen en juego en esa ronda
                foreach (Participante participante in torneo.Participantes)
                {
                    if (participante != campeon && RondaAlcanzada(torneo, participante) == ronda && SigueEnJuego(torneo, participante))
                        clasificacion.Add(participante);
                }

                // 2.2.- Después los que fueron eliminados en esa ronda
                foreach (Participante participante in torneo.Participantes)
                {
                    if (participante != campeon && RondaAlcanzada(torneo, participante) == ronda && !SigueEnJuego(torneo, participante))
                        clasificacion.Add(participante);
                }
            }

            return clasificacion;
        }

        /// <summary>
        /// Nombre de cada ronda contando desde la final
        /// (ej. con 3 rondas: Cuartos de final, Semifinales y Final)
        /// </summary>
        /// <param name="torneo">Torneo</param>
        /// <param name="ronda">Número de ronda</param>
        /// <returns>Texto para la interfaz</returns>
        public static string NombreRonda(Torneo torneo, int ronda)
        {
            if (ronda == torneo.NumRondas)
                return "Final";
            else if (ronda == torneo.NumRondas - 1)
                return "Semifinales";
            else if (ronda == torneo.NumRondas - 2)
                return "Cuartos de final";
            else
                return $"Ronda {ronda}";
        }

        #endregion
    }
}