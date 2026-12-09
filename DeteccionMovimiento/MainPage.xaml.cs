namespace DeteccionMovimiento;

using Microsoft.Maui.Devices.Sensors;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }


    private void BtnDetectar_OnClicked(object? sender, EventArgs e)
    {
        if (Accelerometer.Default.IsSupported)
        {
            if (Accelerometer.Default.IsMonitoring)
            {
                Accelerometer.Default.Stop();
                Accelerometer.Default.ReadingChanged -= Accelerometer_ReadingChanged;
                BtnDetectar.Text = "Iniciar Detección de Movimiento";
            }
            else
            {
                Accelerometer.Default.Start(SensorSpeed.UI);
                BtnDetectar.Text = "Detener Detección de Movimiento";
                Accelerometer.Default.ReadingChanged += Accelerometer_ReadingChanged;
            }
        }
    }
    
    private void Accelerometer_ReadingChanged(object sender, AccelerometerChangedEventArgs e)
    {
        // Update UI Label with accelerometer state
        MovX.Text = $"X: {e.Reading.Acceleration.X:F2}";
        MovY.Text = $"Y: {e.Reading.Acceleration.Y:F2}";
        MovZ.Text = $"Z: {e.Reading.Acceleration.Z:F2}";

        // Calculate and update the magnitude
        var magnitude = Math.Sqrt(Math.Pow(e.Reading.Acceleration.X, 2) + Math.Pow(e.Reading.Acceleration.Y, 2) + Math.Pow(e.Reading.Acceleration.Z, 2));
        Magnitud.Text = $"Magnitud: {magnitude:F2}";
    }
}