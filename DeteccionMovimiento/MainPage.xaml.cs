namespace DeteccionMovimiento;

using Microsoft.Maui.Devices.Sensors;

public partial class MainPage : ContentPage
{
    private enum Intensidad { Reposo, Flojo, Mediano, Fuerte }

    // Fuerza del movimiento: cuánto se aparta la magnitud de la gravedad (1 g).
    // Valor en g a partir del cual empieza cada nivel
    private const double UmbralFlojo = 0.2;
    private const double UmbralMediano = 1.0;
    private const double UmbralFuerte = 2.0;

    // Se usa el pico de este intervalo para que el color no parpadee, en milisegundos
    private const long VentanaPico = 500;

    private readonly Queue<(long Tiempo, double Fuerza)> _lecturas = new();
    private int _agitaciones;

    public MainPage()
    {
        InitializeComponent();
    }

    private void BtnDetectar_OnClicked(object? sender, EventArgs e)
    {
        if (!Accelerometer.Default.IsSupported)
        {
            ShakeLabel.Text = "Acelerómetro no disponible";
            return;
        }

        if (Accelerometer.Default.IsMonitoring)
        {
            Accelerometer.Default.Stop();
            Accelerometer.Default.ReadingChanged -= Accelerometer_ReadingChanged;
            Accelerometer.Default.ShakeDetected -= Accelerometer_ShakeDetected;

            MostrarIntensidad(Intensidad.Reposo);
            ShakeLabel.Text = "En pausa";
            BtnDetectar.Text = "Iniciar";
        }
        else
        {
            _lecturas.Clear();
            _agitaciones = 0;
            Agitaciones.Text = "Agitaciones: 0";

            Accelerometer.Default.ReadingChanged += Accelerometer_ReadingChanged;
            Accelerometer.Default.ShakeDetected += Accelerometer_ShakeDetected;
            // Game es la velocidad recomendada para detectar agitaciones
            Accelerometer.Default.Start(SensorSpeed.Game);

            MostrarIntensidad(Intensidad.Reposo);
            BtnDetectar.Text = "Detener";
        }
    }

    // Con SensorSpeed.Game los eventos llegan fuera del hilo de la interfaz
    private void Accelerometer_ReadingChanged(object? sender, AccelerometerChangedEventArgs e)
    {
        var aceleracion = e.Reading.Acceleration;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!Accelerometer.Default.IsMonitoring)
                return;

            var magnitud = Math.Sqrt(aceleracion.X * aceleracion.X
                                     + aceleracion.Y * aceleracion.Y
                                     + aceleracion.Z * aceleracion.Z);
            var fuerza = Math.Abs(magnitud - 1);

            var ahora = Environment.TickCount64;
            _lecturas.Enqueue((ahora, fuerza));
            while (ahora - _lecturas.Peek().Tiempo > VentanaPico)
                _lecturas.Dequeue();

            MovX.Text = $"{aceleracion.X:F2}";
            MovY.Text = $"{aceleracion.Y:F2}";
            MovZ.Text = $"{aceleracion.Z:F2}";
            Magnitud.Text = $"{magnitud:F2}";

            MostrarIntensidad(Clasificar(_lecturas.Max(l => l.Fuerza)));
        });
    }

    private void Accelerometer_ShakeDetected(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (!Accelerometer.Default.IsMonitoring)
                return;

            _agitaciones++;
            Agitaciones.Text = $"Agitaciones: {_agitaciones}";
        });
    }

    private static Intensidad Clasificar(double fuerza) => fuerza switch
    {
        >= UmbralFuerte => Intensidad.Fuerte,
        >= UmbralMediano => Intensidad.Mediano,
        >= UmbralFlojo => Intensidad.Flojo,
        _ => Intensidad.Reposo
    };

    private void MostrarIntensidad(Intensidad nivel)
    {
        if (nivel == Intensidad.Reposo)
        {
            Anillo.IsVisible = false;
            ShakeLabel.ClearValue(Label.TextColorProperty);
            ShakeLabel.Text = "En reposo";
            return;
        }

        var color = Color.FromArgb(nivel switch
        {
            Intensidad.Flojo => "#34C759",
            Intensidad.Mediano => "#FF9F0A",
            _ => "#FF3B30"
        });

        Anillo.Stroke = new SolidColorBrush(color);
        Anillo.BackgroundColor = color.WithAlpha(0.15f);
        Anillo.IsVisible = true;
        ShakeLabel.TextColor = color;
        ShakeLabel.Text = nivel.ToString();
    }
}
