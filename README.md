# Interfaz Natural de Usuario

Hemos echo dos aplicaciones como práctica para saber como funcionan los sensores que tienen integrados los dispositivos móviles. Para estas prácticas hemos elegido Reconocimiento de voz y Detección de movimiento.

## Reconocimiento de voz

Pulsa el botón para empezar ha decir colores y mostrarlos en la pantalla.

### Funcionalidades

- Hay 8 colores que reconoce la aplicación.
- Se debe hablar en español para que la aplicación te pueda entender.
- Todo lo que dices se muestra en la aplicación.
- Un botón para iniciar o detener el reconocimiento de voz.

### Tecnologías
| Tecnología | Para qué sirve |
| ---------- | -------------- |
| .NET MAUI | Framework que estudiamos en Desarrollo de Interfaces y utilizamos para la aplicación |
| C# | Lógica de la aplicación |
| XAML | Diseño de la interfaz |
| CommunityToolkit.MAUI | Paquete de componentes que trae el servicio SpeechToText |
| Reconocedor de voz del sistema | El Toolkit no reconoce la voz por si mismo: usa el motor nativo de cada plataforma |

### Como usarla
```mermaid
flowchart LR
    A["Abrir la app (Cuadro gris)"] --> B["Pulsar botón"]
    B --> C{"¿Aceptar los permisos?"}
    C --> |Si| D["Decir un color"]
    C --> |No| E["Permisos denegados"]
    D --> F["Mostrar el color dicho y el texto abajo"]
```

### Como funciona

La interfaz está en `MainPage.xaml` y toda la lógica en `MainPage.xaml.cs`.

1. **Permisos.** Al pulsar el botón, la app pide permiso para usar el micrófono con `RequestPermissions`. Antes hay que declarar ese permiso en cada plataforma: `RECORD_AUDIO` en `AndroidManifest.xml` (Android) y `NSMicrophoneUsageDescription` y `NSSpeechRecognitionUsageDescription` en `Info.plist` (iPhone y Mac).
2. **Empezar a escuchar.** Con `StartListenAsync` se arranca el reconocedor de voz en español (`es-ES`) y con los resultados parciales activados (`ShouldReportPartialResults = true`), para que la app reciba el texto mientras hablas y no solo al final.
3. **Eventos.** El reconocedor avisa a la app con dos eventos:
   - `RecognitionResultUpdated`: llega varias veces mientras hablas con lo que lleva entendido ("ponlo" → "ponlo en" → "ponlo en azul").
   - `RecognitionResultCompleted`: llega una sola vez al terminar, con el texto final.
4. **Buscar el color.** Cada vez que llega texto, el método `AplicarColor` lo pasa a minúsculas y mira si contiene alguna palabra del diccionario de colores. Si la encuentra, pinta el cuadro de ese color y muestra "Color cambiado a ...".
5. **Detener.** Al volver a pulsar el botón, o cuando dejas de hablar, se para la escucha con `StopListenAsync` y el botón vuelve a verde.

```csharp
// Palabra que se reconoce -> color que se aplica al cuadro
private static readonly Dictionary<string, Color> Colores = new()
{
    ["rojo"] = Colors.Red,
    ["azul"] = Colors.Blue,
    ["amarillo"] = Colors.Yellow,
    // ... hasta 8 colores
};
```

**Detalles técnicos**

- Los eventos de voz pueden llegar desde otro hilo, y la pantalla solo se puede cambiar desde el hilo principal. Por eso los cambios se hacen dentro de `MainThread.BeginInvokeOnMainThread`.
- Se usa un `CancellationToken` para poder cancelar la petición de permisos o la escucha si el usuario sale de la app.

### Limitaciones y mejoras futuras

**Limitaciones**

- Solo reconoce 8 colores y solo con esas palabras exactas: "violeta" o "lila" no ponen el morado.
- Busca el color dentro de la frase, así que no entiende las negaciones: *"no quiero rojo"* también pone el cuadro rojo.
- Si dices dos colores en la misma frase, gana el que va primero en la lista de la aplicación, no el último que has dicho.
- Solo entiende español de España (`es-ES`).
- Normalmente necesita internet, porque el reconocedor de voz del móvil envía el audio a los servidores de Google o Apple.
- La hemos probado sobre todo en Android. En iPhone el botón de detener no funciona bien.

**Mejoras futuras**

- [ ] Aceptar sinónimos de colores (violeta, lila, celeste...).
- [ ] Quedarse con el último color que se dice.
- [ ] Añadir más comandos de voz, por ejemplo *"reiniciar"* para volver al gris.
- [ ] Poder elegir el idioma.
- [ ] Que el botón de detener funcione también en iPhone.
- [ ] Hacer visible la palabra "Negro" en la lista de comandos (ahora es texto negro sobre fondo negro).

---

## Detección de movimiento

Pulsa el botón para empezar a leer el acelerómetro del dispositivo. La aplicación mide la fuerza del movimiento, la clasifica en niveles de intensidad y cambia el color del borde según el nivel.

### API utilizada

`Microsoft.Maui.Devices.Sensors.Accelerometer`, incluida en .NET MAUI, por lo que no requiere paquetes NuGet.

### Uso

| Miembro | Para qué sirve |
| ------- | -------------- |
| `Accelerometer.Default` | Instancia del acelerómetro (única) |
| `.IsSupported` | Comprueba si el dispositivo tiene acelerómetro |
| `.IsMonitoring` | Indica si el sensor está activo |
| `.Start(SensorSpeed.Game)` | Inicia la lectura (~50 Hz) |
| `.Stop()` | Detiene la lectura |
| `.ReadingChanged` | Evento: nueva lectura (X, Y, Z en unidades de g) |
| `.ShakeDetected` | Evento: el sistema detecta una sacudida |

> El acelerómetro **no requiere permisos** para su uso.

### Cálculos

El acelerómetro mide el efecto de la gravedad sobre el dispositivo, así que en reposo la magnitud vale aproximadamente 1 g.

- **Magnitud:** $\sqrt{x^2 + y^2 + z^2} \approx 1$
- **Fuerza:** $F = |magnitud - 1|$
- **Pico de ventana:** el valor máximo de los últimos 500 ms, para que el color no parpadee.

### Interfaz de usuario

La interfaz está hecha con XAML.

**Variables y objetos**

| Nombre | Tipo | Descripción |
| ------ | ---- | ----------- |
| `Intensidad` | `enum` | Los cuatro niveles que vamos a usar |
| `UmbralFlojo`, `UmbralMediano`, `UmbralFuerte` | `double` | Valor en el que empieza cada nivel de intensidad |
| `VentanaPico` | `long` | Tamaño en milisegundos de la cola de lecturas que se conservan para evitar el parpadeo de la interfaz |
| `_lecturas` | `Queue<(long Tiempo, double Fuerza)>` | Cola de lecturas con su instante de lectura |
| `_agitaciones` | `int` | Número de agitaciones detectadas |

**Eventos**

| Evento | Origen | Cuándo se produce |
| ------ | ------ | ----------------- |
| `Clicked` | `BtnDetectar` | Cuando se pulsa el botón |
| `ReadingChanged` | `Accelerometer` | El sensor entrega una lectura |
| `ShakeDetected` | `Accelerometer` | El sistema detecta una sacudida |

### Manejadores de eventos

**`BtnDetectar_OnClicked`**

Funciona como interruptor según `Accelerometer.Default.IsMonitoring`:

- Si está activo: `Stop()`, se desuscribe de los dos eventos (`-=`), muestra reposo y el botón vuelve a "Iniciar".
- Si no está activo: vacía la cola, pone el contador a 0, se suscribe a los eventos (`+=`) y llama a `Start(SensorSpeed.Game)`.

Si `IsSupported` es `false`, muestra "Acelerómetro no disponible" y no hace nada más.

**`Accelerometer_ReadingChanged`**

1. Lee `e.Reading.Acceleration` (X, Y, Z).
2. Entra en `MainThread.BeginInvokeOnMainThread(...)`, porque los eventos de sensores pueden llegar fuera del hilo de la interfaz y tocar un control desde otro hilo lanza una excepción.
3. Calcula la magnitud y la fuerza.
4. Guarda la lectura en la cola y descarta las realizadas hace más de 500 ms.
5. Actualiza los `Label` con formato `{valor:F2}` (2 decimales).
6. Clasifica el pico con `Clasificar(_lecturas.Max(l => l.Fuerza))` y lo muestra.

**`Accelerometer_ShakeDetected`**

Suma 1 a `_agitaciones` y actualiza la etiqueta. La comprobación de `IsMonitoring` ignora los eventos que lleguen tras detener las lecturas.

### Métodos auxiliares

- **`Clasificar(double)`**: un `switch` que clasifica las lecturas. Si el valor está por encima del umbral (condición), se le asigna el tipo correspondiente; si no, se pasa a la siguiente comprobación.
- **`MostrarIntensidad(Intensidad)`**: cambia el color del borde según el nivel de la lectura. En reposo oculta el aro y restaura el color.
