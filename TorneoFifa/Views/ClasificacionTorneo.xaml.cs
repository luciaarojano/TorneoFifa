using Microsoft.Maui.Controls.Shapes;   // Para RoundRectangle (bordes redondeados creados desde código)
using TorneoFifa.Enums;                 // Para poder usar la enumeración TipoTorneo
using TorneoFifa.Models;                // Para poder usar Torneo, Participante y Partido
using TorneoFifa.Services;              // Para poder usar GestionTorneos y GestionClasificacion

namespace TorneoFifa.Views;

public partial class ClasificacionTorneo : ContentPage
{
    // CONSTANTES
    private const int ANCHO_COLUMNA = 210;              // Ancho de cada columna del cuadro
    private const int ALTO_CASILLA = 62;                // Alto de cada casilla (partido) del cuadro
    private const int SEPARACION = 10;                  // Separación entre casillas en la primera ronda
    private const string COLOR_TEXTO_SECUNDARIO = "#ABA9C2";
    private const string COLOR_CAMPO = "#110F1B";
    private const string COLOR_BORDE = "#29273F";
    private const string COLOR_VIOLETA_CLARO = "#B0A6F7";
    private const string COLOR_DORADO = "#F5C451";
    private const string COLOR_VERDE = "#34D399";
    private const string COLOR_APAGADO = "#6E6C85";

    // MIEMBROS PRIVADOS
    private Torneo? _torneo;    // Torneo actual (el "?" indica que puede estar vacío si no hay ninguno)

    // Colores de los círculos con las iniciales (los mismos que en Inscripción)
    private string[] _coloresAvatar = { "#6C5CE7", "#E8792B", "#0F9C8C", "#D9468F", "#2B3FC7" };

    // CONSTRUCTORES
    public ClasificacionTorneo()
	{
		InitializeComponent();
	}

    #region MANEJADORES DE EVENTOS

    /// <summary>
    /// Se ejecuta cada vez que se muestra la página: así siempre se ven los últimos resultados
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarTorneoActual();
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
                                     "La clasificación aparecerá cuando se sortee la primera ronda.");
                return;
            }

            // 3.- Hay partidos: se dibuja todo
            brdSinDatos.IsVisible = false;
            slContenido.IsVisible = true;
            ActualizarVista();
        }
        catch (Exception)
        {
            // 4.- No hay torneo
            _torneo = null;
            MostrarAvisoSinDatos("Todavía no hay ningún torneo",
                                 "Registra un torneo para ver aquí su clasificación.");
        }
    }

    /// <summary>
    /// Dibuja el título, el podio, el cuadro y la tabla de clasificación
    /// </summary>
    private void ActualizarVista()
    {
        if (_torneo == null)
            return;

        // 1.- Título con el nombre del torneo
        lTitulo.Text = $"{NombreTipo(_torneo.Nombre)} {_torneo.Anio}";
        if (_torneo.Campeon == null)
            lSubtitulo.Text = $"Torneo en juego · {GestionClasificacion.NombreRonda(_torneo, _torneo.RondaActual)}";
        else
            lSubtitulo.Text = "Torneo terminado";

        // 2.- Podio, cuadro y tabla
        ActualizarPodio();
        CrearCuadro();
        CrearTablaClasificacion();
    }

    /// <summary>
    /// Rellena el podio (solo se ve cuando ya hay campeón)
    /// </summary>
    private void ActualizarPodio()
    {
        // Recursos
        Participante? campeon;
        List<Partido> final;
        Partido partidoFinal;
        Participante? rival;
        string semifinalistas = "";

        if (_torneo == null)
            return;

        campeon = _torneo.Campeon;
        brdPodio.IsVisible = campeon != null;
        if (campeon == null)
            return;

        // 1.- Campeón y subcampeón (el que perdió la final, que solo tiene un partido)
        final = _torneo.PartidosDeRonda(_torneo.NumRondas);
        partidoFinal = final[0];
        rival = partidoFinal.Jugador2;
        lPrimero.Text = campeon.NombreCompleto;
        if (partidoFinal.Jugador1 == campeon && rival != null)
            lSegundo.Text = rival.NombreCompleto;
        else
            lSegundo.Text = partidoFinal.Jugador1.NombreCompleto;

        // 2.- Semifinalistas: los que perdieron en semifinales (si el torneo tiene semifinales)
        if (_torneo.NumRondas >= 2)
        {
            foreach (Partido partido in _torneo.PartidosDeRonda(_torneo.NumRondas - 1))
            {
                if (partido.Jugador2 != null && partido.Ganador == partido.Jugador1)
                    semifinalistas += partido.Jugador2.NombreCompleto + "\n";
                else if (partido.Jugador2 != null)
                    semifinalistas += partido.Jugador1.NombreCompleto + "\n";
            }
        }
        if (semifinalistas == "")
            semifinalistas = "—";
        lTercero.Text = semifinalistas.Trim();
    }

    /// <summary>
    /// Crea el cuadro: una columna por ronda con sus partidos.
    /// Las rondas que aún no se han generado se muestran con huecos "Por decidir".
    /// </summary>
    private void CrearCuadro()
    {
        // Recursos
        VerticalStackLayout columna;
        List<Partido> partidosRonda;
        int numPartidos;
        double separacion;

        if (_torneo == null)
            return;

        slCuadro.Children.Clear();

        for (int ronda = 1; ronda <= _torneo.NumRondas; ronda++)
        {
            // 1.- Separación entre partidos: en cada ronda el "hueco" de cada partido es el doble
            //     que en la anterior, así cada partido queda a la altura de los dos de los que viene
            separacion = ALTO_CASILLA + SEPARACION;
            for (int i = 1; i < ronda; i++)
                separacion = separacion * 2;
            separacion = separacion - ALTO_CASILLA;

            columna = new VerticalStackLayout { WidthRequest = ANCHO_COLUMNA, Spacing = separacion, VerticalOptions = LayoutOptions.Center };

            // 2.- Título de la columna
            columna.Children.Add(new Label
            {
                Text = GestionClasificacion.NombreRonda(_torneo, ronda).ToUpper(),
                TextColor = Color.FromArgb(COLOR_VIOLETA_CLARO),
                FontSize = 11,
                FontAttributes = FontAttributes.Bold
            });

            // 3.- Partidos de la ronda, o huecos si la ronda todavía no existe
            partidosRonda = _torneo.PartidosDeRonda(ronda);
            if (partidosRonda.Count > 0)
            {
                foreach (Partido partido in partidosRonda)
                    columna.Children.Add(CrearCasillaPartido(partido));
            }
            else
            {
                // En cada ronda hay la mitad de partidos que en la anterior
                numPartidos = _torneo.NumParticipantes;
                for (int i = 0; i < ronda; i++)
                    numPartidos = numPartidos / 2;

                for (int i = 0; i < numPartidos; i++)
                    columna.Children.Add(CrearCasillaVacia());
            }

            slCuadro.Children.Add(columna);
        }

        // 4.- Última columna: el campeón
        slCuadro.Children.Add(CrearColumnaCampeon());
    }

    /// <summary>
    /// Crea la casilla de un partido del cuadro: dos filas, una por jugador.
    /// El ganador sale en verde con ✓ y el perdedor apagado.
    /// </summary>
    /// <param name="partido">Partido</param>
    /// <returns>Border con la casilla</returns>
    private Border CrearCasillaPartido(Partido partido)
    {
        // Recursos
        VerticalStackLayout filas = new VerticalStackLayout { Spacing = 6 };

        filas.Children.Add(CrearLineaJugador(partido, partido.Jugador1));
        if (partido.Jugador2 != null)
            filas.Children.Add(CrearLineaJugador(partido, partido.Jugador2));
        else
            filas.Children.Add(new Label { Text = "— pasa directo", TextColor = Color.FromArgb(COLOR_APAGADO), FontSize = 12, FontAttributes = FontAttributes.Italic });

        return new Border
        {
            BackgroundColor = Color.FromArgb(COLOR_CAMPO),
            Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 10),
            HeightRequest = ALTO_CASILLA,
            Content = filas
        };
    }

    /// <summary>
    /// Crea la línea de un jugador dentro de una casilla del cuadro
    /// </summary>
    /// <param name="partido">Partido</param>
    /// <param name="jugador">Jugador de la línea</param>
    /// <returns>Label con el nombre</returns>
    private Label CrearLineaJugador(Partido partido, Participante jugador)
    {
        // Recursos
        Label linea = new Label { FontSize = 13, LineBreakMode = LineBreakMode.TailTruncation };

        if (partido.Ganador == jugador)
        {
            linea.Text = $"✓ {jugador.NombreCompleto}";
            linea.TextColor = Color.FromArgb(COLOR_VERDE);
            linea.FontAttributes = FontAttributes.Bold;
        }
        else if (partido.Ganador != null)
        {
            linea.Text = jugador.NombreCompleto;
            linea.TextColor = Color.FromArgb(COLOR_APAGADO);
        }
        else
        {
            linea.Text = jugador.NombreCompleto;
            linea.TextColor = Colors.White;
        }

        return linea;
    }

    /// <summary>
    /// Casilla de una ronda que todavía no se ha jugado
    /// </summary>
    /// <returns>Border con "Por decidir"</returns>
    private Border CrearCasillaVacia()
    {
        // Recursos
        VerticalStackLayout filas = new VerticalStackLayout { Spacing = 6 };

        filas.Children.Add(new Label { Text = "Por decidir", TextColor = Color.FromArgb(COLOR_APAGADO), FontSize = 13 });
        filas.Children.Add(new Label { Text = "Por decidir", TextColor = Color.FromArgb(COLOR_APAGADO), FontSize = 13 });

        return new Border
        {
            BackgroundColor = Colors.Transparent,
            Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE)),
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 4, 3 },     // Borde discontinuo
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 10),
            HeightRequest = ALTO_CASILLA,
            Content = filas
        };
    }

    /// <summary>
    /// Columna final del cuadro con el trofeo y el nombre del campeón (o "Por decidir")
    /// </summary>
    /// <returns>Columna del campeón</returns>
    private VerticalStackLayout CrearColumnaCampeon()
    {
        // Recursos
        VerticalStackLayout columna = new VerticalStackLayout { WidthRequest = 160, Spacing = 8, VerticalOptions = LayoutOptions.Center };
        string nombre = "Por decidir";
        string color = COLOR_APAGADO;

        if (_torneo != null && _torneo.Campeon != null)
        {
            nombre = _torneo.Campeon.NombreCompleto;
            color = COLOR_DORADO;
        }

        columna.Children.Add(new Label { Text = "CAMPEÓN", TextColor = Color.FromArgb(COLOR_DORADO), FontSize = 11, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center });
        columna.Children.Add(new Image { Source = "trofeo.png", WidthRequest = 70, HeightRequest = 70 });
        columna.Children.Add(new Label { Text = nombre, TextColor = Color.FromArgb(color), FontSize = 14, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center });

        return columna;
    }

    /// <summary>
    /// Crea la tabla de clasificación: posición, jugador y estado.
    /// Los que llegan a la misma ronda comparten posición (ej. dos 3º).
    /// </summary>
    private void CrearTablaClasificacion()
    {
        // Recursos
        List<Participante> clasificacion;
        string estado;
        string estadoAnterior = "";
        int posicion = 0;

        if (_torneo == null)
            return;

        slClasificacion.Children.Clear();
        clasificacion = GestionClasificacion.ObtenerClasificacion(_torneo);

        for (int i = 0; i < clasificacion.Count; i++)
        {
            // 1.- Si el estado cambia respecto al anterior, la posición es la de su lugar en la lista
            estado = GestionClasificacion.Estado(_torneo, clasificacion[i]);
            if (estado != estadoAnterior)
                posicion = i + 1;
            estadoAnterior = estado;

            slClasificacion.Children.Add(CrearFilaClasificacion(clasificacion[i], posicion, estado));
        }
    }

    /// <summary>
    /// Crea una fila de la tabla: posición | iniciales | nombre y curso | estado
    /// </summary>
    /// <param name="participante">Jugador</param>
    /// <param name="posicion">Posición en la clasificación</param>
    /// <param name="estado">Campeón, Subcampeón, En juego o Eliminado en...</param>
    /// <returns>Border con la fila</returns>
    private Border CrearFilaClasificacion(Participante participante, int posicion, string estado)
    {
        // Recursos
        Grid fila = new Grid { ColumnSpacing = 12 };
        VerticalStackLayout datos;
        string iniciales;
        string colorAvatar;
        string colorEstado;
        int indice;

        // 1.- Iniciales y color del avatar (según su posición en la lista de inscritos)
        iniciales = participante.Nombre.Substring(0, 1) + participante.Apellidos.Substring(0, 1);
        indice = 0;
        if (_torneo != null)
            indice = _torneo.Participantes.IndexOf(participante);
        colorAvatar = _coloresAvatar[indice % _coloresAvatar.Length];

        // 2.- Color del estado
        if (estado == "Campeón")
            colorEstado = COLOR_DORADO;
        else if (estado == "Subcampeón")
            colorEstado = COLOR_VIOLETA_CLARO;
        else if (estado == "En juego")
            colorEstado = COLOR_VERDE;
        else
            colorEstado = COLOR_APAGADO;

        // 3.- Columnas: posición | círculo | nombre (*) | estado
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Posición
        fila.Add(new Label
        {
            Text = $"{posicion}º",
            TextColor = Color.FromArgb(colorEstado),
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        }, 0, 0);

        // Círculo con iniciales
        fila.Add(new Border
        {
            WidthRequest = 38,
            HeightRequest = 38,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(colorAvatar),
            StrokeShape = new RoundRectangle { CornerRadius = 19 },
            Content = new Label
            {
                Text = iniciales,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        }, 1, 0);

        // Nombre y curso
        datos = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center };
        datos.Children.Add(new Label { Text = participante.NombreCompleto, TextColor = Colors.White, FontAttributes = FontAttributes.Bold, FontSize = 14 });
        datos.Children.Add(new Label { Text = participante.Curso, TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO), FontSize = 12 });
        fila.Add(datos, 2, 0);

        // Estado
        fila.Add(new Label
        {
            Text = estado,
            TextColor = Color.FromArgb(colorEstado),
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        }, 3, 0);

        return new Border
        {
            BackgroundColor = Color.FromArgb(COLOR_CAMPO),
            Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(12, 8),
            Content = fila
        };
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
        slContenido.IsVisible = false;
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