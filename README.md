# ¡No te me colés!

**Proyecto final de la asignatura Videojuegos.**

Juego 3D hecho en Unity. De 10:00 a 12:00, la fila del restaurante universitario es un campo de batalla: eres el estudiante que madrugó a hacer fila y tu misión es que se cuele la menor cantidad de gente antes de que suene el timbre. Lees las señales de cada colado, actúas antes de que se acomode y gestionas tus herramientas.

| | |
|---|---|
| **Género** | Acción táctica / gestión de tiempo con elementos de *tower defense* y deducción |
| **Vista** | 3D isométrica, en un edificio del campus de la Universidad del Valle (Cali, Colombia) |
| **Partida** | 4 minutos reales = 2 horas de juego (10:00 → 12:00) |
| **Plataforma** | PC (teclado y mouse) |

**La regla de oro:** un colado solo es vulnerable mientras se está metiendo en la fila; cuando ya quedó adentro, es intocable. Cada facultad tiene su señal (*tell*), su herramienta que la saca (*counter*) y una que no le hace nada. Y cuidado: entre 30 % y 50 % de los que llegan son inocentes, y atacarlos agota la paciencia de la fila.

## Equipo

| Integrante | Parte del juego |
|---|---|
| Carlos | Jugador, cámara, las 5 herramientas, selección antes de la partida, semana, tienda de mejoras y efectos |
| Saldaña | Estudiantes, máquina de estados, fila y oleadas |
| Héctor | Partida, interfaz (HUD, resultados) y arte; autor del documento de diseño (GDD) |

## Créditos del modelo 3D

El modelado 3D del edificio **no es de autoría propia**. Proviene del modelo **"Campus univalle"** creado por **Cristian C.** y publicado en SketchUp 3D Warehouse:

- **Modelo original:** [Campus univalle – 3D Warehouse](https://3dwarehouse.sketchup.com/model/ab8c3983-02e8-4ad7-876f-51650091adac/Campus-univalle)
- **Autor:** Cristian C.
- **Última modificación del modelo original:** 4 de septiembre de 2020
- **Licencia:** [General Model License de 3D Warehouse](https://3dwarehouse.sketchup.com/tos/) (Trimble Inc.)

Todo el mérito del modelado le corresponde a su autor. Muchas gracias a Cristian C. por compartir su trabajo.

### Cambios hechos sobre el modelo original

- Se tomó **solo un edificio** del modelo completo del campus (grupo `Group 3876` del archivo original); el resto del campus no se incluye.
- Se convirtió a un prefab de Unity con mallas y materiales propios (`Assets/Edificio`).
- Se cambiaron los colores de los materiales (concreto, ladrillo, metal y vidrio) y se agregaron colisiones.
- Se añadió un suelo de césped alrededor del edificio.

## Créditos de la fuente

La interfaz usa **Anton** (The Anton Project Authors), con licencia SIL Open Font License 1.1: `Assets/Resources/Estilo/Anton.ttf` y su licencia en `Anton-OFL.txt`.

## Créditos de modelos y texturas de la plazoleta

- **Estudiantes** (`Assets/Resources/Estudiantes/Skins`): modelos de [Grab3D](https://grab3d.com) (licencia CC0), reducidos a 9.000 triángulos y con esqueleto de [Mixamo](https://www.mixamo.com). Las variantes de color de ropa son del equipo.
- **Calle, bebedero, arbusto y hierba** (`Assets/Resources/Decoracion`): modelos de [Grab3D](https://grab3d.com) (CC0), reducidos y con texturas a 1K.
- **Textura de pasto** (`Assets/Resources/Decoracion/Texturas/Pasto.jpg`): `grasslight-big.jpg` de los ejemplos de [three.js](https://github.com/mrdoob/three.js/tree/dev/examples/textures/terrain) (licencia MIT), reducida a 1024 px.

## Créditos de audio

El sonido ambiente de la plazoleta (`Assets/Audio/Ambiente.wav`) **no es de autoría propia**:

- **Grabación original:** [Air tone at a university campus quad with birds](https://pixabay.com/sound-effects/city-air-tone-at-a-university-campus-quad-with-birds-32859/), de **leonelmail** (comunidad de Freesound), publicada en Pixabay.
- **Licencia:** [Pixabay Content License](https://pixabay.com/service/license-summary/) (uso libre, también en juegos).
- **Cambios:** se pasó a mono, se recortó a un loop de 22,8 s con un fundido de 2 s entre el final y el principio, y se niveló el volumen.

La música de la partida (`Assets/Resources/Audio/MusicaPartida.ogg`) tampoco es propia:

- **Obra:** *Scheming Weasel (faster version)*, de **Kevin MacLeod** ([incompetech.com](https://incompetech.com)).
- **Licencia:** [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Hay que mantener este crédito.
- **Cambios:** se recortó a un loop exacto de 68,6 s (192 tiempos) con un cruce de 30 ms en la unión y se niveló el pico; en el juego se acelera y se filtra según el reloj.

El resto de los sonidos de `Assets/Audio` son sintetizados por el equipo, y el tic-tac final se genera en el código.

## Requisitos

- **Unity 6** (versión `6000.6.3f1`) con **Universal Render Pipeline (URP)**
- Paquetes **Input System** y **AI Navigation** (vienen en `Packages/manifest.json`)

## Cómo abrirlo

1. Clona el repositorio.
2. En **Unity Hub**: *Add → Add project from disk* y elige la carpeta del proyecto.
3. Abre una escena y dale **Play**:
   - `Assets/Scenes/SampleScene.unity`: zona de pruebas de las herramientas, con objetivos fijos (no está en el Build).
   - `Assets/Scenes/Escena_Saldana.unity`: los estudiantes que llegan por oleadas e intentan colarse en la fila.
   - **`Assets/Scenes/Escena_Juego.unity`: el juego completo** (todo lo anterior + partida, HUD, resultados y audio).

## Controles

| Entrada | Acción |
|---|---|
| W A S D / flechas | Moverse |
| Mouse | Apuntar (el personaje mira al punto del piso) |
| Clic izquierdo | Usar herramienta |
| Clic derecho | Poner conos sobre el hueco que señala el mouse |
| 1–3 / rueda | Sacar una de las 3 herramientas elegidas; la misma tecla la guarda (manos libres). Se empieza con las manos libres: sin herramienta el clic no hace nada y el personaje mira hacia donde camina |
| Q, luego 1–4 | Menú de aliados: contratar Sapo, vendedor de tinto, chismoso o vigilante |
| Esc / P | Pausa |

## Estructura del proyecto

```
Assets/
├── Edificio/          Prefab del edificio (modelo de Cristian C.), mallas y materiales
├── Scenes/            Escena_Juego (el juego completo, única del Build), SampleScene (pruebas de Carlos) y Escena_Saldana (Saldaña)
├── Audio/             Sonidos sintetizados del juego (Héctor)
├── Scripts/
│   ├── Jugador/       Movimiento isométrico y cámara (Carlos)
│   ├── Herramientas/  Las 5 herramientas, bebedero, selección, semana, tienda y efectos (Carlos)
│   ├── Estudiantes/   Estudiante, fila, facultades y spawner por fases (Saldaña)
│   ├── Partida/       GameManager, HUD, resultados, audio, letreros y rendimiento (Héctor)
│   └── Pruebas/       Objetivos y HUD de la zona de pruebas (SampleScene)
├── Datos/             ScriptableObjects de balance (herramientas, jugador, estudiantes)
├── Prefabs/           Estudiante y objetos de los tells
└── Settings/          Configuración de URP (calidad, sombras, anti-aliasing)
```

Las herramientas de editor que se usaron para separar el edificio del modelo del campus y para montar las escenas (menús **Univalle** y **No te me colés**) se retiraron al cerrar la entrega, porque las escenas ya quedaron guardadas. Siguen disponibles en el historial de Git si se necesitan.

## Jugador y herramientas (Carlos)

Implementa la parte de Carlos del reparto del GDD (sección 14.3): el jugador con **cámara isométrica**, las **5 herramientas** de la sección 8, la **selección de 3 herramientas** antes de cada partida, el **desbloqueo por día** de la semana (sección 11), la **tienda de mejoras** y el *juice* de las herramientas. La cámara sigue al jugador y vuelve invisible el edificio que lo tapa (lo que se cruza entre la cámara y el jugador, y los techos y pisos de arriba cuando está bajo techo); las piezas ocultas conservan su colisión.

### Las herramientas

| Herramienta | Tecla | Qué hace | Recarga / munición | Riesgo | Se desbloquea |
|---|---|---|---|---|---|
| **Globos de agua** | ranura | Se lanza en arco hasta donde apunta el mouse (máx. 6 m, se ve la trayectoria) y revienta con lo primero que toca; moja a todos en 0,9 m. Expulsa a quien es débil al agua (Artes) y frena 1 s al resto | 6 globos; se rellenan en el bebedero | Mojar a un inocente: −15 Paciencia | Lunes |
| **Grito** (antes megáfono) | ranura | "¡Hey, se quiere colar!": cono de 5 m y 45° (`OverlapSphere` + ángulo). +60 Vergüenza a todos los del cono. El alcanzado primero lo capta: se queda quieto mirándote (0,9 s, `ConfigEstudiantes.segundosReaccionGrito`) y luego se va o sigue | 10 s | El cono puede atrapar inocentes | Lunes |
| **Silbato** | ranura | Área de 2 m alrededor del jugador. Detiene 2 s a todos, +20 Vergüenza y rompe tratos de cómplice | 8 s | Ninguno: no resta Paciencia | Martes |
| **Cámara del celular** | ranura | Foto a 12 m (rayo largo; las paredes la tapan). +30 Vergüenza y marca **Evidencia**: el colado va 50 % más lento y Derecho ya no puede argumentar | 12 s | Ninguno: fotografiar a un inocente solo gasta la recarga | Miércoles |
| **Conos y cinta** | ranura o **clic derecho** | Cierran 15 s el hueco de la fila más cercano al mouse; ningún colado lo puede reservar | 3 por partida | Ninguno | Jueves |

**Antes de cada partida** (sobre la pantalla de inicio) se eligen hasta 3 herramientas entre las desbloqueadas; quedan en las teclas **1–3** en el orden de la tabla. Las que faltan por desbloquear salen en gris con el día. Los botones `<` `>` cambian de día para probar (se apagan con `SeleccionHerramientas → permitirCambiarDia`).

**La semana** (`Semana.cs`, guardada en `PlayerPrefs`): si sobrevives hasta el timbre pasas al día siguiente; si la fila te expulsa se repite el día. La Dignidad que ganas en cada partida se guarda aunque se repita el día.

**Tienda de mejoras** (botón *Tienda* en la pantalla de inicio): 2 mejoras por herramienta que se pagan con la Dignidad guardada. Se suman sobre una copia del `HerramientaData`, así los assets nunca cambian.

| Herramienta | Mejora 1 | Mejora 2 |
|---|---|---|
| Agua | Agua a presión: +2 m (40) | Botella grande: +3 cargas (30) |
| Grito | Grito con eco: cono +20° (50) | Garganta fresca: recarga −3 s (40) |
| Silbato | Silbato de árbitro: +1 m (30) | Buenos pulmones: recarga −3 s (30) |
| Cámara | Cámara con flash: aturde 1 s (50) | Zoom: +6 m (30) |
| Conos | Conos reforzados: 25 s (40) | Un cono más (40) |

**Juice** (GDD 8: "cada uso exitoso debe tener respuesta inmediata y exagerada"): chispas del color de la herramienta sobre cada estudiante alcanzado y sacudida de cámara; splash, gotas y charco del globo de agua; ondas del grito y del silbato; flash de pantalla de la cámara; los conos aparecen con rebote. Cada herramienta trae su sonido en su `HerramientaData` (`Assets/Audio/Silbato`, `Camara`, `Conos`, `Grito`, `LanzarGlobo` y `Splash` al reventar el globo).

### Scripts

| Script | Para qué |
|---|---|
| `Scripts/Jugador/EntradaJugador.cs` | Acciones del Input System nuevo (WASD/flechas/stick, mouse, clic izquierdo y derecho, rueda, 1–5) |
| `Scripts/Jugador/JugadorIsometrico.cs` | Movimiento relativo a la cámara; mira al punto del piso que señala el mouse |
| `Scripts/Jugador/CamaraIsometrica.cs` | Cámara ortográfica (35°, 45°) que sigue al jugador, oculta el edificio que estorba y se sacude (`Sacudir`) |
| `Scripts/Jugador/JugadorConfig.cs` | ScriptableObject con velocidad (4 m/s), giro, gravedad |
| `Scripts/Herramientas/TipoHerramienta.cs` | Enum del contrato 14.4 |
| `Scripts/Herramientas/IReceptorHerramienta.cs` | Interfaz que implementa el `Estudiante`, `ImpactoHerramienta` y capas `Estudiante` y `Jugador` |
| `Scripts/Herramientas/IApuntadorJugador.cs` | Desacopla las herramientas de la cámara (origen, dirección y punto del piso apuntado) |
| `Scripts/Herramientas/HerramientaData.cs` | ScriptableObject con alcance, cono, recarga, munición, Vergüenza, freno, Evidencia, día de desbloqueo, sonidos y mejoras |
| `Scripts/Herramientas/Herramienta.cs` | Clase base: recarga, munición, congelar (Derecho), mejoras, eventos para el HUD y el audio |
| `Scripts/Herramientas/BotellaAgua.cs` | Agua |
| `Scripts/Herramientas/Megafono.cs` | Grito (la clase conserva el nombre) |
| `Scripts/Herramientas/GloboAgua.cs` | El globo en vuelo (arco, choque) y el charco que deja; `BotellaAgua.cs` lanza, dibuja la trayectoria y aplica la salpicadura |
| `Scripts/Herramientas/Silbato.cs` | Silbato |
| `Scripts/Herramientas/CamaraCelular.cs` | Cámara del celular |
| `Scripts/Herramientas/Conos.cs` | Conos y cinta (y `ConosColocados`, que los quita cuando la fila suelta el hueco) |
| `Scripts/Herramientas/Bebedero.cs` | Zona (trigger) que rellena el agua |
| `Scripts/Herramientas/CinturonHerramientas.cs` | Las herramientas de la partida; teclas 1–5, rueda, clic izquierdo y clic derecho (conos) |
| `Scripts/Herramientas/SeleccionHerramientas.cs` | Selección de 3 herramientas y tienda de mejoras en la pantalla de inicio |
| `Scripts/Herramientas/Semana.cs` | Día de la semana y Dignidad guardada |
| `Scripts/Herramientas/Mejoras.cs` | Compra y aplicación de mejoras |
| `Scripts/Herramientas/EfectosHerramienta.cs` | Efectos hechos en código: líneas, conos, círculos, chispas, ondas, flash de pantalla |
| `Scripts/Pruebas/DianaPrueba.cs`, `HUDHerramientasPrueba.cs` | Objetivos y HUD provisionales de la `SampleScene` |

Datos de balance en `Assets/Datos/` (`Jugador/JugadorConfig` y `Herramientas/Agua`, `Megafono`, `Silbato`, `Camara`, `Conos`).

### Cómo probarlo

1. Abre `Assets/Scenes/Escena_Juego.unity` y dale **Play**.
2. En la pantalla de inicio, presiona `>` hasta el **jueves** para tener las 5 herramientas, elige 3 y haz clic fuera de los botones (o Enter).
3. **WASD** mueve, el **mouse** apunta, **1–3** cambia de herramienta, **clic** la usa y **clic derecho** pone conos sobre el hueco que señalas (si los elegiste).

`Assets/Scenes/SampleScene.unity` queda como **zona de pruebas** de las herramientas con objetivos fijos (no está en el Build).

### Dónde están los objetivos de la SampleScene

Se ubicaron recorriendo la planta baja del edificio con rayos para saber dónde se puede caminar. La planta baja (y≈0) es abierta, con columnas cada ~7 m; hay un segundo piso (y≈3,5) y un techo (y≈7).

- **Fila de inocentes** (grises): vestíbulo sur techado, z≈58,5, de x 219 a 236, con un hueco libre.
- **Sistemas** (azules, counter megáfono): dos en la plazoleta llegando a la fila y uno en el corredor interior.
- **Artes** (naranjas, counter agua): pasillo occidental y fondo del corredor.
- **Bebedero**: entrada occidental del vestíbulo (213, 57).
- **Jugador**: arranca en la plazoleta (229, 46), frente a la fila.

### Para Saldaña (contrato)

El `Estudiante` está en la capa **Estudiante** e implementa `IReceptorHerramienta`. Lo que trae cada `ImpactoHerramienta`:

- `sinCastigo` (silbato, cámara): alcanzar a un inocente o a un Asegurado no dispara `OnFalsoPositivo` ni `OnActuoSobreAsegurado`; el silbato igual detiene 2 s al inocente que viene caminando.
- `rompeTratos` (silbato): para romper el trato del modo cómplice cuando exista.
- `marcaEvidencia` y `ralentizar` (cámara): el `Estudiante` queda con `TieneEvidencia = true` y pierde esa fracción de velocidad. Para Derecho ("argumenta"): solo si `!TieneEvidencia`, `impacto.usuario.GetComponent<CinturonHerramientas>().Buscar(impacto.tipo).Congelar(3f)`.
- La `Fila` tiene `BloquearPuesto`, `Bloqueado` y `HuecoMasCercano` para los conos; `ReservarHueco` ya no entrega huecos bloqueados.

### Para Héctor (HUD y audio)

`CinturonHerramientas.Herramientas`, `.Actual`, evento `Cambiada`; en cada `Herramienta`: `ProgresoRecarga` (0–1, recarga circular), `Municion`, eventos `Usada`, `SinMunicion`, `SinObjetivo` (conos sin hueco cerca), `MunicionCambiada`. Si el `HerramientaData` trae `sonidoUso`, la herramienta lo suena sola y `AudioPartida` no le pone otro encima. `Herramienta.Impacto` (estático) sirve para la telemetría CSV. Para la pantalla entre días: `Semana.Dia`, `Semana.NombreHoy`, `Semana.Dignidad`, `Semana.Reiniciar()` (semana nueva, sin mejoras).

## Estudiantes y fila (Saldaña)

Implementa la parte de Saldaña del reparto del GDD (sección 14.3): la fila, la máquina de estados de los estudiantes, las facultades Sistemas y Artes, los inocentes y el spawner por fases. Se prueba en su propia escena, `Assets/Scenes/Escena_Saldana.unity`, para no chocar con la `SampleScene`.

| Script | Para qué |
|---|---|
| `Scripts/Estudiantes/EstadoEstudiante.cs` | Enums del contrato 14.4: `EstadoEstudiante` y `TipoInocente` |
| `Scripts/Estudiantes/Estudiante.cs` | Máquina de estados Merodeo → Aproximación → Intento → Asegurado / Expulsado / Desistido; implementa `IReceptorHerramienta` de Carlos; Vergüenza individual; eventos para Héctor |
| `Scripts/Estudiantes/FacultadData.cs` | ScriptableObject por facultad: tell, counter, resistencia, tiempo de Intento, velocidad |
| `Scripts/Estudiantes/ConfigEstudiantes.cs` | ScriptableObject con el balance común (decaimiento de Vergüenza 10/s, Aproximación 3 s, radios de disuasión) |
| `Scripts/Estudiantes/Fila.cs` | Puestos, huecos visibles, reservas, ida al baño, abandono y compactación; zona caliente delante del puesto del jugador |
| `Scripts/Estudiantes/SpawnerEstudiantes.cs` | Llegadas por las 5 fases de la sección 5 del GDD (Calma → Estampida), 40 % de inocentes |

Datos de balance en `Assets/Datos/Estudiantes/` (`ConfigEstudiantes`, `Sistemas`, `Artes`) y prefabs en `Assets/Prefabs/Estudiantes/`.

### Cómo probarlo

1. Abre `Assets/Scenes/Escena_Saldana.unity` (trae la fila, el spawner y el NavMesh horneado).
2. Dale **Play**. A los 3 s llega el primer colado.
3. El colado da vueltas en la plazoleta, elige un hueco (disco amarillo en el piso), muestra su tell (Sistemas: celular y audífonos azules; Artes: maqueta naranja) con anillo **amarillo** (Aproximación), y luego se mete con anillo **rojo** (Intento).
4. Sistemas cae con el **megáfono** (2) y Artes con el **agua** (1); la otra herramienta no les hace nada. Una vez dentro de la fila (Asegurado) ya no se puede sacar.
5. Los inocentes no tienen tell ni anillo: atacarlos dispara `OnFalsoPositivo`.

La etiqueta encima de cada uno (facultad, estado, Vergüenza) es para depurar; se apaga en `ConfigEstudiantes → mostrarEtiqueta`.

### Para Héctor (eventos)

```csharp
Estudiante.OnExpulsado            += e => { /* +10 Dignidad; +2 Paciencia si e.EnZonaCaliente */ };
Estudiante.OnDesistido            += e => { /* +5 Dignidad */ };
Estudiante.OnAsegurado            += e => { /* +1 infiltrado; delante si e.EnZonaCaliente; +10 Escándalo */ };
Estudiante.OnFalsoPositivo        += e => { /* −15 Paciencia */ };
Estudiante.OnActuoSobreAsegurado  += e => { /* −5 Paciencia */ };
SpawnerEstudiantes.RelojExterno    = () => segundosDePartida;   // usar el reloj del GameManager
SpawnerEstudiantes.OnCambioFase   += fase => { /* fase.nombre para el HUD */ };
```

Cada `Estudiante` expone `Estado`, `Verguenza` (0–100, para la barra sobre el colado) y `ProgresoIntento` (0–1).

## Partida, interfaz, resultados y audio (Héctor)

Implementa la parte de Héctor del reparto del GDD (sección 14.3): el GameManager con el reloj de 10:00 a 12:00, la Paciencia de la fila, el Escándalo y la Dignidad; el HUD; las pantallas de inicio, pausa y resultados; el audio; los letreros de la fila, y la optimización para llegar a 60 FPS o más. Todo se junta en la escena **`Assets/Scenes/Escena_Juego.unity`**, que es la escena del juego (la primera del Build).

| Script | Para qué |
|---|---|
| `Scripts/Partida/PartidaManager.cs` | GameManager: intro → jugando → pausa → terminada. Reloj de 240 s, fases, Paciencia, Escándalo, Dignidad, derrota y timbre. Escucha los eventos del `Estudiante` (contrato 14.4) y le da el reloj al spawner de Saldaña |
| `Scripts/Partida/PartidaConfig.cs` | ScriptableObject con todo el balance de la partida (`Assets/Datos/Partida/PartidaConfig`) |
| `Scripts/Partida/Puntaje.cs` | Fórmulas del GDD 10: Efectividad, rango, bono de Dignidad, hora de almuerzo |
| `Scripts/Partida/HUDPartida.cs` | HUD (reloj, barras, contadores, herramientas con recarga circular, Vergüenza e Intento sobre cada colado, flechas a colados fuera de pantalla, avisos, menú de aliados) y pantallas de inicio, pausa y resultados |
| `Scripts/Partida/AliadosPartida.cs` | Aliados de la fila (GDD 9): menú con Q, se pagan con Dignidad. El `PartidaManager` lo agrega solo al empezar |
| `Scripts/Partida/UIFabrica.cs` | Arma la interfaz en código (uGUI), sin prefabs que choquen en Git. Estilo tipo Fortnite: fuente Anton con contorno, paneles azules redondeados e inclinados (`Sesgo`), barras segmentadas, botones con relieve que crecen con el mouse, fondo de menú azul → morado e íconos dibujados en código |
| `Scripts/Partida/AudioPartida.cs` | Sonidos en 2D: agua, megáfono, relleno, sin munición, expulsado, falso positivo, colado y timbre (el silbato, la cámara y los conos traen su sonido en su `HerramientaData`) |
| `Scripts/Partida/AmbientePartida.cs` | Ambiente de la plazoleta en loop: sube con el avance de la partida, baja en la pausa y se apaga con el timbre |
| `Scripts/Partida/MusicaPartida.cs` | Música en loop que sube la tensión hacia el timbre: se acelera de a poco (más fuerte en el último cuarto y si ya vas tarde), el filtro se abre al empezar, tic-tac en los últimos 30 s, apagada en la pausa y frenada como un casete al terminar. Se agrega sola |
| `Scripts/Partida/EstiloVisual.cs` | Estilo visual tipo Fortnite (PBR estilizado): sol cálido, cielo azul, posproceso (ACES, saturación, bloom, sombras frías) y el shader de personajes |
| `Resources/Estilo/PersonajeEstilizado.shader` | Shader de todos los personajes (protagonista, estudiantes, aliados, globo): colores vivos, luz suave, sombra cálida para que bajo el techo se vea el color real de la ropa y contorno iluminado (rim light). Sus valores por defecto son el look del juego: se retoca solo ahí |
| `Scripts/Partida/ModeloJugador.cs` | Modelo 3D del protagonista (24 mil triángulos) en lugar de la cápsula. Usa el modelo con esqueleto de Mixamo (`Resources/Jugador/Mixamo`); si no está, el modelo quieto que se balancea al caminar |
| `Scripts/Partida/AnimacionJugador.cs` | Animaciones de Mixamo mezcladas con un PlayableGraph: quieto, caminar y correr según la velocidad y en cuatro direcciones respecto a donde apunta (`CaminarAtras`, `CaminarIzquierda`, `CaminarDerecha` y lo mismo con `Correr`; si falta una, atrás va en reversa); lanzar con los globos de agua (el globo sale de la mano a los 0,25 s) y gritar con el grito y el silbato (de la cintura para arriba); con la derrota grita y se sienta |
| `Scripts/Partida/MarcadoresFila.cs` | Arte de la fila: zona caliente pintada en el piso, "TU PUESTO #40" y la puerta del restaurante |
| `Scripts/Partida/MedidorRendimiento.cs` | FPS en pantalla (F3) e informe `Logs/rendimiento_*.txt` al terminar cada partida |
| `Scripts/Partida/TelemetriaPartida.cs` | Telemetría CSV del GDD: `Logs/telemetria_*.csv` con cada cambio de estado e impacto |

Los sonidos de `Assets/Audio` son sintetizados por nosotros, salvo el ambiente de la plazoleta (ver *Créditos de audio*).

### Cómo probarlo

1. Abre `Assets/Scenes/Escena_Juego.unity` (la escena de Saldaña, que ya trae lo de Carlos, más el grupo `Partida (Héctor)`).
2. Dale **Play**. Sale el **título** (Jugar · Guía / Facultades · Opciones). Jugar (o Enter) pasa a la **historia del día** (clic o Enter avanza, Esc salta) y luego a la **preparación**: eliges hasta 3 herramientas en las tarjetas y das **¡A la fila!** (o Enter). El título sale una vez por sesión; al reiniciar se vuelve directo a la preparación.

| Entrada | Acción |
|---|---|
| Esc / P | Pausa (Seguir, Reiniciar, Salir) |
| R | Reiniciar en la pausa o en los resultados |
| F3 | Mostrar FPS, CPU, GPU, SetPass y sombras |
| F4 *(solo editor o build de desarrollo)* | Tiempo x3 |
| F5 *(depuración)* | Terminar la partida ya (timbre) |
| F6 / F7 *(depuración)* | Usar la herramienta actual contra el colado / el inocente más cercano (si está a tiro) |

### Pantallas e interfaz

- **Flujo**: título → historia del día → preparación → partida (con fundido). El HUD del juego (reloj, barras, estadísticas, herramientas) solo se ve jugando o en la pausa.
- **Guía** (desde el título, la preparación): menú emergente con tres pestañas, *Objetivo*, *Facultades* (solo las que ya aparecieron; las de hoy marcadas NUEVA) y *Controles*.
- **Durante la partida**: sobre cada colado con anillo sale el nombre de su facultad en su color; sin globos, una flecha azul señala el bebedero; al empezar se indica la tecla de la primera herramienta (se empieza con las manos libres). La Dignidad del HUD es la de hoy; la del menú de aliados es la disponible (hoy + guardada), la misma de la tienda.
- **Calma**: en los primeros 80 s llegan solo las facultades nuevas del día, por turnos y empezando por la que saca el agua.
- **Opciones** (desde el título y la pausa): volumen general (se guarda), pantalla completa y mostrar FPS.
- **Estilo**: paleta pizarra con acentos cálidos, contenedores con relieve (degradado, borde grueso más grueso abajo, bisel, sombra) e inclinación leve. Botón principal amarillo → naranja, secundario azul, peligro rojo. Ranuras de herramientas tipo Fortnite: común (gris azulado) y activa (azul), con ícono, tecla en un cuadrito oscuro y estado abajo.
- **Íconos** de las herramientas en `Assets/Arte/Iconos` (asignados en cada `HerramientaData.icono`); las que no tienen ícono muestran su nombre.
- **Cámara**: la sacudida de `CamaraIsometrica` se reinicia al entrar a Play (sin recarga de dominio quedaba activa cientos de segundos y la cámara se volvía loca).

### Historia de la semana (GDD 2.1)

Tienes parcial a la 1:00 p. m. y para llegar comido debes **servirte antes de las 12:30**; eres el #40 de la fila y cada colado que entra delante te retrasa 36 s. Sin colados te sirves a las 12:24, así que con unos 10 delante **llegas tarde y repites el día** (como cuando la fila te saca).

- **Historieta**: si existen imágenes en `Resources/Historia/<día>/01, 02…` (16:9, sin texto), cada viñeta se ve a pantalla completa con un fundido y un acercamiento lento, y el texto va en un recuadro semitransparente abajo. El lunes tiene 9 (guion en el doc *Historieta de apertura*). Para cambiar una, reemplaza la imagen con el mismo nombre.
- **Al empezar cada día** salen sus viñetas (sin imágenes, mientras la cámara recorre la fila; clic o Enter avanza, Esc salta). Lunes: la premisa; martes: Administración vende puestos y llega el silbato; miércoles: Derecho exige pruebas y llega la cámara; jueves: Salud llega de afán y llegan los conos; viernes: el Rey del Colado. Cada día se ven una sola vez: si la fila te saca y repites el día, van directo a las reglas.
- **En la pantalla de reglas** sale el día de hoy y solo las facultades que ya aparecieron (las de hoy, marcadas como NUEVA).
- **Durante la partida** el reloj muestra el día y la fase, y debajo a qué hora te servirías (verde, amarillo o rojo según el límite). El colado fotografiado con la cámara lleva la marca EVIDENCIA.
- **En los resultados** sale si llegaste a tiempo al parcial y la tarjeta de cierre del día (lo que descubriste y qué viene mañana). Si llegaste tarde, el día se repite.

Los textos de cada día y la hora límite están en `PartidaConfig` (`historiaSemana`, `minutoLimiteParcial`).

### Aliados (GDD 9)

Durante la partida, **Q** abre el menú (arriba a la derecha, debajo de las estadísticas) y **1–4** contratan; mientras está abierto, esas teclas no cambian de herramienta. Se pagan con Dignidad: primero la ganada hoy y luego la guardada de días anteriores.

| Aliado | Costo | Qué hace |
|---|---|---|
| Sapo | 30 | Se para al lado de la fila junto a ti y dura toda la partida (máx. 2). Pone un **!** verde sobre los colados a 4 m y avisa cuando el que llega es el que volvió del baño |
| Vendedor de tinto | 20 | 15 s parqueado delante de ti: bloquea el paso (NavMeshObstacle) y los colados tienen que rodearlo |
| Chismoso | 25 | 20 s: a los colados con anillo a 3,5 m les sube la Vergüenza sola (35 por segundo) hasta expulsarlos, y las herramientas les dan 50 % más |
| Vigilante | 80 | Con Escándalo 50 o más y una vez por partida: saca a los colados que se están metiendo a 6 m y deja el Escándalo en 0 |

Costos, duraciones y radios están en `PartidaConfig` (sección *Aliados*). Para el chismoso y el vigilante el `Estudiante` de Saldaña tiene dos ganchos pequeños: `Estudiante.MultiplicadorVerguenza` y `LlegaElVigilante()`. Por ahora los aliados son figuras simples (cápsula o caja con su letrero).

### Reglas implementadas (GDD 6 y 10)

- **Regla de oro**: solo se puede actuar sobre un colado con anillo (Aproximación o Intento). Al que todavía merodea la herramienta no le hace nada y no castiga.
- **Paciencia** empieza en 100: −15 por falso positivo, −5 por actuar sobre un Asegurado, +2 por expulsar a un colado que iba a la zona caliente. En 0 la fila **te saca a ti**: derrota. El grito y la salpicadura no castigan de rebote: si alcanzan a un colado con anillo, los inocentes de al lado solo se quejan; si no alcanzan a ninguno, solo cuenta el principal.
- **Escándalo** +10 por cada colado que se asegura en la zona caliente y −5 por cada colado frustrado. Con Escándalo los colados llegan hasta 35 % más seguido; desde 50 se puede llamar al Vigilante, que lo deja en 0.
- **Dignidad** +10 por expulsado, +5 por desistido y el bono del rango al final (S 100, A 60, B 30, C 10).
- **Efectividad** = frustrados / (frustrados + infiltrados delante) × 100 − 5 × falsos positivos (los de detrás no te atrasan). **Rango** S (≥ 95 % y 0 falsos positivos), A ≥ 85, B ≥ 70, C ≥ 50, D.
- **Hora de almuerzo** = 0,6 min × (puesto + infiltrados delante); después de las 12:30, llegas tarde al parcial y repites el día. El protagonista es el #40 (puesto 11 de la fila + 29 que ya van adentro).
- Al sonar el timbre (o con la derrota) la acción se congela y salen los resultados.

### Rendimiento (meta: 60 FPS o más)

Los ajustes quedaron guardados en `Settings/PC_RPAsset` y `PC_Renderer`:

| Ajuste | Antes | Después | Por qué |
|---|---|---|---|
| Distancia de sombras | 120 m | 55 m | Con la cámara a 35 m el piso visible está entre ~20 y ~52 m |
| Cascadas de sombra | 4 | 1 | La cámara ortográfica ve todo a una profundidad parecida |
| Mapa de sombras | 4096 | 2048 | Alcanza para 55 m |
| SSAO | encendido | apagado | Redibujaba las ~3.800 piezas del edificio en un pase extra |
| MSAA | 4x | apagado | La cámara ya usa SMAA: era antialiasing doble |
| Texturas de color y profundidad | encendidas | apagadas | Ningún efecto las usa |
| Cámara isométrica (`distancia`) | 60 m | 35 m | Mismo encuadre ortográfico, sombras más cortas |

También se optimizó código sin cambiar comportamiento: `CamaraIsometrica` calcula los bounds del edificio una sola vez (ordenados por altura) y usa `SphereCastNonAlloc`; `Estudiante` solo repinta su material y rearma su etiqueta cuando algo cambia. **Cámara en `Escena_Juego`:** `tamano` 8 (antes 10, más cerca del jugador) y `radioCorte` 8 (antes 14). `CamaraIsometrica` tiene la opción nueva `soloBajoTecho` (activa): los techos y pisos de arriba solo se ocultan cuando el jugador tiene un techo encima; antes se ocultaban también con el jugador afuera, en la plazoleta, y el edificio se veía desaparecer por partes.

`Escena_Juego` usa una copia de `ConfigEstudiantes` (`ConfigEstudiantes_Juego`) con las etiquetas de depuración apagadas; `Escena_Saldana` sigue igual.

**Modo prueba de rendimiento:** si junto al `.exe` de una build existe un archivo `prueba_rendimiento.txt`, la partida arranca sola, dura los 240 s, guarda `Logs/rendimiento_*.txt` junto al `.exe` y se cierra. Para jugar normal, borra ese archivo. En una build de Windows (RTX 4060 Laptop, 1920×1080) dio 303 FPS de promedio y 185 FPS en el 1 % más bajo.
