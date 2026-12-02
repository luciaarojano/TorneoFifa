using Microsoft.Maui.Controls.Shapes;
using TorneoFifa.Enums;
using TorneoFifa.Models;
using TorneoFifa.Services;              // Para poder usar GestionTorneos

namespace TorneoFifa.Views;

public partial class RegistroTorneo : ContentPage
{
    // CONSTANTES
    // Colores que se cambian desde el código (los mismos que en Colors.xaml)
    private const string COLOR_BORDE = "#29273F";
    private const string COLOR_ERROR = "#F0475A";
    private const string COLOR_DORADO = "#F5C451";
    private const string COLOR_VERDE = "#34D399";
    private const string COLOR_VIOLETA = "#6C5CE7";
    private const string COLOR_TEXTO_SECUNDARIO = "#ABA9C2";

    // MIEMBROS PRIVADOS
    private TipoTorneo _tipo;      // Tipo de torneo elegido en las tarjetas
    private bool _hayTipo;         // false hasta que se pulsa una de las tarjetas
    private bool _registrandoOtro; // NUEVO: true mientras se rellena el formulario de "Registrar otro"

    // CONSTRUCTORES
    public RegistroTorneo()
    {
        InitializeComponent();

        // Inicialización de los miembros
        _hayTipo = false;
        _registrandoOtro = false;

        // Vista previa inicial (todavía sin datos)
        ActualizarVistaPrevia();
    }

    #region MANEJADORES DE EVENTOS

    /// <summary>
    /// NUEVO: OnAppearing se ejecuta CADA VEZ que se muestra la página.
    /// Si ya hay un torneo creado (también al abrir la app, desde la BD),
    /// se muestra su tarjeta en lugar del formulario vacío.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        // 1.- Si se está rellenando "Registrar otro" no se tapa el formulario
        if (!_registrandoOtro)
            MostrarTorneoActual();

        // 2.- NUEVO: lista de todos los torneos (los inscritos pueden haber cambiado)
        MostrarListaTorneos();
    }

    /// <summary>
    /// Ocurre al pulsar una de las 3 tarjetas de tipo de torneo (control centralizado).
    /// Se sabe qué tarjeta se ha pulsado por su StyleId.
    /// </summary>
    /// <param name="sender">Border (tarjeta) pulsado</param>
    /// <param name="e"></param>
    private void TipoTapped(object sender, TappedEventArgs e)
    {
        // Recursos
        Border tarjeta = (Border)sender;   // Captura de la tarjeta que genera el evento

        // 1.- Conversión de la tarjeta pulsada al valor del enum
        switch (tarjeta.StyleId)
        {
            case "Navidad":
                _tipo = TipoTorneo.Navidad;
                break;
            case "SemanaSanta":
                _tipo = TipoTorneo.SemanaSanta;
                break;
            case "FinCurso":
                _tipo = TipoTorneo.FinCurso;
                break;
        }
        _hayTipo = true;

        // 2.- Resaltar la tarjeta elegida y actualizar la vista previa
        MarcarTipo(tarjeta);
        ActualizarVistaPrevia();
    }

    /// <summary>
    /// Ocurre cada vez que cambia el texto del año o del número de participantes.
    /// Sirve para que la vista previa se actualice mientras se escribe.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void DatosTextChanged(object sender, TextChangedEventArgs e)
    {
        ActualizarVistaPrevia();
    }

    /// <summary>
    /// Ocurre al pulsar "Registrar torneo". Crea un objeto Torneo con los datos;
    /// si algún dato no es correcto, se muestra el error en el aviso rojo.
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void RegistrarClick(object sender, EventArgs e)
    {
        // Recursos
        Torneo torneo;
        int numParticipantes;
        bool hayError = false;
        string mensajeError = "";

        // Se quitan los errores del intento anterior
        OcultarError();

        try
        {
            // 1.- Comprobación de que se ha elegido un torneo
            if (!_hayTipo)
                throw new ArgumentException("ERROR: Debe seleccionar el tipo de torneo");

            // 2.- Conversión del número de participantes de texto a entero
            numParticipantes = ConvertirNumero(eNumParticipantes.Text);

            // 3.- Creación del torneo: la clase Torneo valida el año y los participantes
            torneo = new Torneo(_tipo, eAnio.Text, numParticipantes);

            // 3.1.- Registro del torneo: queda como torneo actual para la Inscripción
            //       (lanza excepción si ya existe uno con el mismo nombre y año)
            GestionTorneos.RegistrarTorneo(torneo);

            // 4.- Retroalimentación: se muestra la tarjeta de torneo registrado
            _registrandoOtro = false;
            MostrarExito(torneo, "✓ Registrado correctamente");
            MostrarListaTorneos();
        }
        catch (Exception error)
        {
            // Detección del Error
            hayError = true;
            mensajeError = error.Message;
        }
        finally
        {
            if (hayError)
            {
                // Retroalimentación del error: aviso rojo
                lError.Text = mensajeError;
                brdError.IsVisible = true;

                // Se marca en rojo el campo del error (se mira qué palabra contiene el mensaje)
                if (mensajeError.Contains("año"))
                    brdAnio.Stroke = new SolidColorBrush(Color.FromArgb(COLOR_ERROR));
                if (mensajeError.Contains("participantes"))
                    brdNum.Stroke = new SolidColorBrush(Color.FromArgb(COLOR_ERROR));
            }
        }
    }

    /// <summary>
    /// Ocurre al pulsar "Inscribir participantes": abre la página de Inscripción
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void InscribirClick(object sender, EventArgs e)
    {
        // NUEVO: GoToAsync navega a la página con ese Route (definido en AppShell.xaml)
        await Shell.Current.GoToAsync("//inscripcion");
    }

    /// <summary>
    /// Ocurre al pulsar "Registrar otro": deja el formulario vacío para empezar de nuevo
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private void OtroTorneoClick(object sender, EventArgs e)
    {
        _registrandoOtro = true;
        MostrarFormulario();
    }

    /// <summary>
    /// NUEVO: Ocurre al pulsar "Eliminar torneo" en la tarjeta del torneo actual
    /// </summary>
    /// <param name="sender"></param>
    /// <param name="e"></param>
    private async void EliminarClick(object sender, EventArgs e)
    {
        // Recursos
        Torneo torneo;

        try
        {
            torneo = GestionTorneos.ObtenerTorneoActual();
            await PedirEliminar(torneo.CodTorneo);
        }
        catch (Exception error)
        {
            await DisplayAlertAsync("Error", error.Message, "Aceptar");
        }
    }

    /// <summary>
    /// NUEVO: Ocurre al pulsar "Usar" o "Eliminar" en una fila de "Mis torneos"
    /// (control centralizado). El StyleId del botón es "accion-código",
    /// por ejemplo "usar-3" o "eliminar-3".
    /// </summary>
    /// <param name="sender">Botón pulsado</param>
    /// <param name="e"></param>
    private async void TorneosClick(object sender, EventArgs e)
    {
        // Recursos
        Button boton = (Button)sender;                  // Captura del botón que genera el evento
        string[] partes = boton.StyleId.Split('-');     // [0] acción, [1] código del torneo
        int codTorneo = int.Parse(partes[1]);

        switch (partes[0])
        {
            case "usar":
                // Pasa a ser el torneo actual y se muestra su tarjeta
                GestionTorneos.SeleccionarTorneo(codTorneo);
                _registrandoOtro = false;
                MostrarTorneoActual();
                MostrarListaTorneos();
                break;
            case "eliminar":
                await PedirEliminar(codTorneo);
                break;
        }
    }

    #endregion

    #region METODOS PRIVADOS

    /// <summary>
    /// Actualiza la tarjeta de vista previa (nombre, marcador) y las rondas del cuadro
    /// </summary>
    private void ActualizarVistaPrevia()
    {
        // Recursos
        Torneo prueba;
        int numParticipantes;

        // 1.- Nombre del torneo
        if (_hayTipo)
            lNombreTorneo.Text = $"{NombreTipo(_tipo)} {eAnio.Text}";
        else
            lNombreTorneo.Text = "Elige un torneo";

        // 2.- Participantes y rondas
        try
        {
            numParticipantes = ConvertirNumero(eNumParticipantes.Text);

            // Torneo de prueba con el año actual SOLO para que la clase Torneo
            // calcule las rondas (así no se repite aquí la lógica de la potencia de 2)
            prueba = new Torneo(TipoTorneo.Navidad, DateTime.Now.Year.ToString(), numParticipantes);

            lMarcador.Text = $"{prueba.NumParticipantes} · {prueba.NumRondas}";
            lInscritos.Text = $"0 / {prueba.NumParticipantes} inscritos";
            MostrarRondas(prueba.NumParticipantes);
        }
        catch (Exception)
        {
            // Mientras el número no sea válido, la vista previa se queda vacía
            lMarcador.Text = "– · –";
            lInscritos.Text = "0 / – inscritos";
            slRondas.Children.Clear();
            slRondas.Children.Add(new Label
            {
                Text = "Introduce un número de participantes válido (2, 4, 8, 16…)",
                TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
                FontSize = 13
            });
        }
    }

    /// <summary>
    /// Genera una fila por cada ronda del cuadro (igual que la lista de nombres de la Relación 10)
    /// </summary>
    /// <param name="numParticipantes">Número de participantes (potencia de 2)</param>
    private void MostrarRondas(int numParticipantes)
    {
        // Recursos
        int jugadores = numParticipantes;   // Jugadores que quedan en cada ronda
        int numRonda = 1;

        // 1.- Se vacía la lista anterior
        slRondas.Children.Clear();

        // 2.- En cada ronda se juegan jugadores/2 partidos y pasa la mitad
        //     Ej: 8 -> Cuartos (4 partidos) -> Semifinal (2) -> Final (1)
        while (jugadores > 1)
        {
            slRondas.Children.Add(CrearFilaRonda(numRonda, NombreRonda(jugadores), jugadores / 2));
            jugadores = jugadores / 2;
            numRonda++;
        }
    }

    /// <summary>
    /// Crea desde código la fila de una ronda: número | nombre | partidos
    /// </summary>
    /// <param name="numero">Número de ronda</param>
    /// <param name="nombre">Nombre de la ronda (Cuartos de final, Semifinal...)</param>
    /// <param name="partidos">Partidos que se juegan en la ronda</param>
    /// <returns>Grid con la fila</returns>
    private Grid CrearFilaRonda(int numero, string nombre, int partidos)
    {
        // Recursos
        Grid fila;
        Border insignia;
        Label lNombre;
        Label lPartidos;
        string colorInsignia = "#262438";
        string textoPartidos = $"{partidos} partidos";

        // 1.- La final se resalta en violeta y en singular
        if (partidos == 1)
        {
            colorInsignia = COLOR_VIOLETA;
            textoPartidos = "1 partido";
        }

        // 2.- Instanciación del Grid de la fila: 3 columnas (Auto | * | Auto)
        fila = new Grid
        {
            ColumnSpacing = 12,
            Padding = new Thickness(0, 8)
        };
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        fila.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // 3.- Insignia con el número de la ronda
        insignia = new Border
        {
            WidthRequest = 28,
            HeightRequest = 28,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(colorInsignia),
            StrokeShape = new RoundRectangle { CornerRadius = 8 },
            Content = new Label
            {
                Text = numero.ToString(),
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        // 4.- Nombre de la ronda y número de partidos
        lNombre = new Label
        {
            Text = nombre,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14,
            VerticalOptions = LayoutOptions.Center
        };
        lPartidos = new Label
        {
            Text = textoPartidos,
            TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
            FontSize = 13,
            VerticalOptions = LayoutOptions.Center
        };

        // 5.- Adición de los componentes al Grid (columna, fila)
        fila.Add(insignia, 0, 0);
        fila.Add(lNombre, 1, 0);
        fila.Add(lPartidos, 2, 0);

        return fila;
    }

    /// <summary>
    /// Devuelve el nombre de la ronda según los jugadores que quedan
    /// </summary>
    /// <param name="jugadores">Jugadores al empezar la ronda</param>
    /// <returns>Nombre de la ronda</returns>
    private string NombreRonda(int jugadores)
    {
        // Recursos
        string nombre;

        switch (jugadores)
        {
            case 2:
                nombre = "Final";
                break;
            case 4:
                nombre = "Semifinal";
                break;
            case 8:
                nombre = "Cuartos de final";
                break;
            case 16:
                nombre = "Octavos de final";
                break;
            default:
                nombre = $"Ronda de {jugadores}";
                break;
        }

        return nombre;
    }

    /// <summary>
    /// Devuelve el nombre del tipo de torneo para mostrarlo (con espacios)
    /// </summary>
    /// <param name="tipo">Valor del enum</param>
    /// <returns>Texto para la interfaz</returns>
    private string NombreTipo(TipoTorneo tipo)
    {
        // Recursos
        string nombre;

        switch (tipo)
        {
            case TipoTorneo.SemanaSanta:
                nombre = "Semana Santa";
                break;
            case TipoTorneo.FinCurso:
                nombre = "Fin de Curso";
                break;
            default:
                nombre = tipo.ToString();
                break;
        }

        return nombre;
    }

    /// <summary>
    /// Resalta la tarjeta elegida (borde blanco) y atenúa las otras
    /// </summary>
    /// <param name="seleccionada">Tarjeta pulsada</param>
    private void MarcarTipo(Border seleccionada)
    {
        // Recursos
        Border[] tarjetas = { brdNavidad, brdSemanaSanta, brdFinCurso };

        foreach (Border tarjeta in tarjetas)
        {
            if (tarjeta == seleccionada)
            {
                tarjeta.Opacity = 1;
                tarjeta.Stroke = new SolidColorBrush(Colors.White);
                tarjeta.StrokeThickness = 3;
            }
            else
            {
                tarjeta.Opacity = 0.5;
                tarjeta.StrokeThickness = 0;
            }
        }
    }

    /// <summary>
    /// Deja las 3 tarjetas como al principio (ninguna elegida)
    /// </summary>
    private void QuitarSeleccion()
    {
        // Recursos
        Border[] tarjetas = { brdNavidad, brdSemanaSanta, brdFinCurso };

        foreach (Border tarjeta in tarjetas)
        {
            tarjeta.Opacity = 1;
            tarjeta.StrokeThickness = 0;
        }
    }

    /// <summary>
    /// Oculta el aviso de error y devuelve los campos a su color normal
    /// </summary>
    private void OcultarError()
    {
        lError.Text = "";
        brdError.IsVisible = false;
        brdAnio.Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE));
        brdNum.Stroke = new SolidColorBrush(Color.FromArgb(COLOR_BORDE));
    }
    /// <summary>
    /// NUEVO: Pide confirmación y elimina el torneo (con sus inscritos) de la BD.
    /// Solo se puede antes de los emparejamientos.
    /// NUEVO: "async Task" en vez de "async void" porque no es un evento
    /// y se espera (await) desde los manejadores.
    /// </summary>
    /// <param name="codTorneo">Código del torneo</param>
    private async Task PedirEliminar(int codTorneo)
    {
        // Recursos
        Torneo torneo;
        bool confirmado;
        bool hayError = false;
        string mensajeError = "";

        try
        {
            // 1.- Torneo que se va a eliminar
            torneo = GestionTorneos.BuscarTorneo(codTorneo);

            // 2.- NUEVO: DisplayAlertAsync con 2 botones devuelve true si se pulsa el primero
            confirmado = await DisplayAlertAsync("Eliminar torneo",
                $"¿Seguro que quieres eliminar {NombreTipo(torneo.Nombre)} {torneo.Anio}? " +
                $"También se borrarán sus {torneo.Participantes.Count} inscritos.",
                "Sí, eliminar", "Cancelar");

            // 3.- Solo si se confirma
            if (confirmado)
            {
                // 3.1.- Se borra de la BD (lanza excepción si ya tiene emparejamientos)
                GestionTorneos.EliminarTorneo(codTorneo);

                // 3.2.- Si no se está rellenando el formulario, se muestra el torneo actual
                //       (o el formulario vacío si ya no queda ninguno)
                if (!_registrandoOtro)
                {
                    MostrarFormulario();
                    MostrarTorneoActual();
                }

                // 3.3.- Se actualiza la lista
                MostrarListaTorneos();
            }
        }
        catch (Exception error)
        {
            // Detección del Error
            hayError = true;
            mensajeError = error.Message;
        }
        finally
        {
            // Retroalimentación del error
            if (hayError)
                await DisplayAlertAsync("Error", mensajeError, "Aceptar");
        }
    }

    /// <summary>
    /// NUEVO: Genera la lista "Mis torneos": una fila por torneo, el más nuevo arriba
    /// </summary>
    private void MostrarListaTorneos()
    {
        // Recursos
        List<Torneo> torneos = GestionTorneos.Torneos;
        Torneo? actual = null;

        // 1.- Se vacía la lista anterior
        slTorneos.Children.Clear();
        lNumTorneos.Text = torneos.Count.ToString();

        // 2.- Si hay torneos, uno de ellos es el actual (ya no puede lanzar excepción)
        if (torneos.Count > 0)
            actual = GestionTorneos.ObtenerTorneoActual();
        else
            slTorneos.Children.Add(new Label
            {
                Text = "Todavía no has creado ningún torneo",
                TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
                FontSize = 13
            });

        // 3.- Una fila por torneo, recorriendo la lista desde el final (el más nuevo primero)
        for (int i = torneos.Count - 1; i >= 0; i--)
            slTorneos.Children.Add(CrearFilaTorneo(torneos[i], torneos[i] == actual));
    }

    /// <summary>
    /// NUEVO: Crea desde código la fila de un torneo: datos | botones Usar y Eliminar
    /// </summary>
    /// <param name="torneo">Torneo de la fila</param>
    /// <param name="esActual">true si es el torneo actual (se resalta)</param>
    /// <returns>Border con la fila</returns>
    private Border CrearFilaTorneo(Torneo torneo, bool esActual)
    {
        // Recursos
        Border fila;
        Grid contenido;
        VerticalStackLayout datos;
        HorizontalStackLayout botones;
        Button bUsar;
        Button bBorrar;
        string colorBorde = COLOR_BORDE;
        string textoNombre = $"{NombreTipo(torneo.Nombre)} {torneo.Anio}";

        // 1.- El torneo actual se resalta en violeta
        if (esActual)
        {
            colorBorde = COLOR_VIOLETA;
            textoNombre = $"{textoNombre}  ● Actual";
        }

        // 2.- Datos: nombre y "inscritos · estado"
        datos = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        datos.Children.Add(new Label
        {
            Text = textoNombre,
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            FontSize = 14
        });
        datos.Children.Add(new Label
        {
            Text = $"{torneo.Participantes.Count} / {torneo.NumParticipantes} inscritos · {EstadoTorneo(torneo)}",
            TextColor = Color.FromArgb(COLOR_TEXTO_SECUNDARIO),
            FontSize = 12
        });

        // 3.- Botones: "Usar" si no es el actual, "Eliminar" si aún no hay emparejamientos
        botones = new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center };
        if (!esActual)
        {
            bUsar = new Button
            {
                Text = "Usar",
                StyleId = $"usar-{torneo.CodTorneo}",
                BackgroundColor = Color.FromArgb(COLOR_VIOLETA),
                TextColor = Colors.White,
                FontSize = 12,
                CornerRadius = 10,
                HeightRequest = 36
            };
            bUsar.Clicked += TorneosClick;
            botones.Children.Add(bUsar);
        }
        if (torneo.Partidos.Count == 0)
        {
            bBorrar = new Button
            {
                Text = "Eliminar",
                StyleId = $"eliminar-{torneo.CodTorneo}",
                BackgroundColor = Color.FromArgb("#1FF0475A"),
                BorderColor = Color.FromArgb(COLOR_ERROR),
                BorderWidth = 1,
                TextColor = Color.FromArgb("#FF8A97"),
                FontSize = 12,
                CornerRadius = 10,
                HeightRequest = 36
            };
            bBorrar.Clicked += TorneosClick;
            botones.Children.Add(bBorrar);
        }

        // 4.- Grid con 2 columnas (* | Auto)
        contenido = new Grid { ColumnSpacing = 10 };
        contenido.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        contenido.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        contenido.Add(datos, 0, 0);
        contenido.Add(botones, 1, 0);

        // 5.- Border de la fila
        fila = new Border
        {
            Padding = new Thickness(12, 10),
            BackgroundColor = Color.FromArgb("#110F1B"),     // FondoCampo
            Stroke = new SolidColorBrush(Color.FromArgb(colorBorde)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Content = contenido
        };

        return fila;
    }

    /// <summary>
    /// NUEVO: Devuelve en qué punto está el torneo, para la lista
    /// </summary>
    /// <param name="torneo">Torneo</param>
    /// <returns>Texto del estado</returns>
    private string EstadoTorneo(Torneo torneo)
    {
        // Recursos
        string estado;

        if (torneo.Campeon != null)
            estado = "Finalizado";
        else if (torneo.Partidos.Count > 0)
            estado = "En juego";
        else if (torneo.PlazasLibres == 0)
            estado = "Inscripción completa";
        else
            estado = "Inscripción abierta";

        return estado;
    }

    /// <summary>
    /// NUEVO: Si hay torneo actual, muestra su tarjeta. Si no hay ninguno,
    /// se deja la página como está (con el formulario)
    /// </summary>
    private void MostrarTorneoActual()
    {
        // Recursos
        Torneo torneo;

        try
        {
            // 1.- Torneo actual (lanza excepción si no hay ninguno)
            torneo = GestionTorneos.ObtenerTorneoActual();

            // 2.- Se muestra su tarjeta con la etiqueta de "torneo actual"
            MostrarExito(torneo, "● Torneo actual");
        }
        catch (Exception)
        {
            // No hay torneo: se queda el formulario para crear uno
        }
    }

    /// <summary>
    /// Muestra la tarjeta del torneo con sus datos, la vista previa y la inscripción
    /// </summary>
    /// <param name="torneo">Torneo recién creado o torneo actual</param>
    /// <param name="etiqueta">Texto pequeño de arriba de la tarjeta</param>
    private void MostrarExito(Torneo torneo, string etiqueta)
    {
        // Recursos
        int inscritos = torneo.Participantes.Count;
        bool sePuedeEliminar = torneo.Partidos.Count == 0;   // Solo antes de los emparejamientos

        // 1.- Se cambia el formulario por la tarjeta del torneo
        brdFormulario.IsVisible = false;
        brdExito.IsVisible = true;

        // 2.- Datos del torneo
        lEtiquetaExito.Text = etiqueta;
        lTituloExito.Text = $"¡{NombreTipo(torneo.Nombre)} {torneo.Anio} está listo!";
        lExitoParticipantes.Text = torneo.NumParticipantes.ToString();
        lExitoRondas.Text = torneo.NumRondas.ToString();

        // 2.1.- El texto depende de en qué punto está el torneo
        if (!sePuedeEliminar)
            lTextoExito.Text = "El torneo ya está en juego. Consulta los resultados y la clasificación.";
        else if (torneo.PlazasLibres > 0)
            lTextoExito.Text = $"Faltan {torneo.PlazasLibres} de {torneo.NumParticipantes} participantes por inscribir.";
        else
            lTextoExito.Text = "Inscripción completa: ya se pueden generar los emparejamientos.";

        // 3.- Botón eliminar o aviso
        bEliminar.IsVisible = sePuedeEliminar;
        lAvisoEliminar.IsVisible = !sePuedeEliminar;

        // 4.- Vista previa con los datos del torneo
        lNombreTorneo.Text = $"{NombreTipo(torneo.Nombre)} {torneo.Anio}";
        lMarcador.Text = $"{torneo.NumParticipantes} · {torneo.NumRondas}";
        MostrarRondas(torneo.NumParticipantes);

        // 5.- Estado "Activo" y barra de inscritos (de 0 a 1)
        lEstado.Text = "Activo";
        lEstado.TextColor = Color.FromArgb(COLOR_VERDE);
        lInscritos.Text = $"{inscritos} / {torneo.NumParticipantes} inscritos";
        pbInscripcion.Progress = (double)inscritos / torneo.NumParticipantes;
        lEstadoInscripcion.Text = "Inscripciones abiertas";
        if (torneo.PlazasLibres == 0)
            lEstadoInscripcion.Text = "Inscripciones cerradas: cuadro completo";
    }

    /// <summary>
    /// NUEVO: Deja el formulario vacío para registrar un torneo nuevo
    /// (antes estaba dentro de OtroTorneoClick; ahora también se usa al eliminar)
    /// </summary>
    private void MostrarFormulario()
    {
        // 1.- Limpieza de los datos
        eAnio.Text = "";
        eNumParticipantes.Text = "";
        _hayTipo = false;
        QuitarSeleccion();
        OcultarError();

        // 2.- Se vuelve a mostrar el formulario
        brdFormulario.IsVisible = true;
        brdExito.IsVisible = false;

        // 3.- Estado "Borrador" en la vista previa y en la inscripción
        lEstado.Text = "Borrador";
        lEstado.TextColor = Color.FromArgb(COLOR_DORADO);
        pbInscripcion.Progress = 0;
        lEstadoInscripcion.Text = "Se abre al registrar el torneo";

        ActualizarVistaPrevia();
    }

    /// <summary>
    /// Convierte el texto del número de participantes en un entero,
    /// comprobando antes que solo contiene dígitos
    /// </summary>
    /// <param name="texto">Texto introducido</param>
    /// <returns>Número entero</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="FormatException"></exception>
    /// <exception cref="OverflowException"></exception>
    private int ConvertirNumero(string texto)
    {
        // 1.- Comprobación de si la cadena es nula o vacía
        if (string.IsNullOrEmpty(texto))
            throw new ArgumentException("ERROR: No ha introducido el número de participantes");

        // 2.- Comprobación de que todos los caracteres son dígitos
        foreach (char caracter in texto)
        {
            if (!Char.IsDigit(caracter))
                throw new FormatException("ERROR: El número de participantes solo puede contener dígitos");
        }

        // 3.- Comprobación de la longitud (máximo 3 cifras: hasta 999 participantes)
        if (texto.Length > 3)
            throw new OverflowException("ERROR: El número de participantes es demasiado grande");

        // 4.- Conversión a entero
        return int.Parse(texto);
    }

    #endregion
}