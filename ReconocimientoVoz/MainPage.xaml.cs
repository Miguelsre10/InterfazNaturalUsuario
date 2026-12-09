using CommunityToolkit.Maui.Media;
using System.Globalization;

namespace ReconocimientoVoz
{
    public partial class MainPage : ContentPage
    {

        // Servicio de reconocimiento de voz, inyectado desde MauiProgram.cs
        private readonly ISpeechToText _speechToText = SpeechToText.Default;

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


        // Nos suscribimos a los eventos al mostrar la página y nos desuscribimos al salir
        protected override void OnAppearing()
        {
            base.OnAppearing();
            _speechToText.RecognitionResultUpdated += OnRecognitionResultUpdated;
            _speechToText.RecognitionResultCompleted += OnRecognitionResultCompleted;
        }
        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            _speechToText.RecognitionResultUpdated -= OnRecognitionResultUpdated;
            _speechToText.RecognitionResultCompleted -= OnRecognitionResultCompleted;
            if (_escuchando)
                await DetenerAsync();
        }

        private async void StartRecognition_Clicked(object sender, EventArgs e)
        {
            _cts = new CancellationTokenSource();

            bool tienePermiso = await _speechToText.RequestPermissions(_cts.Token);

            if (!tienePermiso)
            {
                await DisplayAlert("Permiso denegado", "Necesitas conceder permiso de micrófono y voz para usar esta función.", "OK");
                return;
            }

            try
            {
                await _speechToText.StartListenAsync(new SpeechToTextOptions
                {
                    Culture = new CultureInfo("es-ES"),
                    ShouldReportPartialResults = true
                }, _cts.Token);

                _escuchando = true;
                StartRecognition.Text = "Detener Reconocimiento";
                StartRecognition.BackgroundColor = Colors.Red;
                EstadoLabel.Text = "Escuchando...";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }


        private async Task DetenerAsync()
        {
            await _speechToText.StopListenAsync(CancellationToken.None);
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            RestaurarBoton();
        }

        private void RestaurarBoton()
        {
            _escuchando = false;
            StartRecognition.Text = "Iniciar Reconocimiento";
            StartRecognition.BackgroundColor = Colors.Green;
        }

        private void OnRecognitionResultUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                TranscripcionLabel.Text = $"Escuché: '{e.RecognitionResult}'";
                AplicarColor(e.RecognitionResult);
            });
        }

        private void OnRecognitionResultCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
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
            if (string.IsNullOrWhiteSpace(texto))
                return false;

            string t = texto.ToLowerInvariant();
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
    }
}
