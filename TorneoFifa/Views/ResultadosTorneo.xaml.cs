using Microsoft.Maui.Controls.Shapes;   // Para RoundRectangle (bordes redondeados creados desde código)
using TorneoFifa.Enums;                 // Para poder usar la enumeración TipoTorneo
using TorneoFifa.Models;                // Para poder usar Torneo, Participante y Partido
using TorneoFifa.Services;              // Para poder usar GestionTorneos y GestionEmparejamientos

namespace TorneoFifa.Views;

public partial class ResultadosTorneo : ContentPage
{
    // CONSTANTES
    private const string COLOR_TEXTO_SECUNDARIO = "#ABA9C2";
    private const string COLOR_CAMPO = "#110F1B";
    private const string COLOR_BORDE = "#29273F";
    private const string COLOR_BORDE_ACTIVO = "#4A4670";
    private const string COLOR_VIOLETA_CLARO = "#B0A6F7";
    private const string COLOR_VERDE = "#34D399";
    private const string COLOR_VERDE_FONDO = "#2634D399";   // Verde transparente (los 2 primeros dígitos son la opacidad)
    private const string COLOR_PERDEDOR = "#6E6C85";

    // MIEMBROS PRIVADOS
    private Torneo? _torneo;    // Torneo actual (el "?" indica que puede estar vacío si no hay ninguno)

    // CONSTRUCTORES
    public ResultadosTorneo()
	{
		InitializeComponent();
	}

    #region MANEJADORES DE EVENTOS

    /// <summary>
    /// Se ejecuta cada vez que se muestra la página (como en Inscripción y Emparejamientos)
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarTorneoActual();
    }

    /// <summary>
    /// Ocurre al pulsar el botón de un jugador (control centralizado para todos los partidos).
    /// El StyleId del botón guarda "posición del partido-jugador", por ejemplo "3-2"
    /// = partido número 3 de la lista, gana el jugador 2.
    /// </summary>
    /// <param name="sender">Botón del jugador pulsado</param>
    /// <param name="e"></param>
    private void GanadorClick(object sender, EventArgs e)
    {
        // Recursos
        Button boton = (Button)sender;     // Captura del botón que genera el evento
        string[] partes;
        int indice;
        int jugador;
        Partido partido;
        Participante? ganador;
        bool hayError = false;
        string mensajeError = "";

        try
        {
            if (_torneo == null)
                throw new ArgumentException("ERROR: Primero debe registrar un torneo");

            // 1.- NUEVO: Split separa el texto por el guion -> "3-2" queda como {"3", "2"}
            partes = boton.StyleId.Split('-');
            indice = int.Parse(partes[0]);
            jugador = int.Parse(partes[1]);

            // 2.- Partido pulsado y jugador que gana
            partido = _torneo.Partidos[indice];
            if (jugador == 1)
                ganador = partido.Jugador1;
            else
                ganador = partido.Jugador2;

            if (ganador == null)
                throw new ArgumentException("ERROR: Este partido no tiene segundo jugador");

            // 3.- Registro del ganador (el torneo comprueba que es la ronda actual)
            _torneo.RegistrarGanador(partido, ganador);

            // 3.1.- Se guarda el resultado en la base de datos
            GestionBD.GuardarPartidos(_torneo);

            // 4.- Se vuelve a dibujar la página con el resultado
            ActualizarVista();
        }
        catch (Exception error)
        {
            // Detección del Error
            hayError = true;
            mensajeError = error.Message;
        }
        finally
        {
            // Retroalimentación: se muestra u oculta el aviso de error
            MostrarError(hayError, mensajeError);
        }
    }

    /// <summary>
    /// Ocurre al pulsar "Generar siguiente ronda": empareja a los ganadores
    /// de la ronda actual y crea los partidos de la ronda siguiente
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void AvanzarClick(object sender, EventArgs e)
    {
        // Recursos
        bool hayError = false;
        string mensajeError = "";

        try
        {
            if (_torneo == null)
                throw new ArgumentException("ERROR: Primero debe registrar un torneo");

            // 1.- Se crea la ronda siguiente (lanza excepción si faltan resultados)
            GestionEmparejamientos.AvanzarRonda(_torneo);

            // 2.- Se muestran los nuevos partidos
            ActualizarVista();
        }
        catch (Exception error)
        {
            hayError = true;
            mensajeError = error.Message;
        }
        finally
        {
            MostrarError(hayError, mensajeError);
        }
    }

    #endregion

    #region METODOS PRIVADOS

    /// <summary>
    /// Pide el torneo actual y muestra la página según haya torneo y sorteo o no
    /// </summary>
    private void CargarTorneoActual()
    {
        try
        {
            // 1.- Se obtiene el torneo actual (lanza excepción si no hay ninguno)
            _torneo = GestionTorneos.ObtenerTorneoActual();

            // 2.- Hay torneo pero todavía no se ha hecho el sorteo
            if (_torneo.Partidos.Count == 0)
            {
                MostrarAvisoSinDatos("Todavía no hay emparejamientos",
                                     "Ve a «Emparejamientos» y sortea la primera ronda.");
                return;
            }

            // 3.- Hay partidos: se muestra el contenido
            brdSinDatos.IsVisible = false;
            gridContenido.IsVisible = true;
            MostrarError(false, "");
            ActualizarVista();
        }
        catch (Exception)
        {
            // 4.- No hay torneo
            _torneo = null;
            MostrarAvisoSinDatos("Todavía no hay ningún torneo",
                                 "Registra un torneo, inscribe a los jugadores y sortea los emparejamientos.");
        }
    }

    /// <summary>
    /// Actualiza la tarjeta del torneo, el campeón, el botón de avanzar y la lista de rondas
    /// </summary>
    private void ActualizarVista()
    {
        // Recursos
        int rondaActual;
        int terminadas = 0;
        int pendientes = 0;
        Participante? campeon;

        if (_torneo == null)
            return;

        rondaActual = _torneo.RondaActual;
        campeon = _torneo.Campeon;

        // 1.- Rondas terminadas y partidos pendientes de la ronda actual
        for (int ronda = 1; ronda <= _torneo.NumRondas; ronda++)
        {
            if (_torneo.RondaTerminada(ronda))
                terminadas++;
        }
        foreach (Partido partido in _torneo.PartidosDeRonda(rondaActual))
        {
            if (partido.Ganador == null)
                pendientes++;
        }

        // 2.- Tarjeta del torneo
        lNombreTorneo.Text = $"{NombreTipo(_torneo.Nombre)} {_torneo.Anio}";
        lProgreso.Text = $"{terminadas} / {_torneo.NumRondas} rondas";
        pbRondas.Progress = (double)terminadas / _torneo.NumRondas;
        if (campeon == null)
            lRonda.Text = $"Se juega: {NombreRonda(rondaActual)}";
        else
            lRonda.Text = "Torneo terminado";

        // 3.- Tarjeta del campeón
        brdCampeon.IsVisible = campeon != null;
        if (campeon != null)
        {
            lCampeon.Text = campeon.NombreCompleto;
            lCampeonCurso.Text = $"{campeon.Curso} · {campeon.Usuario}";
        }

        // 4.- Texto de pendientes y botón de avanzar
        if (campeon != null)
        {
            lPendientes.Text = "El torneo ha terminado. ¡Enhorabuena al campeón!";
            bAvanzar.Text = "Torneo terminado";
            bAvanzar.IsEnabled = false;
        }
        else if (rondaActual == _torneo.NumRondas)
        {
            // Se está jugando la final: no hay ronda siguiente
            lPendientes.Text = "Se está jugando la Final. Marca quién gana para conocer al campeón.";
            bAvanzar.Text = "Esperando a la Final";
            bAvanzar.IsEnabled = false;
        }
        else if (pendientes > 0)
        {
            lPendientes.Text = $"Faltan {pendientes} resultado(s) en {NombreRonda(rondaActual)}.";
            bAvanzar.Text = $"Generar {NombreRonda(rondaActual + 1)}  →";
            bAvanzar.IsEnabled = false;
        }
        else
        {
            lPendientes.Text = "Ronda terminada. Ya puedes generar la siguiente.";
            bAvanzar.Text = $"Generar {NombreRonda(rondaActual + 1)}  →";
            bAvanzar.IsEnabled = true;
        }

        // 5.- Lista de rondas: de la más reciente a la primera
        slRondas.Children.Clear();
        for (int ronda = rondaActual; ronda >= 1; ronda--)
        {
            slRondas.Children.Add(CrearTituloRonda(ronda, ronda == rondaActual && campeon == null));

            foreach (Partido partido in _torneo.PartidosDeRonda(ronda))
            {
                // Solo se pueden pulsar los partidos de la ronda que se está jugando
                slRondas.Children.Add(CrearTarjetaPartido(partido, ronda == rondaActual && campeon == null));
            }
        }
    }

    /// <summary>
    /// Crea el título de una ronda con su estado ("En juego" o "Terminada")
    /// </summary>
    /// <param name="ronda">Número de ronda</param>
    /// <param name="enJuego">true si es la ronda que se está jugando</param>
    /// <returns>Grid con el título</returns>
    private Grid CrearTituloRonda(int ronda, bool enJuego)
    {
        // Recursos
        Grid titulo = new Grid { ColumnSpacing = 10, Margin = new Thickness(0, 6, 0, 0) };
        string textoEstado;
        string colorEstado;

        if (enJuego)
        {
            textoEstado = "EN JUEGO";
            colorEstado = COLOR_VIOLETA_CLARO;
        }
        else
        {
            textoEstado = "TERMINADA";
            colorEstado = COLOR_VERDE;
        }

        titulo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        titulo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titulo.Add(new Label
        {
            Text = NombreRonda(ronda),
            TextColor = Colors.White,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        }, 0, 0);
        titulo.Add(new Label
        {
            Text = textoEstado,
            TextColor = Color.FromArgb(colorEstado),
            FontSize = 11,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        }, 1, 0);

        return titulo;
    }

    /// <summary>
    /// Crea la tarjeta de un partido: botón jugador 1 | VS | botón jugador 2.
    /// Si no tiene rival, muestra al jugador con la etiqueta "PASA DIRECTO".
    /// </summary>
    /// <param name="partido">Partido a mostrar</param>
    /// <param name="editable">true si se puede elegir el ganador</param>
    /// <returns>Border con la tarjeta</returns>
    private Border CrearTarjetaPartido(Partido partido, bool editable)
    {
        // Recursos
        Grid contenido = new Grid { ColumnSpacing = 10 };
        int indice;

        if (_torneo == null)
            return new Border();

        // Posición del partido en la lista del torneo (se guarda en el StyleId de los botones)
        indice = _torneo.Partidos.IndexOf(partido);

        contenido.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        contenido.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        contenido.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

        if (partido.Jugador2 == null)
        {
            // 1.- Sin rival: nombre del jugador y etiqueta verde
            contenido.Add(new Label
            {
                Text = $"✓ {partido.Jugador1.NombreCompleto}",
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                FontSize = 14,
                VerticalOptions = LayoutOptions.Center
            }, 0, 0);
            contenido.Add(new Label
            {
                Text = "PASA DIRECTO",
                TextColor = Color.FromArgb(COLOR_VERDE),
                FontAttributes = FontAttributes.Bold,
                FontSize = 11,
                VerticalOptions = LayoutOptions.Center
            }, 2, 0);
        }
        else
        {
            // 2.- Con rival: un botón por jugador y "VS" en medio
            contenido.Add(CrearBotonJugador(partido, partido.Jugador1, $"{indice}-1", editable), 0, 0);
            contenido.Add(new Label
            {
                Text = "VS",
                TextColor = Color.FromArgb(COLOR_VIOLETA_CLARO),
                FontAttributes = FontAttributes.Bold,
                FontSize = 12,
                VerticalOptions = LayoutOptions.Center
            }, 1, 0);
            contenido.Add(CrearBotonJugador(partido, partido.Jugador2, $"{indice}-2", editable), 2, 0);
        }

        // 3.- Tarjeta redondeada
        return new Border
        {
            BackgroundColor = Color.FromArgb(COLOR_CAMPO),
            Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12, 10),
            Content = contenido
        };
    }

    /// <summary>
    /// Crea el botón de un jugador con el color según el resultado:
    /// verde si ha ganado, apagado si ha perdido y normal si aún no se ha jugado
    /// </summary>
    /// <param name="partido">Partido al que pertenece</param>
    /// <param name="jugador">Jugador del botón</param>
    /// <param name="styleId">"posición-jugador" para saber qué se ha pulsado</param>
    /// <param name="editable">true si se puede pulsar</param>
    /// <returns>Botón del jugador</returns>
    private Button CrearBotonJugador(Partido partido, Participante jugador, string styleId, bool editable)
    {
        // Recursos
        Button boton = new Button
        {
            StyleId = styleId,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 48,
            BorderWidth = 1,
            IsEnabled = editable
        };

        // 1.- Aspecto según el resultado
        if (partido.Ganador == jugador)
        {
            // Ganador
            boton.Text = $"✓ {jugador.NombreCompleto}";
            boton.TextColor = Colors.White;
            boton.BackgroundColor = Color.FromArgb(COLOR_VERDE_FONDO);
            boton.BorderColor = Color.FromArgb(COLOR_VERDE);
        }
        else if (partido.Ganador != null)
        {
            // Perdedor
            boton.Text = jugador.NombreCompleto;
            boton.TextColor = Color.FromArgb(COLOR_PERDEDOR);
            boton.BackgroundColor = Color.FromArgb(COLOR_CAMPO);
            boton.BorderColor = Color.FromArgb(COLOR_BORDE);
        }
        else
        {
            // Todavía sin resultado
            boton.Text = jugador.NombreCompleto;
            boton.TextColor = Colors.White;
            boton.BackgroundColor = Color.FromArgb(COLOR_CAMPO);
            boton.BorderColor = Color.FromArgb(COLOR_BORDE_ACTIVO);
        }

        // 2.- Suscripción del evento (todos los botones usan el mismo manejador)
        boton.Clicked += GanadorClick;

        return boton;
    }

    /// <summary>
    /// Nombre de cada ronda contando desde la final
    /// (ej. con 3 rondas: Cuartos de final, Semifinales y Final)
    /// </summary>
    /// <param name="ronda">Número de ronda</param>
    /// <returns>Texto para la interfaz</returns>
    private string NombreRonda(int ronda)
    {
        // Recursos
        int numRondas = 0;

        if (_torneo != null)
            numRondas = _torneo.NumRondas;

        if (ronda == numRondas)
            return "Final";
        else if (ronda == numRondas - 1)
            return "Semifinales";
        else if (ronda == numRondas - 2)
            return "Cuartos de final";
        else
            return $"Ronda {ronda}";
    }

    /// <summary>
    /// Muestra el recuadro de aviso cuando no hay torneo o no hay sorteo
    /// </summary>
    /// <param name="titulo">Título del aviso</param>
    /// <param name="texto">Explicación</param>
    private void MostrarAvisoSinDatos(string titulo, string texto)
    {
        lSinDatosTitulo.Text = titulo;
        lSinDatosTexto.Text = texto;
        brdSinDatos.IsVisible = true;
        gridContenido.IsVisible = false;
    }

    /// <summary>
    /// Muestra u oculta el aviso de error
    /// </summary>
    /// <param name="hayError">true si ha habido error</param>
    /// <param name="mensaje">Mensaje del error</param>
    private void MostrarError(bool hayError, string mensaje)
    {
        lError.Text = mensaje;
        brdError.IsVisible = hayError;
    }

    /// <summary>
    /// Devuelve el nombre del tipo de torneo para mostrarlo (con espacios)
    /// </summary>
    /// <param name="tipo">Valor del enum</param>
    /// <returns>Texto para la interfaz</returns>
    private string NombreTipo(TipoTorneo tipo)
    {
        switch (tipo)
        {
            case TipoTorneo.SemanaSanta:
                return "Semana Santa";
            case TipoTorneo.FinCurso:
                return "Fin de Curso";
            default:
                return tipo.ToString();
        }
    }

    #endregion
}