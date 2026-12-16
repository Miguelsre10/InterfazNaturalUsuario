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

```mermaid
sequenceDiagram
    actor Usuario
    participant App as App (MainPage)
    participant Voz as Reconocedor de voz
    Usuario->>App: Pulsa Iniciar Reconocimiento
    App->>Voz: RequestPermissions()
    Voz-->>App: Permiso concedido
    App->>Voz: StartListenAsync(es-ES)
    Usuario->>Voz: Dice "ponlo en azul"
    Voz-->>App: RecognitionResultUpdated (texto parcial)
    App->>App: AplicarColor() pinta el cuadro de azul
    Voz-->>App: RecognitionResultCompleted (texto final)
    App->>App: El botón vuelve a verde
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
