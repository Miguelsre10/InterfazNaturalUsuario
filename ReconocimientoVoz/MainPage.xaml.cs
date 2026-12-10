using CommunityToolkit.Maui.Media;
using System.Globalization; // CultureInfo para elegir el idioma

namespace ReconocimientoVoz
{
    public partial class MainPage : ContentPage
    {

        // Servicio de reconocimiento de voz. Acceso al microfono
        private readonly ISpeechToText _speechToText = SpeechToText.Default;

        // token de cancelacion, permite cancelar la escucha o la peticion de permisos
        private CancellationTokenSource? _cts;

        private bool _escuchando;

        // Array de palabras, si se reconoce -> color que se aplica al cuadro
        private static readonly Dictionary<string, Color> Colores = new()
        {
            ["rojo"] = Colors.Red,
            ["azul"] = Colors.Blue,
            ["amarillo"] = Colors.Yellow,
            ["verde"] = Colors.Green,
            ["naranja"] = Colors.Orange,
            ["morado"] = Colors.Purple,
            ["blanco"] = Colors.White,
            ["negro"] = Colors.Black
        };


        public MainPage()
        {
            InitializeComponent();
        }


        //al mostrarse la página, se suscribe a dos eventos:
        //RecognitionResultUpdated (resultados parciales) y
        //RecognitionResultCompleted (resultado final)
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _speechToText.RecognitionResultUpdated += OnRecognitionResultUpdated;
            _speechToText.RecognitionResultCompleted += OnRecognitionResultCompleted;
        }
        // Al cerrar la pagina, se desuscribe
        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            _speechToText.RecognitionResultUpdated -= OnRecognitionResultUpdated;
            _speechToText.RecognitionResultCompleted -= OnRecognitionResultCompleted;
            //permite abortar la peticion de permisos si se cierra la app mientras el cuadro de la peticion esta abierto
            _cts?.Cancel();
            //detiene el proceso de reconocimiento de voz si se sale de la aplicacion
            if (_escuchando)
                await DetenerAsync();
        }

        private async void StartRecognition_Clicked(object sender, EventArgs e)
        {

            if (_escuchando == true)
            {
                await DetenerAsync();
                return;
            }

            //creamos el token de cancelacion
            _cts = new CancellationTokenSource();

            //pide los permisos, pasamos el token de cancelacion para abortar la operacion en
            //caso de que sea necesario e interrumpir la espera 
            // ej: el usuario sale de la página o cierra la app
            // si el token cambia de estado a cancelado mientras se espera en el await, se aborta la operacoin
            bool tienePermiso = await _speechToText.RequestPermissions(_cts.Token);

            if (!tienePermiso)
            {
                await DisplayAlert("Permiso denegado", "Necesitas conceder permiso de micrófono y voz para usar esta función.", "OK");
                return;
            }

            try
            {
                //se inicia la escucha
                // Culture = new CultureInfo("es-ES") para que reconozca en español
                // ShouldReportPartialResults = true para comprobar resultados parciales y
                // no esperar hasta el final de la escucha
                // y tambien se pasa el token de cancelacion al StartListenAsync para abortar la operacion
                await _speechToText.StartListenAsync(new SpeechToTextOptions
                {
                    Culture = new CultureInfo("es-ES"),
                    ShouldReportPartialResults = true
                }, _cts.Token);

                //marcamos _escuchando como true
                _escuchando = true;

                //cambiamos el aspecto del boton
                StartRecognition.Text = "Detener Reconocimiento";
                StartRecognition.BackgroundColor = Colors.Red;
                EstadoLabel.Text = "Escuchando...";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        //detiene la escucha y restaura el aspecto del boton
        private async Task DetenerAsync()
        {
            //se pasa un CancellationToken vacio, que hace que no se pueda abortar la operacion 
            await _speechToText.StopListenAsync(CancellationToken.None);
            // Cambiamos el estado del token a cancelar
            _cts?.Cancel();
            // liberamos los recursos del token
            _cts?.Dispose();
            // y eliminamos la referencia. Evita que se llame al objeto liberado
            _cts = null;
            //restauramos el aspecto del boton
            RestaurarBoton();
        }
        /*
         * CancellationTokenSource implementa IDisposable. 
         * Internamente puede tener recursos del sistema (por ejemplo, un temporizador si 
         * usas CancelAfter, o registros de callbacks asociados a los tokens). 
         * Dispose() los libera de forma inmediata en lugar de esperar al recolector de basura.
         * 
         * Después de Dispose(), el objeto queda inservible. 
         * Usar _cts.Token o llamar a _cts.Cancel() sobre un 
         * source liberado puede lanzar ObjectDisposedException.
         * 
         * 
         * _cts = null: eliminar la referencia
         * Dispose() no pone la variable a null. 
         * Tras liberarlo, _cts sigue apuntando a un objeto ya inservible. 
         * Poner _cts = null tiene dos efectos:
         * 
         * 1. Evita usar por error un objeto liberado. 
         * Gracias al operador ?. de _cts?.Cancel(), si es null simplemente no hace nada, 
         * en lugar de lanzar ObjectDisposedException.
         * 
         * 2. Deja claro el estado: null significa "no hay sesión de escucha activa". 
         * Es coherente con el tipo CancellationTokenSource? que declaraste.
         */


        //restaura el aspecto del boton 
        private void RestaurarBoton()
        {
            _escuchando = false;
            StartRecognition.Text = "Iniciar Reconocimiento";
            StartRecognition.BackgroundColor = Colors.Green;
        }


        //Se dispara varias veces mientras el usuario aún habla
        /*
         * porque en StartListenAsync --> ShouldReportPartialResults = true
         * Si se dice "ponlo en rojo", puede llegar primero "ponlo", luego "ponlo en" y luego "ponlo en rojo"
         */
        // e.RecognitionResult es directamente un string, por eso no lleva .Text
        private void OnRecognitionResultUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e)
        {
            //ejecutar un bloque de código en el hilo principal
            MainThread.BeginInvokeOnMainThread(() =>
            {
                //actualizamos la transcripcion y se llama a AplicarColor
                TranscripcionLabel.Text = $"Escuché: '{e.RecognitionResult}'";
                AplicarColor(e.RecognitionResult);
            });
        } 

        //Se dispara una vez, cuando el reconocedor da por terminada la escucha
        private void OnRecognitionResultCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // e.RecognitionResult
                //      .IsSuccessful
                //      .Text
                if (e.RecognitionResult.IsSuccessful)
                {
                    TranscripcionLabel.Text = $"Escuché: '{e.RecognitionResult.Text}'";
                    if (!AplicarColor(e.RecognitionResult.Text))
                        EstadoLabel.Text = "No reconozco ese color";
                }
                else
                {
                    EstadoLabel.Text = "No se entendió nada, inténtalo de nuevo";
                }
                RestaurarBoton();
            });
        }

        // Busca un nombre de color dentro del texto y lo aplica. Devuelve true si lo encontró.
        private bool AplicarColor(string? texto)
        {
            // si esta vacio o es null devielve false
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            // se pasa a minusculas para la comparacion
            string t = texto.ToLowerInvariant();

            // se compara cada color designado con el texto
            // si un color existe dentro del texto
            // se aplica ese color y se devuelve true
            foreach (var (nombre, color) in Colores)
            {
                if (t.Contains(nombre))
                {
                    CuadroColor.BackgroundColor = color;
                    EstadoLabel.Text = $"Color cambiado a {char.ToUpper(nombre[0])}{nombre[1..]}";
                    return true;
                }
            }
            return false;
        }



        /*
         * Apple
         * No funciona el metodo que detiene el reconocimineto
         * 
         * 
         */
    }
}
