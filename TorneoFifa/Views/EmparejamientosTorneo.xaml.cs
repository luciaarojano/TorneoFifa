using Microsoft.Maui.Controls.Shapes;   // Para RoundRectangle (bordes redondeados creados desde código)
using TorneoFifa.Enums;                 // Para poder usar la enumeración TipoTorneo
using TorneoFifa.Models;                // Para poder usar Torneo, Participante y Partido
using TorneoFifa.Services;              // Para poder usar GestionTorneos y GestionEmparejamientos

namespace TorneoFifa.Views;

public partial class EmparejamientosTorneo : ContentPage
{
    // CONSTANTES
    private const string COLOR_TEXTO_SECUNDARIO = "#ABA9C2";
    private const string COLOR_CAMPO = "#110F1B";
    private const string COLOR_BORDE = "#29273F";
    private const string COLOR_VIOLETA = "#6C5CE7";
    private const string COLOR_VIOLETA_CLARO = "#B0A6F7";
    private const string COLOR_VERDE = "#34D399";

    // MIEMBROS PRIVADOS
    private Torneo? _torneo;    // Torneo actual (el "?" indica que puede estar vacío si no hay ninguno)

    // Colores de los círculos con las iniciales (los mismos que en Inscripción)
    private string[] _coloresAvatar = { "#6C5CE7", "#E8792B", "#0F9C8C", "#D9468F", "#2B3FC7" };

    // CONSTRUCTORES
    public EmparejamientosTorneo()
	{
		InitializeComponent();
	}
    #region MANEJADORES DE EVENTOS

    /// <summary>
    /// Se ejecuta cada vez que se muestra la página (como en Inscripción):
    /// así se ven los jugadores que se acaban de inscribir
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarTorneoActual();
    }

    /// <summary>
    /// Ocurre al pulsar "Sortear emparejamientos". Llama al sistema de emparejamientos
    /// y muestra los partidos de la ronda 1. Si el torneo se reajusta (caso 3), lo avisa.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void SortearClick(object sender, EventArgs e)
    {
        // Recursos
        int rondasAntes;
        bool hayError = false;
        string mensajeError = "";

        try
        {
            // 1.- Comprobación de que hay un torneo
            if (_torneo == null)
                throw new ArgumentException("ERROR: Primero debe registrar un torneo");

            // 2.- Se guardan las rondas que tenía para saber si se ha reajustado
            rondasAntes = _torneo.NumRondas;

            // 3.- Sorteo: GestionEmparejamientos crea los partidos y los guarda en el torneo
            GestionEmparejamientos.GenerarPrimeraRonda(_torneo);

            // 4.- Aviso si se ha aplicado el caso 3 (el torneo tiene menos rondas que antes)
            if (_torneo.NumRondas != rondasAntes)
            {
                lAviso.Text = $"El torneo se ha reajustado de {rondasAntes} a {_torneo.NumRondas} rondas " +
                              $"({_torneo.NumParticipantes} plazas)";
                brdAviso.IsVisible = true;
            }

            // 5.- Se muestran los partidos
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
            lError.Text = mensajeError;
            brdError.IsVisible = hayError;
        }
    }

    #endregion

    #region METODOS PRIVADOS

    /// <summary>
    /// Pide a GestionTorneos el torneo actual y muestra la página según haya torneo o no
    /// </summary>
    private void CargarTorneoActual()
    {
        try
        {
            // 1.- Se obtiene el torneo actual (lanza excepción si no hay ninguno)
            _torneo = GestionTorneos.ObtenerTorneoActual();

            // 2.- Hay torneo: se muestra el contenido
            brdSinTorneo.IsVisible = false;
            gridContenido.IsVisible = true;
            lNombreTorneo.Text = $"{NombreTipo(_torneo.Nombre)} {_torneo.Anio}";
            brdError.IsVisible = false;
            ActualizarVista();
        }
        catch (Exception)
        {
            // 3.- No hay torneo: se muestra el aviso y se oculta el contenido
            _torneo = null;
            brdSinTorneo.IsVisible = true;
            gridContenido.IsVisible = false;
        }
    }

    /// <summary>
    /// Actualiza los datos del torneo, el caso que se aplica y la lista de partidos
    /// </summary>
    private void ActualizarVista()
    {
        // Recursos
        int numero = 1;     // Número del partido (Partido 1, Partido 2...)

        if (_torneo == null)
            return;

        // 1.- Datos del torneo
        lInfoTorneo.Text = $"{_torneo.Participantes.Count} inscritos · {_torneo.NumParticipantes} plazas · {_torneo.NumRondas} rondas";

        // 2.- Caso de la pizarra que se va a aplicar
        lCaso.Text = GestionEmparejamientos.DescribirCaso(_torneo);

        // 3.- Lista de partidos
        slPartidos.Children.Clear();

        if (_torneo.Partidos.Count == 0)
        {
            // 3.1.- Todavía no se ha sorteado
            bSortear.Text = "Sortear emparejamientos  →";
            lContador.Text = "";
            slPartidos.Children.Add(new Label
            {
                Text = "Pulsa «Sortear emparejamientos» para generar los partidos",
                TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
                FontSize = 13
            });
        }
        else
        {
            // 3.2.- Ya hay partidos: se crea una tarjeta por cada uno
            bSortear.Text = "Volver a sortear  ↻";
            lContador.Text = $"{_torneo.Partidos.Count} partidos";

            foreach (Partido partido in _torneo.Partidos)
            {
                slPartidos.Children.Add(CrearTarjetaPartido(partido, numero));
                numero++;
            }
        }
    }

    /// <summary>
    /// Crea desde código la tarjeta de un partido: jugador 1 | VS | jugador 2
    /// (o "PASA DIRECTO" si el jugador 1 no tiene rival)
    /// </summary>
    /// <param name="partido">Partido a mostrar</param>
    /// <param name="numero">Número del partido</param>
    /// <returns>Border con la tarjeta</returns>
    private Border CrearTarjetaPartido(Partido partido, int numero)
    {
        // Recursos
        VerticalStackLayout contenido;
        Grid enfrentamiento;
        Border centro;
        View derecha;

        // 1.- Grid de 3 columnas: jugador 1 | centro | jugador 2
        enfrentamiento = new Grid { ColumnSpacing = 8 };
        enfrentamiento.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        enfrentamiento.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        enfrentamiento.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });

        // 2.- Centro y lado derecho según tenga rival o no
        if (partido.Jugador2 == null)
        {
            // 2.1.- Sin rival: etiqueta verde "PASA DIRECTO" y hueco libre a la derecha
            centro = CrearEtiquetaCentro("PASA DIRECTO", COLOR_VERDE);
            derecha = new Label
            {
                Text = "Hueco libre",
                TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
                FontSize = 13,
                FontAttributes = FontAttributes.Italic,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
        }
        else
        {
            // 2.2.- Con rival: círculo "VS" y el jugador 2 a la derecha
            centro = CrearEtiquetaCentro("VS", COLOR_VIOLETA);
            derecha = CrearJugador(partido.Jugador2);
        }

        enfrentamiento.Add(CrearJugador(partido.Jugador1), 0, 0);
        enfrentamiento.Add(centro, 1, 0);
        enfrentamiento.Add(derecha, 2, 0);

        // 3.- Título "PARTIDO N" encima del enfrentamiento
        contenido = new VerticalStackLayout { Spacing = 10 };
        contenido.Children.Add(new Label
        {
            Text = $"PARTIDO {numero}",
            TextColor = Color.FromArgb(COLOR_VIOLETA_CLARO),
            FontSize = 11,
            FontAttributes = FontAttributes.Bold
        });
        contenido.Children.Add(enfrentamiento);

        // 4.- Tarjeta redondeada
        return new Border
        {
            BackgroundColor = Color.FromArgb(COLOR_CAMPO),
            Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Padding = new Thickness(14, 12),
            Content = contenido
        };
    }

    /// <summary>
    /// Crea desde código un jugador: círculo con iniciales, nombre completo y curso (centrados)
    /// </summary>
    /// <param name="participante">Jugador</param>
    /// <returns>VerticalStackLayout con el jugador</returns>
    private VerticalStackLayout CrearJugador(Participante participante)
    {
        // Recursos
        VerticalStackLayout jugador;
        string iniciales;
        string colorAvatar;
        int posicion;

        // 1.- Iniciales y color (según su posición en la lista de inscritos, como en Inscripción)
        iniciales = participante.Nombre.Substring(0, 1) + participante.Apellidos.Substring(0, 1);
        posicion = 0;
        if (_torneo != null)
            posicion = _torneo.Participantes.IndexOf(participante);    // IndexOf: posición en la lista
        colorAvatar = _coloresAvatar[posicion % _coloresAvatar.Length];

        // 2.- Círculo, nombre y curso uno debajo de otro
        jugador = new VerticalStackLayout { Spacing = 4, HorizontalOptions = LayoutOptions.Center };
        jugador.Children.Add(new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(colorAvatar),
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            HorizontalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = iniciales,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        });
        jugador.Children.Add(new Label
        {
            Text = participante.NombreCompleto,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            HorizontalTextAlignment = TextAlignment.Center
        });
        jugador.Children.Add(new Label
        {
            Text = participante.Curso,
            TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
            FontSize = 12,
            HorizontalTextAlignment = TextAlignment.Center
        });

        return jugador;
    }

    /// <summary>
    /// Crea la etiqueta redondeada del centro de la tarjeta ("VS" o "PASA DIRECTO")
    /// </summary>
    /// <param name="texto">Texto de la etiqueta</param>
    /// <param name="color">Color de fondo</param>
    /// <returns>Border con el texto</returns>
    private Border CrearEtiquetaCentro(string texto, string color)
    {
        return new Border
        {
            BackgroundColor = Color.FromArgb(color),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(10, 5),
            VerticalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = texto,
                TextColor = Colors.White,
                FontSize = 11,
                FontAttributes = FontAttributes.Bold
            }
        };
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