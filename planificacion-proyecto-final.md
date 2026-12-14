# Planificación del Proyecto Final — Multijugador

**Proyecto:** Captura de bandera 2v2 — prototipo multijugador en Unity  
**Carpeta:** `E:\Unity\Final Multijugador`  
**Versión de Unity:** `6000.3.17f1` (revisión `cf0352b38e81`)  
**Documento:** Etapa 1 — Análisis y planificación  
**Versión del documento:** 1.1 — 2026-12-13  
**Estado:** Etapa 1 aprobada. E0–E7 completadas: E1–E6 verificadas con cuatro instancias reales y E7 cerrada con profiling de red/CPU/GC, prueba de 1 editor + 3 builds, validación de autoridad y guion de defensa (2026-12-09 a 2026-12-13).  
**Entregable de la Etapa 1:** este documento, `planificacion-proyecto-final.md`.

> **Cómo leer los estados:** el plan se aprobó con todo **[Planificado]**. Al cerrar cada etapa se actualiza el estado real; el detalle y la evidencia viven en `registro-decisiones.md`.  
> **[Implementado]** significará que el código existe y compila.  
> **[Probado]** significará que la prueba se ejecutó y hay evidencia.  
> **[Pendiente]** significará que todavía no se hizo.  
> No se afirmará que algo está probado sin haberlo ejecutado.

---

## 0. Resumen ejecutivo

### 0.1. El juego

Prototipo de **captura de bandera 2v2** para cuatro jugadores:

- Dos equipos: **Azul** y **Rojo**, con dos jugadores cada uno.
- Una **bandera central**. Un jugador la toma, la lleva y la captura en la base de su propio equipo.
- **Stun** de corto alcance: un disparo hitscan aturde al rival durante 1,8 s. No hay vida, muerte ni respawn.
- Si el portador de la bandera recibe un stun, **suelta la bandera**. La bandera suelta vuelve al centro a los 15 s.
- **Ronda de 5 minutos** o hasta que un equipo llegue a **3 capturas**.
- Si el tiempo termina sin un ganador por capturas, gana el equipo con más capturas; si están igualados, hay **empate**.
- Tres escenas: **menú principal**, **lobby prepartida** y **arena**.
- Infraestructura: **Unity Authentication**, **Sessions**, **Lobby** y **Relay** a través del **Multiplayer Services SDK** (`com.unity.services.multiplayer`), con topología **cliente-servidor** y un jugador **Host**. Sin servidor dedicado.

### 0.2. Decisiones de diseño confirmadas

| Tema | Decisión |
|---|---|
| Perspectiva | Tercera persona, cámara detrás del personaje. |
| Combate | Stun con rayo corto (hitscan), sin daño letal ni respawn. |
| Regla de bandera | Tomarla en el centro y llevarla a la base propia. Si se suelta, queda en el piso y vuelve al centro a los 15 s. |
| Ronda y puntaje | 5 minutos, primero a 3 capturas; si el tiempo termina igualado, empate. |
| Equipos en lobby | Cada jugador elige Azul o Rojo; máximo 2 por equipo; el servidor valida y completa cupos al iniciar. |
| Arte | Primitivas y graybox URP; materiales de equipo Azul/Rojo. |
| Acceso a UGS | El usuario tiene acceso al dashboard de Unity Cloud para habilitar Authentication, Lobby y Relay. |

### 0.3. Pilares técnicos

1. **Autoridad del servidor:** el Host simula y decide movimiento validado, stun, bandera, puntaje, temporizador, equipos y transiciones. Los clientes envían intención de input y peticiones; no escriben estado de gameplay.
2. **NGO para todo lo sincronizado:** `NetworkObject`, `NetworkBehaviour`, `NetworkVariable`, RPCs, `ConnectionApproval`, `NetworkTransform` y `AnticipatedNetworkTransform`.
3. **Sessions + Relay + Lobby unificados:** se usa la API de sesiones vista en clase; no se implementa la integración vieja de Lobby + Relay por separado.
4. **Anticipación y reconciliación reales:** `AnticipatedNetworkTransform` se usa para la anticipación visual del jugador local; la reconciliación se implementa con un buffer de inputs, re-simulación y corrección suave en `OnReanticipate`. Se explica en la defensa que el componente por sí solo **no** reconcilia.
5. **Transiciones de escena con NGO:** después de la carga inicial del menú, todas las transiciones con sesión activa usan `NetworkManager.SceneManager.LoadScene`, no `SceneManager.LoadScene` suelto en cada cliente.
6. **Modularidad:** carpetas y namespaces separados para infraestructura, red, lobby, gameplay, personaje, bandera, combate y UI. Identificadores y comentarios en inglés; textos de UI en español.

### 0.4. Alcance y límites explícitos

**Incluido:** menú, creación y unión a sesión por código, lobby con equipos y ready, arena 2v2, movimiento en tercera persona, stun, bandera, temporizador, victoria/derrota/empate, retorno al menú, desconexiones básicas, pruebas con cuatro instancias y profiling de red.

**No incluido en esta entrega (se declara para evitar ambigüedad):**

- Servidor dedicado y matchmaking público. El enunciado pide Host y sesión por código.
- Host migration. Si el Host se va, la sesión termina; se documenta como limitación.
- Persistencia de progreso, ranking, cuentas externas o Cloud Save. La cátedra lo considera opcional.
- Rollback completo con físicas deterministas. Se implementa anticipación + reconciliación simplificada, que es lo que NGO permite y lo que se vio en clase.
- Bots, espectadores, rematch automático, chat de voz, personalización cosmética y modo espectador.
- Anti-cheat fuerte. El Host es jugador y servidor; se confía en el Host, como en el modelo de la materia. Se validan los RPCs para que un cliente no pueda cambiar estado ajeno.

### 0.5. Entregables del proyecto

1. Proyecto Unity funcional con las tres escenas y el flujo completo.
2. Build de Windows para las pruebas de cuatro instancias.
3. `planificacion-proyecto-final.md` (este documento).
4. `registro-decisiones.md` (se crea al iniciar la Etapa 2 del trabajo, antes de E0, y se actualiza en cada etapa).
5. Evidencia de pruebas: capturas, resultados de Network Simulator y Network Profiler.
6. Guion y video de defensa de 10 minutos.

---

## 1. Resumen de los conocimientos relevantes de la materia, por unidad

### 1.1. Unidad 1 — Evolución, topologías, latencia y diseño

La Unidad 1 establece el vocabulario que se va a defender oralmente:

- **Evolución del multijugador:** del multijugador local al LAN y al online; aparición de los MOGs y de los servicios de infraestructura.
- **Topologías:** peer-to-peer, cliente-servidor, host/cliente (listen server), servidor dedicado y relay. Cada una cambia quién tiene autoridad, cuánto cuesta mantenerla y cómo se resuelven NAT y firewalls.
- **Autoridad:** en un modelo autoritativo el servidor decide el estado; el cliente envía intención. En un modelo cliente-autoritativo el cliente decide y el servidor solo replica, lo que simplifica el desarrollo pero facilita trampas e inconsistencias.
- **Latencia, RTT, jitter, pérdida de paquetes y ancho de banda:** no son lo mismo. El RTT es ida y vuelta; el jitter es la variación; la pérdida obliga a decidir qué se reenvía y qué se descarta.
- **Técnicas de mitigación:** predicción del cliente, reconciliación, interpolación de otros jugadores, compensación de latencia, buffers de input, tick rate, interés por área, compresión y snapshots delta.
- **Diseño de juego multijugador:** cantidad de jugadores, duración de la partida, tamaño del mapa, presupuesto de red, modelo competitivo y expectativa de cheating condicionan la arquitectura.

**Aplicación al proyecto:** cuatro jugadores, arena chica, partidas cortas y un Host con Relay. La autoridad queda en el servidor para equipos, bandera, puntaje y temporizador. El movimiento se anticipa en el cliente para que se sienta responsivo, pero el servidor valida y corrige. El alcance se mantiene chico para poder probarlo y defenderlo.

### 1.2. Unidad 2 — Netcode for GameObjects

Los conceptos de NGO que se usan en el proyecto:

- **`NetworkManager`:** punto de entrada de la red. Configura transporte, prefabs, aprobación de conexión, tick rate y manejo de escenas.
- **`NetworkObject`:** identidad de red de un GameObject. Sin `NetworkObject` no hay spawn ni replicación.
- **`NetworkBehaviour`:** lógica asociada a un `NetworkObject`; permite RPCs, `NetworkVariable` y callbacks de spawn/despawn.
- **`NetworkVariable<T>`:** estado replicado con permisos de lectura y escritura. En cliente-servidor el servidor escribe y los clientes leen por defecto.
- **RPCs:** ejecución remota con `[Rpc(SendTo...)]`; pueden ser confiables o no confiables, y se validan en el servidor.
- **Ownership:** el cliente dueño de un `NetworkObject` puede invocar RPCs de ese objeto; la autoridad de gameplay sigue siendo del servidor.
- **`NetworkTransform`:** sincroniza posición, rotación y escala; interpola en los clientes.
- **`AnticipatedNetworkTransform`:** separa estado anticipado (visual) y autoritativo, permite reanticipar y suavizar. **No implementa por sí solo reconciliación completa.**
- **Manejo de escenas de NGO:** el servidor carga la escena y los clientes la reciben; los `NetworkObject` colocados en la escena se spawnean al cargarla.
- **Connection approval:** el servidor decide si acepta una conexión, puede crear el player object y rechazar con un motivo.
- **Serialización:** los tipos de `NetworkVariable` y los parámetros de RPC deben ser serializables; se evitan tipos complejos innecesarios.

**Aplicación al proyecto:** `PlayerNetwork`, `FlagNetwork`, `MatchManager` y `LobbyManager` son `NetworkBehaviour`. El movimiento usa `AnticipatedNetworkTransform`; la bandera usa `NetworkTransform` común. Los RPCs se usan para input, equipo, ready, inicio, stun, efectos y retorno al menú. Las `NetworkVariable` se reservan para estado que todos necesitan y que el servidor debe poseer.

### 1.3. Unidad 3 — Infraestructura de red, lobby y relay

La Unidad 3 cubre la infraestructura que está por fuera del gameplay:

- **Relay server:** reenvía paquetes entre clientes sin procesar la lógica. Evita NAT, firewalls e IP dinámicas y centraliza el tráfico. El Host sigue siendo autoritativo; Relay solo transporta.
- **Lobby:** reúne jugadores, muestra el código de sala, permite ready y propiedades de jugador/sesión. En la API de sesiones, el lobby es el estado de la sesión.
- **Sessions API:** el SDK unificado `com.unity.services.multiplayer` crea/une sesiones, obtiene el código, asigna Relay y arranca NGO en el rol correspondiente.
- **Authentication:** la instancia se autentica (en este proyecto, anónimamente) y obtiene un `PlayerId` estable y tokens para usar los servicios.
- **Servidores dedicados, matchmaking y host migration:** se vieron en clase, pero no son necesarios para este enunciado. Se documentan como fuera de alcance.
- **Persistencia:** Cloud Save y datos de jugador son opcionales; no se usan.

**Aplicación al proyecto:** sesión privada de 4 jugadores, creada por el Host, con código para unirse. Relay se inicia explícitamente con `StartRelayNetworkAsync` antes de cargar el lobby. La autenticación es anónima y cada instancia usa un perfil distinto para poder probar cuatro jugadores en la misma máquina. No se usa la integración vieja de `Unity.Services.Lobbies` + `Unity.Services.Relay` por separado: la cátedra enseñó Sessions y el enunciado lo exige.

### 1.4. Unidad 4 — Testeo, profiling y simulación de red

La Unidad 4 aporta las herramientas de validación:

- **Profiling y optimización:** medir CPU, GC, ancho de banda y cantidad de mensajes; no optimizar a ciegas.
- **Network Simulator:** simula latencia, jitter y pérdida de paquetes para probar anticipación, reconciliación e interpolación.
- **Multiplayer Play Mode / instancias múltiples:** permite probar varios jugadores en el editor; para la entrega se combina con builds reales.
- **DOTS / Netcode for Entities:** se vieron como alternativa para muchos jugadores; no se usan porque el alcance es 4 jugadores y el foco de la materia es NGO.
- **Evidencia:** capturas del Profiler y del Network Profiler para la defensa.

**Aplicación al proyecto:** matriz de pruebas con cuatro instancias, latencia simulada de 100 ms y 5 % de pérdida, y una prueba de estrés con 200 ms y 10 %. Se guardan capturas y resultados en `registro-decisiones.md` y en la carpeta de evidencias.

### 1.5. Conceptos que la defensa debe poder explicar

| Concepto | Explicación breve para la defensa |
|---|---|
| Topología cliente-servidor con Host | Un jugador es servidor y cliente; los demás son clientes. No hay servidor dedicado. |
| Autoridad | El servidor decide el estado; el cliente pide y anticipa, pero no impone. |
| Relay | Servidor intermedio que reenvía paquetes y evita NAT/firewalls; no conoce la lógica. |
| Sesión | Objeto de UGS que contiene código, jugadores, propiedades y el estado de la red. |
| RPC | Llamada remota con propósito concreto; se valida en el servidor. |
| NetworkVariable | Estado replicado y persistente entre ticks; solo para estado justificado. |
| Anticipación | El cliente muestra el resultado esperado antes de que llegue la confirmación del servidor. |
| Reconciliación | El cliente compara el estado autoritativo con su historial, re-simula y corrige. |
| Interpolación | Los clientes suavizan el estado de los demás jugadores entre snapshots. |
| Tick rate | Frecuencia de simulación/red; 30 Hz es suficiente para este prototipo. |

---

## 2. Correspondencia entre lo visto en clase y cada requisito del examen

La tabla siguiente resume la relación entre el material y las decisiones. La tabla de trazabilidad completa, con una fila por requisito, está en la sección 13.

| Bloque del enunciado | Dónde se vio | Decisión aplicada |
|---|---|---|
| Unity 6000.3.17f1 y NGO | Clase 04 y Unidad 2 | Se usa la versión exacta del proyecto y NGO 2.14.0; no se usan Mirror, FishNet ni Photon. |
| Topología cliente-servidor con Host | Unidad 1 y Clase 04 | Host = servidor + cliente; clientes por Relay; sin servidor dedicado. |
| Dos equipos de dos | Clase 07 (ejemplo con equipos Azul/Rojo y spawns separados) y Unidad 1 | Equipos Azul/Rojo, máximo 2 por equipo, spawns separados y validación del servidor. |
| Captura de bandera | Unidad 1 (diseño de juego) y Clase 07 (equipos) | La variante concreta es diseño propio: bandera central, llevar a base propia, drop y retorno a los 15 s. |
| Disparo o stun | Clase 08 (latencia y predicción) y Unidad 1 | Stun hitscan de corto alcance, validado en el servidor; sin daño letal. |
| Temporizador, victoria, derrota y empate | Unidad 1 (diseño) | Temporizador autoritativo de 5 minutos, primero a 3 y empate si termina igualado. |
| Tres escenas y transiciones | Clase 04 y Clase 10 | `MainMenu`, `Lobby` y `Arena`; transiciones con `NetworkManager.SceneManager.LoadScene` una vez iniciada la sesión. |
| Unity Lobby, Relay y Sessions | Clases 09 y 10 y Unidad 3 | SDK unificado `com.unity.services.multiplayer`; sesión privada, código, Relay y arranque automático de NGO. |
| RPCs y NetworkVariables | Clases 05 y 06 y Unidad 2 | RPCs para intención/acciones; NetworkVariables solo para estado autoritativo justificado. |
| AnticipatedNetworkTransform, anticipación y reconciliación | Clase 08 y Unidad 2 | Anticipación con el componente; reconciliación propia con buffer de inputs y `OnReanticipate`. |
| Pruebas con cuatro instancias y profiling | Clases 12 y 13 y Unidad 4 | Build + editor con perfiles de autenticación, Network Simulator y Network Profiler. |
| Calidad y defensa | Enunciado y Clase 13 | Carpetas/namespaces separados, identificadores en inglés, `registro-decisiones.md` y guion de 10 minutos. |

**Nota de honestidad intelectual:** la mecánica exacta de “captura de bandera” con estas reglas no aparece como ejemplo textual en el material; se respalda en los conceptos de diseño de la Unidad 1 y en el ejemplo de equipos de la Clase 07, y se valida con pruebas propias. No se atribuye al profesor una implementación que no está en el material.

---

## 3. Arquitectura general del juego

### 3.1. Vista de alto nivel

```text
┌──────────────────────────── Unity Cloud / UGS ────────────────────────────┐
│  Authentication (anónima)      Sessions (Lobby)      Relay (transporte)   │
└───────────────▲──────────────────────▲──────────────────────▲─────────────┘
                │                      │                      │
        ┌───────┴────────┐     ┌───────┴────────┐     ┌───────┴────────┐
        │ Host           │     │ Cliente 2      │     │ Cliente 3/4    │
        │ Servidor +     │◄───►│ Cliente        │     │ Cliente        │
        │ cliente local  │Relay│                │     │                │
        └───────┬────────┘     └───────┬────────┘     └───────┬────────┘
                │                      │                      │
        ┌───────┴──────────────────────┴──────────────────────┴────────┐
        │ NGO: NetworkObjects, RPCs, NetworkVariables, escenas         │
        │ Gameplay autoritativo en el servidor                         │
        └──────────────────────────────────────────────────────────────┘
```

### 3.2. Capas y dependencias

| Capa | Responsabilidad | Ejemplos |
|---|---|---|
| Infraestructura | Autenticación, sesión, Relay, ciclo de vida UGS | `UgsAuthService`, `SessionService`, `SessionPlayerData` |
| Red | `NetworkManager`, aprobación de conexión, escenas, prefabs | `NetworkRoot`, `ConnectionApprovalService`, `NetworkSceneLoader` |
| Lobby | Sala, equipos, ready, validación de inicio | `LobbyManager`, `LobbyController`, `LobbyPlayerSlotUI` |
| Gameplay | Reglas de partida, equipos, bandera, puntaje, ronda | `MatchManager`, `FlagNetwork`, `FlagController`, `CaptureZone` |
| Personaje | Movimiento, cámara, input, stun, anticipación/reconciliación | `PlayerNetwork`, `PlayerMotor`, `PlayerInputReader`, `PlayerReconciliation` |
| UI | Menú, lobby, HUD, resultado; solo presenta y llama peticiones | `MainMenuUI`, `LobbyUI`, `HudUI`, `ResultUI` |
| Debug | Diagnóstico y evidencia | `NetworkDebugHud`, logs, capturas |

Las dependencias van en una sola dirección: **UI → Gameplay/Red → Infraestructura**. La infraestructura no conoce UI ni reglas de gameplay. El gameplay no conoce detalles de UGS. La UI no escribe estado de red; solo lee `NetworkVariable` y llama RPCs.

### 3.3. Objetos persistentes y objetos por escena

**Persistentes (`DontDestroyOnLoad`):**

- `NetworkRoot`: `NetworkManager`, `UnityTransport`, `ConnectionApprovalService`, `SessionService`, `UgsAuthService`.
- `PlayerObject` de cada jugador: se spawnea al conectar y sobrevive a los cambios de escena (`DestroyWithScene = false`). En el lobby funciona como ficha de jugador; en la arena se activa como personaje.

**Por escena:**

- `LobbyManager` (in-scene `NetworkObject`): valida el inicio y carga la arena.
- `MatchManager` (in-scene `NetworkObject`): ronda, puntaje, resultado y retorno.
- `FlagNetwork` (in-scene `NetworkObject`): estado y posición de la bandera.
- `CaptureZone`, `SpawnPoint`, geometría y UI: no necesitan ser `NetworkObject`; el servidor los usa para triggers y posiciones.

**Ventaja:** el jugador no se destruye al cambiar de escena, así que conserva equipo, nombre y estado. Las reglas de cada escena viven en componentes in-scene que NGO spawnea al cargarla.

### 3.4. Flujo de una partida

```text
[Arranque de la app]
        │ carga local de MainMenu
        ▼
MainMenu ── Host: crear sesión + Relay + cargar Lobby (NGO) ──► Lobby
   │                                                              │
   └── Cliente: unirse por código (NGO sincroniza la escena) ─────┘
                                                                  │
                                              todos ready y 2/2   │
                                                                  ▼
                                                               Arena
                                                                  │
                                                   victoria/derrota/empate
                                                                  ▼
                                                   Resultado ── Host: volver
                                                                  │
                                                     NGO carga MainMenu
                                                                  ▼
                                                   limpieza de sesión y red
```

### 3.5. Principios de arquitectura

1. **Una sola fuente de verdad:** el servidor posee el estado de gameplay. Las `NetworkVariable` de gameplay son server-write.
2. **El cliente pide, no impone:** input, equipo, ready, stun y retorno se envían por RPC y se validan.
3. **Transiciones idempotentes:** cargar una escena o cerrar una sesión dos veces no debe romper el estado; se usan flags y eventos.
4. **Separación presentación/lógica:** la UI lee estado y llama peticiones; no contiene reglas de red.
5. **Nada de estado duplicado innecesario:** si un dato se puede derivar del servidor, no se replica dos veces.
6. **Depuración temprana:** cada etapa se prueba con dos instancias antes de sumar la tercera y la cuarta.

---

## 4. Organización de las tres escenas y flujo entre ellas

### 4.1. Escenas

| Índice | Escena | Tipo | Responsabilidad |
|---|---|---|---|
| 0 | `MainMenu` | Local al arrancar; red activa después de crear sesión | Nombre, crear sesión, unirse por código, estado de autenticación, salir. |
| 1 | `Lobby` | Red (NGO) | Código de sala, cuatro slots, elección de equipo, ready, inicio (solo Host), salir. |
| 2 | `Arena` | Red (NGO) | Arena, bases, bandera, spawns, HUD, stun, ronda, resultado y retorno. |

`Assets/Scenes/SampleScene.unity` se conserva sin modificar; las tres escenas nuevas se agregan aparte.

### 4.2. MainMenu

- `GameBootstrapper`: garantiza que exista `NetworkRoot` una sola vez; inicializa UGS y autentica.
- `MainMenuUI`: nombre de jugador, botón **Crear sala**, campo de código y botón **Unirse**, estado de conexión, botón **Salir**.
- Cámara y fondo simple. No hay gameplay.
- Al crear sala, el Host no comparte el código hasta que el lobby esté cargado y la sesión desbloqueada.

### 4.3. Lobby

- `LobbyManager` (servidor): valida que haya 4 jugadores, que los equipos estén balanceados y que todos estén ready; auto-completa cupos; bloquea la sesión y carga `Arena`.
- `LobbyController` (cliente/servidor): pinta los cuatro slots, el código, el estado de ready y los botones de equipo.
- Cada `PlayerNetwork` tiene `Team` y `IsReady` como `NetworkVariable` server-write. La elección se envía por RPC.
- El botón **Iniciar** solo está habilitado en el Host y solo si se cumplen las condiciones; el servidor vuelve a validar.
- El botón **Salir** del lobby: el Host cancela y vuelve al menú; un cliente se sale de la sesión y vuelve al menú local.

### 4.4. Arena

- Geometría graybox: base Azul a un lado, base Roja al otro, bandera al centro, coberturas simples.
- `MatchManager`: countdown, temporizador, puntaje, resultado, spawn de jugadores, fin de partida y retorno.
- `FlagNetwork`: estado de la bandera, portador, drop, retorno y captura.
- `CaptureZone`: trigger de la base propia; solo el servidor evalúa la captura.
- `SpawnPoint`: posiciones por equipo; el servidor elige una por jugador.
- `HudUI`: tiempo, puntaje, equipo local, estado de la bandera, cooldown del stun y aviso de stun.
- `ResultUI`: ganador/empate, puntaje final y botón de retorno (Host) o mensaje de espera (clientes).

### 4.5. Transiciones

| Desde | Hacia | Quién la dispara | API | Condición | Manejo de error |
|---|---|---|---|---|---|
| Arranque | `MainMenu` | Unity | Carga local inicial | Siempre | Si falla, error de build. |
| `MainMenu` | `Lobby` | Host | `NetworkManager.SceneManager.LoadScene("Lobby", Single)` | Sesión creada, Relay iniciado y `Network.State` listo | Si falla, se cancela la sesión y se vuelve al menú. |
| `Lobby` | `Arena` | Host | `NetworkManager.SceneManager.LoadScene("Arena", Single)` | 4 jugadores, 2/2 equipos, todos ready | Se muestra el motivo; no se carga. |
| `Arena` | `MainMenu` | Host | `NetworkManager.SceneManager.LoadScene("MainMenu", Single)` | Partida terminada | Si un cliente no carga, se lo espera hasta el timeout y se continúa. |
| Cualquiera | `MainMenu` | Cliente (fallback) | Carga local en el callback de desconexión | El cliente se quedó sin red | Se limpia la sesión y se muestra el motivo. |

**Regla:** una vez que la sesión está activa, el servidor es el único que llama a `LoadScene`. Los clientes nunca llaman a `SceneManager.LoadScene` para avanzar en el flujo; reaccionan al evento de NGO. La única excepción es el fallback local cuando el cliente ya fue desconectado y no puede recibir la escena.

### 4.6. Por qué se usa el manejo de escenas de NGO

`SceneManager.LoadScene` en cada cliente carga la escena localmente, pero no sincroniza el momento, no spawnea los `NetworkObject` de la escena de forma coordinada y puede dejar clientes en escenas distintas. `NetworkSceneManager` de NGO:

- envía el evento de carga a todos los clientes,
- carga la escena en el servidor y en los clientes,
- spawnea los `NetworkObject` in-scene,
- notifica `OnLoadEventCompleted` con los clientes que terminaron y los que hicieron timeout.

Eso es lo que permite que el lobby y la arena sean escenas de red y que el retorno al menú sea ordenado.

**Matiz importante:** la primera carga de `MainMenu` es local porque todavía no hay red. A partir de la creación/unión a la sesión, todas las transiciones usan NGO. El Host inicia Relay y carga `Lobby` antes de compartir el código, así que ningún cliente que se une ve el menú: NGO lo sincroniza directamente al lobby.

### 4.7. Secuencia de retorno al menú

1. El servidor marca `MatchPhase = Finished` y muestra el resultado.
2. El Host presiona **Volver al menú**; `ResultUI` valida que la partida terminó y que quien llama es el Host.
3. El servidor carga `MainMenu` con `NetworkSceneLoader.LoadSceneAsync` (NGO) y espera la finalización de la carga.
4. Los clientes reciben la escena y cargan `MainMenu`.
5. Cuando la carga terminó, el Host elimina la sesión (`SessionService.LeaveAsync`), lo que detiene Relay y NGO.
6. Los clientes que siguieron la escena limpian su sesión y quedan en `MainMenu`; si la sesión se cierra sin un retorno intencional, `SessionLifetimeWatcher` muestra el mensaje de desconexión.
7. El Host puede crear una sala nueva; `NetworkRoot` sigue vivo y `NetworkManager` se reinicia.

### 4.8. Nombres y build settings

- Nombres de escena en una clase `SceneNames` (constantes) para evitar strings sueltos.
- Build order: `MainMenu` = 0, `Lobby` = 1, `Arena` = 2.
- `NetworkManager` con `Enable Scene Management` activo.
- Las escenas deben estar en el build; si falta una, `LoadScene` falla en el cliente.

---

## 5. Arquitectura de los sistemas multijugador

### 5.1. Autenticación

**Objetivo:** que cada instancia tenga un `PlayerId` estable y tokens válidos para Sessions/Lobby/Relay.

Flujo:

1. `UnityServices.InitializeAsync()` una sola vez, con guarda de estado.
2. Si el perfil actual no es el deseado, cerrar sesión y llamar a `AuthenticationService.Instance.SwitchProfile(profileName)`. El nombre solo admite alfanuméricos, `-`, `_` y hasta 30 caracteres.
3. `AuthenticationService.Instance.SignInAnonymouslyAsync()`.
4. Guardar `AuthenticationService.Instance.PlayerId` como identidad de la instancia.

**Perfiles para cuatro instancias:** en la misma máquina, `PlayerPrefs` y la sesión de Authentication se comparten si no se cambia el perfil. Por eso cada build usa un perfil distinto mediante un argumento `-profile host`, `-profile p2`, etc. El editor usa un perfil `editor` configurado en el inspector. `SwitchProfile` solo se puede llamar sin sesión iniciada; si ya hay una sesión, se cierra primero.

**Errores:** si no hay red o el servicio no está habilitado, se muestra un mensaje claro y no se permite crear/unir. No se reintenta en loop infinito; se ofrece **Reintentar**.

### 5.2. Sesiones, Lobby y Relay

**Creación de sesión (Host):**

1. Autenticar.
2. Crear `SessionOptions` con `Name` (por ejemplo, `Sala de <nombre>`), `MaxPlayers = 4`, `IsPrivate = true`, `IsLocked = true` (todavía no se comparte el código) y `SessionProperties` iniciales. Cada valor es un `SessionProperty`, no un string suelto: `new SessionProperty("Lobby", VisibilityPropertyOptions.Member)`, `new SessionProperty(hostName, VisibilityPropertyOptions.Member)`, `new SessionProperty(buildVersion, VisibilityPropertyOptions.Member)`.
3. `MultiplayerService.Instance.CreateSessionAsync(options)` devuelve un `IHostSession`.
4. `hostSession.Network.StartRelayNetworkAsync(RelayNetworkOptions.Default)` inicia Relay y NGO en modo Host. Se espera a que termine y a que el estado de red esté iniciado. **No se combina con `SessionOptions.WithRelayNetwork()`**, porque esa extensión inicia Relay automáticamente al crear la sesión y llamar después a `StartRelayNetworkAsync` sería un doble arranque. Se usa el flujo explícito de la Clase 10; `WithRelayNetwork()` queda documentado como alternativa, no como complemento.
5. El Host carga `Lobby` con `NetworkManager.SceneManager.LoadScene`.
6. Cuando la escena terminó de cargar en el Host, se desbloquea la sesión (`hostSession.IsLocked = false`), se guardan las propiedades y recién ahí se muestra el código (`session.Code`) para compartir.

**Unión (Cliente):**

1. Autenticar.
2. Cargar `NetworkManager.NetworkConfig.ConnectionData` con la identidad (player ID, nombre y versión de build).
3. `MultiplayerService.Instance.JoinSessionByCodeAsync(code)` devuelve un `ISession`; el SDK inicia NGO como cliente y lo sincroniza con la escena actual del Host.
4. Si la sala está llena, bloqueada o la versión no coincide, se muestra el error y se queda en el menú.

**Propiedades de sesión:** se usan para metadatos que el lobby necesita antes o fuera del gameplay: `gameState` (`Lobby`, `Starting`, `InGame`, `PostMatch`), `hostName`, `buildVersion`. El estado fino de jugadores (equipo, ready) vive en `NetworkVariable` de NGO, porque el lobby ya es una escena de red y necesitamos validación del servidor.

**Eventos:** `Changed`, `PlayerJoined`, `PlayerHasLeft`, `PlayerLeaving`, `SessionHostChanged`, `Deleted` y `RemovedFromSession`. Se usan para actualizar la UI, detectar la salida del Host y limpiar la sesión. No se implementa host migration; si el Host se va, la partida termina y los clientes vuelven al menú.

**Por qué no se usa la API vieja:** la Unidad 3 describe `Unity.Services.Lobbies` y `Unity.Services.Relay` por separado, pero la Clase 09 muestra el SDK unificado y la Clase 10 continúa con Sessions. El enunciado pide explícitamente Sessions. Usar la API vieja duplicaría la integración y contradiría la cátedra.

### 5.3. Lobby y asignación de equipos

- Cuatro slots. Cada `PlayerNetwork` tiene `Team` (`None`, `Blue`, `Red`) y `IsReady`.
- El jugador local elige equipo con un botón; el cliente llama a `RequestTeamRpc(team)`.
- El servidor valida: fase de lobby, equipo válido, que no haya ya dos jugadores en ese equipo. Si el equipo está lleno, rechaza y devuelve el motivo.
- `SetReadyRpc(bool)` solo permite cambiar el ready en fase de lobby.
- El Host puede iniciar cuando hay exactamente 4 jugadores, todos ready y los equipos están 2/2. Si hay jugadores en `None`, el servidor los asigna al equipo con lugar; si hay un desbalance, mueve al último jugador que entró del equipo con exceso. Esto implementa la decisión de “elección con auto-balance”.
- Al iniciar: `gameState = "InGame"`, `IsLocked = true`, guardar propiedades, cargar `Arena`.

### 5.4. Bootstrap de NGO y aprobación de conexión

- `NetworkRoot` es un prefab persistente que se instancia una sola vez desde `GameBootstrapper` si no existe.
- Contiene `NetworkManager`, `UnityTransport`, `ConnectionApprovalService`, `SessionService` y `UgsAuthService`.
- `ConnectionApproval = true`; el callback se asigna antes de crear/unir la sesión.
- El cliente envía en `ConnectionData` un payload serializable con `PlayerId`, `DisplayName` y `BuildVersion`.
- El servidor valida: payload válido, build compatible, sala no llena, partida no iniciada, `PlayerId` no duplicado. Si algo falla, rechaza con un motivo legible.
- Si aprueba, crea el player object con el prefab por defecto. El `PlayerNetwork` del servidor completa el nombre y el equipo inicial (`None`).
- El Host no pasa por el callback de un cliente remoto: su player object se crea al iniciar el Host y se inicializa con su identidad local.

**Configuración de red:** `TickRate = 30`, `EnableSceneManagement = true`, `ConnectionApproval = true`, `PlayerPrefab = Player.prefab`. `UnityTransport` no lleva IP ni puerto fijos: Sessions/Relay configura el endpoint.

### 5.5. Máquina de estados del flujo

| Estado | Quién | Entra desde | Acción principal | Sale a |
|---|---|---|---|---|
| `Boot` | Todas | Arranque | Inicializar UGS, autenticar | `MainMenu` |
| `MainMenu` | Todas | Boot / retorno | Mostrar crear/unir | `CreatingSession` o `JoiningSession` |
| `CreatingSession` | Host | MainMenu | Crear sesión, iniciar Relay, cargar Lobby | `HostLobby` |
| `JoiningSession` | Cliente | MainMenu | Unirse por código, esperar escena | `ClientLobby` |
| `HostLobby` | Host | CreatingSession | Mostrar código, esperar jugadores | `StartingMatch` |
| `ClientLobby` | Cliente | JoiningSession | Mostrar slots, elegir equipo/ready | `InMatch` |
| `StartingMatch` | Host | HostLobby | Validar, bloquear sesión, cargar Arena | `InMatch` |
| `InMatch` | Todas | Lobby | Countdown, ronda, stun, bandera | `PostMatch` |
| `PostMatch` | Todas | InMatch | Mostrar resultado | `Returning` |
| `Returning` | Host | PostMatch | Cargar MainMenu, limpiar sesión | `MainMenu` |
| `Error` | Todas | Cualquiera | Mostrar motivo, limpiar | `MainMenu` |

### 5.6. Desconexiones y limpieza

**Cliente se desconecta en lobby:** el servidor lo elimina de la lista; su `PlayerNetwork` se despawna; si era el Host, la sesión termina y los clientes vuelven al menú.

**Cliente se desconecta en partida:** el servidor despawna su jugador; si llevaba la bandera, la bandera se suelta; si un equipo queda sin jugadores, gana el otro por abandono; si se cae el Host, la sesión se termina y no hay migración.

**Host vuelve al menú:** se espera a que los clientes carguen `MainMenu`; luego `hostSession.Network.StopNetworkAsync()` y `hostSession.DeleteAsync()` (o `LeaveAsync` como fallback). Los clientes limpian su `ISession` en el callback de desconexión.

**Idempotencia:** `SessionService` tiene un flag `_isCleaningUp` para no ejecutar dos veces la misma limpieza. Todos los callbacks de desconexión comprueban si la sesión ya fue limpiada.

### 5.7. Configuración manual exacta en Unity y en Unity Cloud

Esta sección es la lista de pasos que hay que ejecutar a mano. Se hará después de la aprobación del documento, antes de la Etapa 2.

#### 5.7.1. Unity Cloud Dashboard

1. Entrar a `https://cloud.unity.com` con la cuenta dueña de la organización `lorenzog4m3r`.
2. Seleccionar el proyecto **Final Multijugador** (`75d31f9f-ffea-4b8a-a43b-37bd7a9d10d0`).
3. Habilitar **Authentication** y permitir **anonymous sign-in**. Sin esto, `SignInAnonymouslyAsync` falla.
4. Habilitar **Relay** en la sección de Multiplayer. Verificar que la organización tenga cuota disponible.
5. Habilitar **Lobby** en la sección de Multiplayer. Sessions lo usa para el estado de la sala.
6. Confirmar el entorno de trabajo: usar **Development** para el proyecto de la materia. El editor y los builds deben apuntar al mismo proyecto UGS.
7. Si el dashboard muestra “services not enabled” o un error de permisos, verificar que el usuario sea Owner o Manager del proyecto. El usuario confirmó que tiene acceso.

#### 5.7.2. Paquetes

Instalar desde `Window > Package Manager > Unity Registry`:

- `Netcode for GameObjects` **2.14.0**.
- `Multiplayer Services` **2.5.1**.
- `Multiplayer Tools` **2.2.12** (Network Simulator y Network Profiler; recomendado para la Etapa 7).
- `Authentication` **3.9.1** si no queda instalado como dependencia.
- Opcional: `Multiplayer Play Mode` para probar varios jugadores virtuales en el editor.

No instalar los paquetes viejos de Lobby y Relay por separado. El SDK unificado es el que se usa.

#### 5.7.3. Project Settings

1. `Edit > Project Settings > Services`: verificar que el proyecto esté vinculado a **Final Multijugador** y que coincidan el Project ID y la organización.
2. `Edit > Project Settings > Player`: definir Company Name y Product Name. Product Name se usa en la ventana y en la ruta de `PlayerPrefs`; los perfiles de Authentication evitan colisiones.
3. `Edit > Project Settings > Player > Other Settings`: `Active Input Handling` = **Input System Package (New)**. Ya está configurado en el proyecto.
4. `Edit > Project Settings > Tags and Layers`: agregar las capas `Player`, `Ground`, `Flag` y `StunHit`; verificar el tag incorporado `Player` y agregar el tag `Flag`.
5. `Edit > Project Settings > Time`: dejar `Fixed Timestep` en 0.02 (50 Hz). La simulación de red del personaje usa un tick propio de 30 Hz; no se cambia el fixed timestep global.
6. `Edit > Project Settings > Physics`: no hace falta cambiar nada; el raycast de stun usa `QueryTriggerInteraction.Ignore`.

#### 5.7.4. Escenas y build

1. Crear `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/Lobby.unity` y `Assets/Scenes/Arena.unity`.
2. Conservar `Assets/Scenes/SampleScene.unity` sin modificar.
3. Abrir `File > Build Profiles` (Unity 6) o `File > Build Settings`.
4. Agregar las escenas en este orden: `MainMenu` (0), `Lobby` (1), `Arena` (2).
5. Verificar que `MainMenu` sea la primera escena.
6. Target: `Standalone Windows 64-bit`. Construir en `Builds/Captura2v2/` (o en la carpeta que se elija; la usada en las pruebas es `Builds/Captura2v2/`).

#### 5.7.5. Prefab `NetworkRoot`

Crear `Assets/Prefabs/Network/NetworkRoot.prefab` con:

- `NetworkManager` (NGO).
- `UnityTransport` (NGO).
- `LobbyManager` (estado de red del lobby).
- `ConnectionApprovalService`.
- `SessionService`.
- `UgsAuthService`.

Configuración del `NetworkManager`:

| Campo | Valor |
|---|---|
| Player Prefab | `Player.prefab` |
| Network Prefabs | `Player.prefab` (la bandera es in-scene, no necesita prefab) |
| Connection Approval | `true` |
| Enable Scene Management | `true` |
| Tick Rate | `30` |
| Network Transport | `UnityTransport` |
| Client Connection Buffer Timeout | `10` |
| Load Scene Time Out | `120` |

`UnityTransport` queda con el protocolo por defecto; Sessions/Relay le pasa la dirección y el allocation. No se hardcodea IP ni puerto.

El `NetworkRoot` se marca `DontDestroyOnLoad` en `Awake`. `GameBootstrapper` lo instancia solo si no existe.

#### 5.7.6. Prefab `Player`

Crear `Assets/Prefabs/Player/Player.prefab` con:

- `NetworkObject`.
- `AnticipatedNetworkTransform` (`StaleDataHandling = Reanticipate`, `Interpolate = false`, `InLocalSpace = false`, sincronizar posición y rotación; escala no). `Interpolate` queda en `false` porque el componente lo sobrescribe con la bandera del estado recibido y porque el suavizado se hace explícitamente en `OnReanticipate` (ver 7.5).
- `CharacterController` (altura 1.8, radio 0.35, centro 0, 0.9, 0).
- `PlayerNetwork`.
- `PlayerMotor`.
- `PlayerInputReader` (con `PlayerInput` y `PlayerControls.inputactions`).
- `PlayerCamera`.
- `PlayerStun`.
- `StunWeapon`.
- `PlayerPresentation` (visual y materiales por equipo).
- `FlagAnchor` (transform vacío sobre la cabeza, por ejemplo 0, 1.9, 0.3).
- `AudioSource` para efectos simples.

El `NetworkObject` se registra en la lista de `NetworkPrefabs` del `NetworkManager`. El visual es un hijo; el `CharacterController` va en la raíz. El visual se desactiva en el lobby y se activa en la arena.

#### 5.7.7. Objetos in-scene

**Lobby:**

- `LobbyManager` vive en el prefab `NetworkRoot` (persistente) y administra el estado de red de la sala; no se duplica en la escena.
- Canvas con cuatro slots, código, botones de equipo, toggle de ready, botón de inicio (Host) y botón de salir.
- `EventSystem` con `InputSystemUIInputModule` (no `StandaloneInputModule`).

**Arena:**

- `MatchManager` con `NetworkObject`; administra countdown, ronda, puntaje, fase y resultado.
- `FlagNetwork` con `NetworkObject`, `NetworkTransform` y `FlagVisual`. No usa trigger ni collider para el pickup: la proximidad se evalúa en el servidor. La bandera es in-scene y no se parenta al portador.
- Dos `CaptureZone` con `TeamId` y radio de 3 m; son una comprobación de distancia sin física.
- `SpawnPoint` por equipo (dos por lado).
- Geometría, luces, cámara de HUD, Canvas con `ArenaHUD` (marcador, timer, banner), `ResultUI` y `EventSystem`.

#### 5.7.8. Input System y UI

1. Crear `Assets/Input/PlayerControls.inputactions` con el mapa `Gameplay`.
2. Acciones: `Move` (Vector2), `Look` (Vector2), `Jump` (Button), `Fire` (Button), `Pause` (Button).
3. En todos los `EventSystem` de UI, usar `InputSystemUIInputModule`.
4. El `PlayerInput` se habilita solo para el jugador local y solo en la arena; en el lobby la UI usa el EventSystem.

#### 5.7.9. Builds y perfiles para cuatro instancias

1. **Build Release (entregable):** `File > Build Settings` (en Unity 6 también `File > Build Profiles`), plataforma `Windows x64`, las tres escenas habilitadas en orden (`MainMenu`, `Lobby`, `Arena`) y `Development Build` desmarcado. Compilar en `Builds/Captura2v2/`.
2. **Build Development (solo para medir):** repetir la compilación marcando `Development Build` y salida en `Builds/Captura2v2Dev/`. Es un build auxiliar: el entregable sigue siendo el Release.
3. **Host en el Editor:** abrir `Assets/Scenes/MainMenu.unity` y presionar `Play`. `GameBootstrapper.ResolveProfile` usa el perfil `editor` automáticamente; no hace falta pasar `-ugsProfile`.
4. **Tres clientes build:** crear tres accesos directos al `.exe` Release con argumentos distintos:
   - `-ugsProfile v1 -screen-width 1296 -screen-height 759 -screen-fullscreen 0`
   - `-ugsProfile v2 -screen-width 1296 -screen-height 759 -screen-fullscreen 0`
   - `-ugsProfile v3 -screen-width 1296 -screen-height 759 -screen-fullscreen 0`
5. Orden de la prueba: el Host crea la sala, anota el código, y recién después los tres clientes se unen con ese código.
6. Verificar que cada instancia tenga un `PlayerId` distinto; si no, revisar que `SwitchProfile` se llame antes de `SignInAnonymouslyAsync` y que no haya una sesión previa.
7. Ejecutar las ventanas en modo ventana, no fullscreen, para poder alternar el foco. Solo la ventana enfocada recibe input.
8. Alternativa: `Multiplayer Play Mode` para jugadores virtuales en el editor; se usa como complemento, no como reemplazo de la prueba con builds.

#### 5.7.10. Network Simulator y profiling

1. Instalar `Multiplayer Tools`.
2. Abrir `Window > Multiplayer > Multiplayer Tools`.
3. Para simular red adversa, usar `Network Simulator > Add to Scene` (agrega el componente a la escena) y configurar latencia/jitter/pérdida. Afecta a los paquetes salientes de esa instancia: en el Host se retrasa lo que ven los clientes; en un cliente se retrasa lo que ese cliente envía. Para el ida y vuelta, ponerlo en ambos extremos. Elegir el preset antes de conectar: cambiarlo en caliente altera el retardo de los paquetes ya en vuelo (puede reordenarlos y, si sube la pérdida, descartarlos) y el canal confiable espera retransmisiones; por eso se siente una pausa de pocos segundos.
4. Presets de prueba: 100 ms de latencia, 20 ms de jitter, 5 % de pérdida; luego 200 ms, 50 ms, 10 %.
5. Para medir ancho de banda, abrir `Window > Analysis > Profiler`, habilitar los módulos `NGO Messages` y `NGO Objects` desde el selector de módulos y capturar 30 segundos de partida con los cuatro jugadores moviéndose.
6. Para CPU y GC, usar el mismo `Profiler` (`GC Allocated In Frame`, `Main Thread`) en el Editor o en el build Development; guardar la captura y el `.data`.

### 5.8. APIs verificadas contra la documentación oficial

| API | Firma / uso | Versión | Fuente |
|---|---|---|---|
| Crear sesión | `MultiplayerService.Instance.CreateSessionAsync(SessionOptions)` → `Task<IHostSession>` | Multiplayer Services 2.5.1 | Docs `IMultiplayerService` |
| Unirse por código | `MultiplayerService.Instance.JoinSessionByCodeAsync(string)` → `Task<ISession>` | 2.5.1 | Docs `IMultiplayerService` |
| Opciones de sesión | `Name`, `MaxPlayers`, `IsPrivate`, `IsLocked`, `SessionProperties` | 2.5.1 | Docs `SessionOptions` |
| Red Relay | `IHostSessionNetwork.StartRelayNetworkAsync(RelayNetworkOptions)` tras crear la sesión (flujo Clase 10). Alternativa: `SessionOptions.WithRelayNetwork()` inicia Relay automáticamente; no usar ambas. | 2.5.1 | Docs `SessionOptionsExtensions`, `IHostSessionNetwork` |
| Host handle | `session.AsHost()` → `IHostSession` | 2.5.1 | Docs `ISession` |
| Bloquear sesión | `IHostSession.IsLocked` | 2.5.1 | Docs `IHostSession` |
| Propiedades | `SetProperty`, `SetProperties`, `SavePropertiesAsync` | 2.5.1 | Docs `IHostSession` |
| Salir / borrar | `ISession.LeaveAsync()`, `IHostSession.DeleteAsync()` | 2.5.1 | Docs `ISession`, `IHostSession` |
| Escena NGO | `NetworkManager.Singleton.SceneManager.LoadScene(name, LoadSceneMode.Single)` | NGO 2.14.0 | Docs `NetworkSceneManager` |
| Fin de carga | `OnLoadEventCompleted(string, LoadSceneMode, List<ulong>, List<ulong>)` | NGO 2.14.0 | Docs `NetworkSceneManager` |
| Aprobación | `ConnectionApprovalCallback`, `ConnectionApprovalRequest.Payload`, `ConnectionApprovalResponse` | NGO 2.14.0 | Docs `NetworkManager` |
| Player object | `CreatePlayerObject`, `PlayerPrefabHash`, `Position`, `Rotation`, `Pending`, `Reason` | NGO 2.14.0 | Docs `ConnectionApprovalResponse` |
| NetworkVariable | Constructor `(T, ReadPermission, WritePermission)` | NGO 2.14.0 | Docs `NetworkVariable<T>` |
| RPC | `[Rpc(SendTo.Server)]`, `Delivery = RpcDelivery.Unreliable`, `RequireOwnership` | NGO 2.14.0 | Docs `RpcAttribute` |
| Anticipación | `AnticipateMove`, `AnticipateRotate`, `AnticipateState`, `Smooth`, `AnticipatedState`, `AuthoritativeState`, `PreviousAnticipatedState`, `ShouldReanticipate` | NGO 2.14.0 | Docs `AnticipatedNetworkTransform` |
| Reanticipación | `NetworkBehaviour.OnReanticipate(double lastRoundTripTime)` | NGO 2.14.0 | Docs `NetworkBehaviour` |
| Teleport | `NetworkTransform.Teleport(Vector3, Quaternion, Vector3)` | NGO 2.14.0 | Docs `NetworkTransform` |
| Perfiles | `AuthenticationService.Instance.SwitchProfile(string)` | Authentication 3.9.1 | Docs Authentication |

**Conclusión de la verificación:** todas las APIs críticas existen en las versiones que se van a instalar. Si al instalar aparece una diferencia menor, se ajusta contra la documentación del paquete instalado y se registra en `registro-decisiones.md`.

---

## 6. Responsabilidades del Host y de los clientes, y qué es autoritativo

### 6.1. Tabla de responsabilidades

| Sistema | Host / servidor | Cliente | Estado replicado | Autoridad |
|---|---|---|---|---|
| Identidad | Valida payload, crea player object | Envía player ID y nombre | `DisplayName`, `PlayerId` | Servidor |
| Equipos | Asigna, valida capacidad, auto-balancea | Pide equipo | `Team` | Servidor |
| Ready | Valida y guarda | Pide cambiar ready | `IsReady` | Servidor |
| Movimiento | Aplica input validado, corrige | Lee input, anticipa, envía | Transform + estado autoritativo | Servidor |
| Cámara | No se replica | Controla cámara local | Nada | Cliente (solo presentación) |
| Stun | Valida cooldown, rango, LOS, equipo; aplica | Envía disparo, muestra efecto | `IsStunned`, `StunEndServerTime` | Servidor |
| Bandera | Decide pickup, drop, retorno, captura | Pide interactuar, muestra estado | Estado, portador, posición | Servidor |
| Puntaje | Suma y valida | Lee | `BlueScore`, `RedScore` | Servidor |
| Temporizador | Calcula fin de ronda | Calcula restante para HUD | `RoundEndServerTime` | Servidor |
| Resultado | Decide ganador/empate | Muestra | `RoundResult`, `MatchPhase` | Servidor |
| Escenas | Carga con NGO | Sigue el evento de NGO | Escena activa | Servidor |
| Sesión | Crea, bloquea, elimina | Se une, sale | Propiedades de sesión | Host |

### 6.2. Reglas de autoridad

1. **Todas las `NetworkVariable` de gameplay son server-write.** No hay una `NetworkVariable` de equipo, bandera, puntaje o stun con escritura del cliente.
2. **El cliente solo envía intención:** input, equipo, ready, disparo y retorno. El servidor valida y aplica.
3. **El servidor no confía en posiciones ni tiempos del cliente.** El input se limita a un vector de magnitud máxima; el disparo se valida por origen cercano al jugador, dirección normalizada, rango y línea de visión.
4. **El servidor controla las transiciones de escena.** Un cliente no puede cargar `Arena` por su cuenta.
5. **El servidor controla la sesión.** El Host bloquea la sala al iniciar la partida y la elimina al volver al menú.
6. **La UI no es autoridad.** Un botón deshabilitado es una ayuda visual; el servidor vuelve a validar cada petición.

### 6.3. Checklist de validación de RPCs

Para cada RPC que llega al servidor:

- ¿El emisor es el dueño del `NetworkObject` o el Host, según corresponda?
- ¿La fase actual permite la acción (Lobby, Countdown, Playing, Finished)?
- ¿El payload tiene valores válidos (equipo existente, vector normalizado, tick en rango)?
- ¿La acción respeta cooldown, rango, capacidad de equipo o estado de la bandera?
- ¿El resultado se aplica una sola vez y se replica por el canal correcto?

Si alguna respuesta es “no”, el servidor ignora la petición y, si hace falta, devuelve un motivo al cliente.

### 6.4. Modelo de confianza y límites

El Host es jugador y servidor. Eso significa que el Host podría modificar el estado si tiene acceso al código o a la memoria; en un proyecto con servidor dedicado eso no pasaría. Para la materia se acepta este modelo porque el enunciado pide Host y no servidor dedicado. Lo importante es que **un cliente común no pueda cambiar estado ajeno**: eso se garantiza con permisos server-write y validación de RPCs.

**Limitaciones declaradas:** no hay anti-cheat fuerte, no hay host migration, no hay servidor dedicado y no hay rewind de lag compensation. Se explican en la defensa como decisiones de alcance.

---

## 7. Diseño de sincronización: qué se replica, con qué mecanismo y por qué

### 7.1. Matriz de replicación

| Estado | Mecanismo | Dirección | Frecuencia | Por qué |
|---|---|---|---|---|
| Posición/rotación del jugador | `AnticipatedNetworkTransform` | Servidor → todos; owner anticipa | Tick de red (30 Hz) | Movimiento fluido y corrección autoritativa. |
| Input del jugador | RPC no confiable con redundancia | Cliente → servidor | 30 Hz | Intención de movimiento; no se replica a otros. |
| Equipo | `NetworkVariable<TeamId>` | Servidor → todos | Al cambiar | Todos necesitan color, spawn y friendly fire. |
| Ready | `NetworkVariable<bool>` | Servidor → todos | Al cambiar | UI del lobby. |
| Nombre | `NetworkVariable<FixedString64Bytes>` | Servidor → todos | Al spawnear | UI de slots y HUD. |
| Stun | `NetworkVariable<bool>` + `NetworkVariable<double>` | Servidor → todos | Al cambiar | Input bloqueado, overlay y drop de bandera. |
| Cooldown de stun | `NetworkVariable<double>` | Servidor → todos | Al disparar | HUD del shooter; el servidor manda. |
| Estado de bandera | `NetworkVariable<FlagState>` | Servidor → todos | Al cambiar | Visual y HUD. |
| Portador | `NetworkVariable<ulong>` + `NetworkVariable<TeamId>` | Servidor → todos | Al cambiar | Saber quién la lleva y de qué equipo. |
| Posición de bandera | `NetworkTransform` | Servidor → todos | Tick de red | La bandera sigue al portador o queda en el piso. |
| Puntaje | `NetworkVariable<int>` x2 | Servidor → todos | Al capturar | HUD y resultado. |
| Fin de ronda | `NetworkVariable<double>` | Servidor → todos | Al iniciar ronda | Timer preciso sin enviar cada frame. |
| Fase | `NetworkVariable<MatchPhase>` | Servidor → todos | Al cambiar | Countdown, juego, resultado. |
| Resultado | `NetworkVariable<RoundResult>` | Servidor → todos | Al terminar | UI de victoria/derrota/empate. |
| Propiedades de sesión | Sessions API | Host → UGS → clientes | Al cambiar | Código, estado de sala, versión. |

### 7.2. Catálogo de RPCs

| RPC | Destino | Confiabilidad | Quién puede invocar | Propósito | Validación del servidor |
|---|---|---|---|---|---|
| `SubmitInputRpc` | Servidor | No confiable | Dueño | Enviar 3 samples de input | magnitud, tick, cantidad máxima, fase |
| `RequestTeamRpc` | Servidor | Confiable | Dueño | Elegir equipo | fase lobby, equipo válido, cupo |
| `SetReadyRpc` | Servidor | Confiable | Dueño | Cambiar ready | fase lobby |
| `RequestStartMatchRpc` | Servidor | Confiable | Host | Iniciar partida | 4 jugadores, 2/2, todos ready |
| `FireStunRpc` | Servidor | Confiable | Dueño | Disparar stun | fase, cooldown, origen, dirección, rango, LOS, equipo |
| `ShowHitMarkerRpc` | Dueño | Confiable | Servidor | Feedback de impacto | no aplica |
| `PlayStunEffectRpc` | Todos | Confiable | Servidor | VFX/SFX del stun | no aplica |
| `PlayFlagEventRpc` | Todos | Confiable | Servidor | VFX/SFX de bandera | no aplica |
| `PlayMatchEventRpc` | Todos | Confiable | Servidor | Countdown/victoria/derrota | no aplica |
| `RequestReturnToMenuRpc` | Servidor | Confiable | Host | Volver al menú | fase Finished |
| `NotifyStartRejectedRpc` | Dueño | Confiable | Servidor | Mostrar motivo | no aplica |

Los RPCs de efectos no cambian estado de gameplay; son solo presentación. Los RPCs de intención se validan siempre.

### 7.3. Catálogo de NetworkVariables y justificación

**`PlayerStun`:**

- `IsStunned` (`bool`, server-write, everyone-read): bloqueo de input, overlay y drop de bandera.
- `StunEndServerTime` (`double`, server-write, everyone-read): fin del stun en tiempo del servidor.
- El cooldown de 2,5 s vive solo en `StunWeapon` del servidor (`_nextShotServerTime`); no se replica porque el cliente no necesita conocerlo para predecir ni para mostrar el disparo.

**`PlayerNetwork`:**

- `Team` (`TeamId`, server-write, everyone-read): equipo del jugador. Justificado porque todos necesitan color, spawn y reglas de friendly fire.
- `IsReady` (`bool`, server-write, everyone-read): estado del lobby.
- `DisplayName` (`FixedString64Bytes`, server-write, everyone-read): nombre en slots y HUD.
- `LastProcessedTick` (`int`, server-write, owner-read): último tick de input aplicado por el servidor; lo usa la reconciliación del dueño. Justificado porque es el acuse que permite descartar inputs ya procesados sin enviar un RPC extra por cada tick.
- `ArenaReady` (`bool`, server-write, everyone-read): el servidor ya teleportó al jugador a la arena; el dueño no simula gravedad antes de eso.

**`FlagNetwork`:**

- `State` (`FlagState`, server-write, everyone-read): `AtCenter`, `Carried`, `Dropped`, `Returning`.
- `CarrierClientId` (`ulong`, server-write, everyone-read): quién la lleva; `ulong.MaxValue` significa nadie.
- `CarrierTeam` (`TeamId`, server-write, everyone-read): equipo del portador.
- `ReturnAtServerTime` (`double`, server-write, everyone-read): instante de retorno de una bandera suelta; el HUD calcula el restante con el reloj sincronizado.

**`MatchManager`:**

- `BlueCaptures`, `RedCaptures` (`int`, server-write, everyone-read): capturas de cada equipo (E5).
- En E6 se agregan `Phase`, `RoundEndServerTime` y `Result`. No se replica nada que el cliente pueda calcular localmente sin ambigüedad.

**No se replica:** cámara, yaw local, estado de UI, cooldown visual predicho, efectos transitorios (van por RPC), posiciones de spawn (el servidor las aplica con `Teleport`).

**Por qué no se usa `NetworkVariable` para el transform:** el transform cambia cada tick; usar `NetworkVariable` sería más caro y perdería la interpolación/anticipación. Para eso están `NetworkTransform` y `AnticipatedNetworkTransform`.

### 7.4. Anticipación del lado del cliente

**Qué se anticipa:** solo el movimiento del jugador local. No se anticipan la bandera, el puntaje, el stun ni el resultado; esos son autoritativos y se muestran cuando el servidor confirma.

**Cómo funciona:**

1. El `PlayerInputReader` del dueño muestrea `Move`, `Look`, `Jump` y `Fire`.
2. En cada tick local de 30 Hz, el `PlayerMotor` calcula el desplazamiento con la misma función que usa el servidor y aplica el movimiento localmente.
3. El resultado se registra en el `AnticipatedNetworkTransform` con `AnticipateState` (posición, rotación, escala).
4. El input se guarda en un buffer local con su tiempo y su tick.
5. El cliente envía los últimos 3 samples al servidor por `SubmitInputRpc` no confiable. La redundancia reduce el impacto de la pérdida de paquetes.

**`AnticipatedNetworkTransform` configurado con `StaleDataHandling.Reanticipate`:** cuando llega un estado autoritativo, el componente reemplaza el estado anticipado y llama a `OnReanticipate`. `ShouldReanticipate` indica si el transform fue efectivamente revertido.

**Host:** el Host no ejecuta la anticipación de cliente para su propio jugador. El servidor aplica el movimiento una sola vez y lo replica. Así se evita el bug clásico de “doble movimiento” en el Host.

### 7.5. Reconciliación

**Definición:** reconciliar es comparar el estado autoritativo del servidor con el estado que el cliente había anticipado, descartar los inputs que el servidor ya procesó, volver a simular los inputs pendientes y corregir visualmente si el resultado difiere.

**`AnticipatedNetworkTransform` por sí solo no hace esto.** El componente:

- separa estado anticipado y autoritativo,
- permite reanticipar,
- ofrece `Smooth`,
- llama a `OnReanticipate`.

Pero **no** guarda el historial de inputs, **no** sabe qué tick procesó el servidor, **no** re-simula y **no** decide cómo corregir. Eso lo implementa `PlayerReconciliation`.

**Flujo de reconciliación:**

```text
Cliente                                         Servidor
  │                                               │
  │ tick 101: input + movimiento local            │
  │──── SubmitInputRpc([99,100,101]) ────────────►│
  │                                               │ aplica 99, 100, 101
  │                                               │ LastProcessedTick = 101
  │◄──── estado autoritativo del transform ───────│
  │                                               │
  │ OnReanticipate:                               │
  │   previous = PreviousAnticipatedState         │
  │   ack = LastProcessedTick                     │
  │   buffer.RemoveUpTo(ack)                      │
  │   replay inputs > ack                         │
  │   diff = previous - replay                    │
  │   si diff < umbral: aceptar replay            │
  │   si diff >= umbral: Smooth(previous, replay) │
```

**Pasos concretos:**

1. En `OnReanticipate(double lastRoundTripTime)`, comprobar que sea el dueño (`IsOwner`) y que `antTransform.ShouldReanticipate` sea `true`. Si no, no hacer nada.
2. Guardar `previous = antTransform.PreviousAnticipatedState` antes de tocar nada.
3. Obtener el último tick confirmado por el servidor con una `NetworkVariable<int> LastProcessedTick` (lectura del dueño, escritura del servidor).
4. Eliminar del buffer los inputs con tick menor o igual al confirmado.
5. Re-simular los inputs restantes con `PlayerMotor.PredictHorizontal` y construir el estado re-simulado.
6. Comparar la posición re-simulada con `previous.Position` usando distancia euclídea.
7. Si la diferencia es menor al umbral (0,25 m, aproximadamente un tick a velocidad máxima), aceptar el estado re-simulado sin corrección visible. El umbral absorbe el desfase de un tick entre el estado del transform y el `LastProcessedTick`.
8. Si la diferencia está entre el umbral y 2,5 m, llamar a `AnticipatedNetworkTransform.Smooth(previous, replayed, 0.1f)`. Como el `CharacterController` es dueño de `transform.position`, durante esa ventana se desactiva el controlador y se pausa la predicción local; al terminar, se reactiva el controlador sobre la posición suavizada. Así el suavizado no lo pisa el siguiente `Move()` y el cliente no envía inputs de ticks que no simuló.
9. Si la diferencia es mayor a 2,5 m (teleport, spawn o caída), hacer snap al estado autoritativo, resincronizar el `CharacterController` y limpiar el buffer.

**Limitaciones declaradas:** no hay físicas deterministas ni rollback completo. `CharacterController` no es determinista entre plataformas, así que la re-simulación puede diferir en centímetros; además el replay usa `PredictHorizontal`, que no reproduce colisiones. Por eso se usa un umbral, suavizado y una pausa breve de predicción durante la corrección, y se documenta que es una reconciliación simplificada, no un sistema de predicción de producción. La defensa debe decir esto con claridad.

**Qué se puede defender como “real”:** el cliente realmente re-simula inputs pendientes y corrige con `Smooth`; no es un adorno. Se prueba con Network Simulator (100 ms/5 % y 200 ms/10 %) y se muestra en el log la diferencia corregida y la resincronización del controlador.

### 7.6. Interpolación de otros jugadores

Los jugadores remotos no se anticipan. Su `AnticipatedNetworkTransform` recibe el estado autoritativo y lo interpola. La cámara local no se replica. La bandera usa `NetworkTransform` con interpolación; cuando el servidor la mueve, los clientes la ven seguir al portador con suavidad.

### 7.7. Sincronización del temporizador

No se envía el tiempo restante cada frame. El servidor publica `RoundEndServerTime` (tiempo absoluto del servidor) al iniciar la ronda. Los clientes calculan:

```text
remaining = max(0, RoundEndServerTime - NetworkManager.ServerTime.Time)
```

Así el HUD es preciso, barato y consistente. El servidor es el que decide cuándo termina la ronda; los clientes solo muestran.

### 7.8. Presupuesto de ancho de banda estimado

Estimación gruesa para un cliente con 4 jugadores:

- Input: ~20 bytes x 30 Hz ≈ 0,6 KB/s.
- Transform del jugador propio y de los otros 3: ~40 bytes x 30 Hz x 4 ≈ 4,8 KB/s.
- Bandera: ~40 bytes x 30 Hz ≈ 1,2 KB/s.
- NetworkVariables: cambios event-driven, menos de 0,5 KB/s en promedio.
- RPCs de efectos: pocos por segundo, despreciable.

Total estimado: **menos de 10 KB/s por cliente**, con picos por capturas y efectos. La estimación no incluía el tráfico de sincronización del sistema de anticipación de NGO, que resultó determinante en la primera medición.

**Medición real (E7, 2026-12-13).** La primera corrida con el build final (`e7a`) envió **36,35 KiB/s** desde el Host, es decir **12,12 KiB/s por par**: el presupuesto se superaba. El análisis mostró dos causas: el sistema de anticipación emite un ping/pong por frame renderizado (y el Editor corría a más de 150 fps) y `NetworkTransform` replicaba las tres rotaciones y posiciones sin comprimir. Se aplicaron estos cambios:

- tope estable de **60 fps** (`Application.targetFrameRate`, sin VSync) para que el ping/pong de anticipación no crezca con los fps;
- `UseHalfFloatPrecision = true` en el transform del jugador;
- `UseUnreliableDeltas = true` y solo rotación en Y (el jugador no se inclina ni rueda);
- HUD y registro de jugadores sin allocations por frame (ver T30).

Con el build final y los cuatro jugadores caminando durante la ventana de 30 s (`e7i`, Host Development + 3 builds Release): **518.672 B enviados en 30 s = 16,88 KiB/s totales, 5,63 KiB/s por par remoto** (objetivo < 10). El desglose que reportan los contadores es `NetworkVariable = 18.092 B (3,5 %)` y `Rpc = 0 B`; el resto es estado de transformación y mensajes de transporte. El Host en el Editor repitió la medición con **4,58 KiB/s por par** (`e7h`), consistente con la diferencia de fps. La bandera conserva `NetworkTransform` confiable y sin comprimir porque su estado cambia poco y una pérdida no debe dejar el objeto desincronizado.

### 7.9. Plan de pruebas de latencia y pérdida

| Escenario | Latencia | Jitter | Pérdida | Qué se observa |
|---|---|---|---|---|
| Ideal | 0–30 ms | 0 ms | 0 % | Referencia de fluidez y consistencia. |
| Normal | 100 ms | 20 ms | 5 % | Anticipación, correcciones suaves, stun y bandera. |
| Mala | 200 ms | 50 ms | 10 % | Límites de la reconciliación; no debe romperse el estado. |
| Pico | 400 ms | 100 ms | 15 % | Solo para observar; se documenta como fuera del objetivo. |

En cada escenario se prueba: movimiento local, movimiento remoto, stun, drop de bandera, captura, timer y transición de escena.

**Qué esperar del simulador:** UTP aplica la simulación a los paquetes **salientes** de la instancia que tiene el componente (etapa `SimulatorPipelineStageInSend`). Por eso el efecto visible depende de dónde se ponga:

- **Solo en el Host:** se retrasa Host→clientes. Se ven lentos los avatares remotos y las confirmaciones que manda el Host (stun, captura, bandera).
- **Solo en un cliente:** se retrasa cliente→Host. El movimiento propio casi no se nota porque la anticipación lo tapa, y en ese cliente tampoco se ven lentos los avatares remotos (los manda el Host sin retardo). Lo que se retrasa es lo que ese cliente pide (stun, captura) y cómo lo ve el Host.
- **Ida y vuelta real:** aplicarlo en ambos extremos, o usar `-latency` en cada instancia.

Cambiar el preset en caliente altera el retardo de los paquetes ya en vuelo, puede reordenarlos y, si sube la pérdida, descartarlos; el canal confiable espera retransmisiones y se siente una pausa de pocos segundos. El preset se elige antes de conectar; no se cambia durante la partida.

Regresión del 2026-12-14 (`Logs/t26-*.log`): ClientB arrancó con 100 ms/5 % y ClientC con 200 ms/10 % antes de unirse; las cuatro instancias completaron el movimiento con `corrections=2 snaps=0`, sin desconexiones, timeouts ni pausas, y el simulador quedó registrado en el log (`Network simulator enabled: delay=...`). Esa corrida valida el camino cliente→Host y la ausencia de freeze; la lentitud visual del avatar remoto se observa poniendo el simulador en el Host.

### 7.10. Separación explícita para la defensa

| Capa | Qué hace | Qué NO hace |
|---|---|---|
| `AnticipatedNetworkTransform` | Mantiene estado anticipado vs autoritativo, reanticipa, suaviza, dispara `OnReanticipate`. | No guarda inputs, no re-simula, no reconcilia por sí solo. |
| `PlayerReconciliation` | Buffer de inputs, tick confirmado, re-simulación, umbral y `Smooth`. | No reemplaza la autoridad del servidor ni implementa rollback determinista completo. |
| Servidor | Aplica input validado, decide stun/bandera/puntaje/timer. | No “adivina” lo que el cliente quiere; recibe intención. |
| Cliente | Muestra, anticipa movimiento, envía intención. | No escribe estado de gameplay. |

---

## 8. Diseño de las mecánicas

### 8.1. Equipos

- `TeamId`: `None`, `Blue`, `Red`.
- Capacidad: 2 por equipo, 4 en total.
- Asignación: elección en lobby; el servidor valida el cupo. Al iniciar, los `None` se completan al equipo con lugar; si hay desbalance, se mueve al último que entró del equipo con exceso.
- Color: Azul `#2D6CDF`, Rojo `#D64545`; el material del visual se asigna según `Team`.
- Spawns: dos puntos por equipo, en lados opuestos de la arena.
- Friendly fire: el stun ignora compañeros de equipo.
- Si un equipo se queda sin jugadores en partida, el otro gana por abandono.

### 8.2. Movimiento y cámara

- Tercera persona: cámara orbitando detrás del personaje, con `Look` para rotar y `Move` relativo a la cámara.
- Movimiento horizontal con `CharacterController`; gravedad simple; salto con `Jump`.
- Velocidad base 6 m/s; con bandera, 5,4 m/s (multiplicador 0,9).
- El motor se deshabilita en el lobby y durante el countdown; se habilita en `Playing`.
- El dueño aplica movimiento local y anticipa; el servidor aplica el mismo cálculo con el input validado.
- El Host no duplica la aplicación: su camino es servidor, no cliente-anticipado.

**Por qué `CharacterController`:** es estable para un personaje de tercera persona en un graybox, no requiere `Rigidbody` y permite controlar el movimiento paso a paso. La contrapartida es que no es determinista; se compensa con umbral y suavizado en la reconciliación.

### 8.3. Stun

- Tipo: hitscan de corto alcance.
- Alcance: 8 m.
- Duración: 1,8 s.
- Cooldown: 2,5 s.
- Sin daño, sin muerte, sin respawn.
- El cliente envía `origin` y `direction`; el servidor valida que el origen esté cerca del pecho del jugador (≤ 1 m), que la dirección sea unitaria, que el alcance sea válido y que la línea de visión no esté bloqueada.
- Detección: `Physics.SphereCastAll` desde el pecho con radio 0,2 m y 8 m de alcance, ordenado por distancia, ignorando el propio jugador. Un obstáculo corta el disparo; un compañero lo corta sin aturdir.
- Si impacta a un enemigo, el servidor aplica `IsStunned = true` y `StunEndServerTime = ServerTime + 1,8`.
- Si el impactado llevaba la bandera, la suelta.
- El cliente del shooter muestra un tracer local inmediato; el hit marker y el stun real llegan con la confirmación del servidor (`StunEffectRpc` a todos).
- Mientras `IsStunned` es verdadero, `PlayerReconciliation` no predice ni envía inputs; el servidor tampoco aplica los que estén en cola.
- No hay lag compensation con rewind; se documenta como limitación. A 100 ms el impacto se resuelve contra la posición actual del servidor.

**Por qué hitscan y no proyectil:** menos sistemas (no hay spawn, colisión ni predicción de proyectil) y es suficiente para un stun de corto alcance. La decisión se tomó con el usuario.

### 8.4. Bandera

**Estados:**

| Estado | Significado | Quién lo escribe |
|---|---|---|
| `AtCenter` | En el pedestal central. | Servidor |
| `Carried` | La lleva un jugador. | Servidor |
| `Dropped` | En el piso, con temporizador de retorno. | Servidor |
| `Returning` | Transición visual de vuelta al centro. | Servidor |

**Transiciones:**

| Desde | Evento | Hacia | Reglas |
|---|---|---|---|
| `AtCenter` | Jugador toca la bandera | `Carried` | Jugador no stuneado; pickup radius 1,5 m. |
| `Dropped` | Jugador toca la bandera | `Carried` | Pasó el lockout de 0,75 s; no stuneado. |
| `Carried` | Portador recibe stun | `Dropped` | Se suelta en la posición del portador; timer 15 s. |
| `Carried` | Portador se desconecta | `Dropped` | Se suelta; timer 15 s. |
| `Carried` | Portador entra en su base | `AtCenter` | Captura: suma 1 al equipo; VFX; resetea. |
| `Dropped` | Pasan 15 s | `AtCenter` | Vuelve al centro; se limpia portador. |
| `Dropped` | Jugador toca | `Carried` | Cancela el timer de retorno. |

**Reglas adicionales:**

- La bandera se puede tomar con cualquier equipo; el portador define `CarrierTeam`.
- Solo se captura en la base del **propio** equipo del portador.
- Si el portador entra en la base enemiga, no pasa nada.
- La bandera no se parenta al jugador: el servidor la sigue con un offset sobre `FlagAnchor` y `NetworkTransform` replica. Esto evita problemas de reparenting y de desconexión.
- Si el portador se desconecta, se suelta en su última posición.
- El HUD muestra “Bandera en el centro”, “Bandera llevada por Azul/Rojo” o “Bandera en el piso: N s”.

### 8.5. Ronda y resultado

- Countdown de 3 s cuando los 4 jugadores están en la arena con `ArenaReady`; el movimiento se habilita recién en `Playing`.
- Duración: 300 s (5 minutos).
- Primer equipo en llegar a 3 capturas gana.
- Si el tiempo llega a 0: gana el equipo con más capturas; si están igualados, empate.
- Al terminar: `Phase = Finished`, `Result` se setea una sola vez, se deshabilita movimiento/stun/bandera y se muestra la UI.
- El resultado es idéntico en las cuatro instancias porque lo decide el servidor y se replica por `NetworkVariable`.
- “Victoria” o “Derrota” se muestra según el equipo del jugador local; “Empate” es común.

**Parámetros iniciales ajustables:**

| Parámetro | Valor inicial |
|---|---|
| Jugadores | 4 |
| Equipos | 2 x 2 |
| Duración | 300 s |
| Capturas para ganar | 3 |
| Countdown | 3 s |
| Velocidad | 6 m/s |
| Velocidad con bandera | 5,4 m/s |
| Stun: alcance | 8 m |
| Stun: duración | 1,8 s |
| Stun: cooldown | 2,5 s |
| Pickup radius | 1,5 m |
| Drop lockout | 0,75 s |
| Retorno de bandera | 15 s |
| Tick de red | 30 Hz |

### 8.6. Fin de partida y retorno

1. El servidor detecta la condición de fin (3 capturas o tiempo 0).
2. Setea `Phase = Finished` y `Result`; deshabilita el gameplay.
3. La UI de resultado se muestra en todas las instancias.
4. El Host puede presionar **Volver al menú**; el servidor carga `MainMenu` con NGO.
5. Los clientes siguen la escena; el Host espera el evento de carga y limpia la sesión.
6. Si un cliente se desconecta antes, se lo saca de la espera y se continúa.

### 8.7. Desconexiones

- **Lobby:** se libera el slot, se actualiza la UI y se permite que otro jugador entre si la sesión no está bloqueada.
- **Partida:** se despawna el jugador, se suelta la bandera si la llevaba y se evalúa si un equipo quedó vacío.
- **Host:** no hay migración; la sesión termina y los clientes vuelven al menú con un mensaje.
- **Cliente que vuelve a entrar:** no hay reconexión a la partida en curso; la sesión está bloqueada. Se puede crear/unir a otra sala después.

### 8.8. Lo que está implementado, probado y pendiente en esta etapa

En la Etapa 1 **no hay código de juego**. Por lo tanto:

- **Implementado:** nada de gameplay. Solo existe este documento.
- **Probado:** nada. No se ejecutó ninguna prueba del juego.
- **Pendiente:** todo el proyecto, etapas 2 a 7.

Esta sección se actualiza al final de cada etapa con evidencia concreta. No se va a decir “probado” sin captura, log o paso reproducible.

### 8.9. Decisiones de mecánica que quedan fijas

- No hay vida ni muerte; el stun es el único estado de control.
- No hay proyectil; el stun es hitscan.
- No hay captura en base enemiga; se captura en la base propia.
- No hay rematch automático; se vuelve al menú y se crea otra sala.
- No hay bots; las pruebas usan cuatro instancias reales.
- No hay persistencia ni ranking.

---

## 9. Organización de scripts, componentes y prefabs

### 9.1. Estructura de carpetas

```text
Assets/
  Scenes/
    MainMenu.unity
    Lobby.unity
    Arena.unity
    SampleScene.unity              (se conserva)
  Scripts/
    Core/
      GameBootstrapper.cs
      SceneNames.cs
      GameConstants.cs
      ServiceLocator.cs            (opcional, solo si simplifica)
    Infrastructure/
      UgsAuthService.cs
      SessionService.cs
      SessionPlayerData.cs
      ConnectionPayload.cs
      SessionPropertiesKeys.cs
    Network/
      NetworkRoot.cs
      ConnectionApprovalService.cs
      NetworkSceneLoader.cs
    Lobby/
      LobbyManager.cs
      LobbyController.cs
      LobbyPlayerSlotUI.cs
      TeamSelectionUI.cs
    Game/
      MatchManager.cs
      MatchPhase.cs
      RoundResult.cs
      TeamId.cs
      TeamRegistry.cs
      SpawnPoint.cs
      CaptureZone.cs
      MatchConfig.cs
    Player/
      PlayerNetwork.cs
      PlayerMotor.cs
      PlayerInputReader.cs
      PlayerCamera.cs
      PlayerStun.cs
      PlayerPresentation.cs
      InputSample.cs
      InputBuffer.cs
      PlayerReconciliation.cs
    Flag/
      FlagNetwork.cs
      FlagController.cs
      FlagState.cs
      FlagVisual.cs
    Combat/
      StunWeapon.cs
      StunEffectPlayer.cs
    UI/
      MainMenuUI.cs
      LobbyUI.cs
      HudUI.cs
      ResultUI.cs
      UiText.cs
    Debug/
      NetworkDebugHud.cs
      TestScenarioRunner.cs        (opcional, solo para pruebas)
  Prefabs/
    Network/NetworkRoot.prefab
    Player/Player.prefab
    UI/...
  Input/
    PlayerControls.inputactions
  Materials/
    Teams/Blue.mat
    Teams/Red.mat
    Arena/...
  Settings/
    MatchConfig.asset             (opcional)
```

### 9.2. Namespaces

- `FinalProject.Core`
- `FinalProject.Infrastructure`
- `FinalProject.Network`
- `FinalProject.Lobby`
- `FinalProject.Game`
- `FinalProject.Player`
- `FinalProject.Flag`
- `FinalProject.Combat`
- `FinalProject.UI`
- `FinalProject.Debug`

Todos los identificadores, clases, métodos y comentarios van en inglés. Los textos de UI van en español.

### 9.3. Componentes principales

| Clase | Tipo | Responsabilidad | Rol de red |
|---|---|---|---|
| `GameBootstrapper` | MonoBehaviour | Instanciar `NetworkRoot`, inicializar UGS, arrancar auth. | Local |
| `UgsAuthService` | MonoBehaviour | `InitializeAsync`, `SwitchProfile`, `SignInAnonymouslyAsync`, exponer `PlayerId`. | Infraestructura |
| `SessionService` | MonoBehaviour | Crear/unir/salir/borrar sesión; iniciar Relay; eventos; código. | Infraestructura |
| `ConnectionApprovalService` | MonoBehaviour | Validar payload, límite de 4, versión y fase; crear player object. | Servidor |
| `NetworkSceneLoader` | MonoBehaviour | Helper para cargar escenas con NGO y esperar `OnLoadEventCompleted`. | Servidor |
| `LobbyManager` | NetworkBehaviour | Validar inicio, auto-balance, bloquear sesión, cargar Arena. | Servidor |
| `LobbyController` | MonoBehaviour | Pintar slots, código, equipo, ready; llamar RPCs. | UI local |
| `PlayerNetwork` | NetworkBehaviour | Identidad, equipo, ready, stun, tick confirmado. | Servidor/owner |
| `PlayerMotor` | MonoBehaviour | Movimiento con `CharacterController`, gravedad y salto. | Servidor + owner |
| `PlayerInputReader` | MonoBehaviour | Leer Input System y enviar samples. | Owner |
| `PlayerCamera` | MonoBehaviour | Cámara de tercera persona y cursor. | Local |
| `PlayerStun` | NetworkBehaviour | Estado de stun, overlay, bloqueo de input. | Servidor |
| `StunWeapon` | NetworkBehaviour | Disparo hitscan, cooldown, validación y efectos. | Servidor/owner |
| `PlayerReconciliation` | NetworkBehaviour | Buffer, replay y `OnReanticipate` (el callback es virtual de `NetworkBehaviour`; si se prefiere mantenerlo como MonoBehaviour, `PlayerNetwork` lo delega). | Owner |
| `FlagNetwork` | NetworkBehaviour | Estado, portador, drop, retorno, captura. | Servidor |
| `FlagController` | MonoBehaviour | Lógica de servidor de pickup, drop, retorno y captura; trabaja junto a `FlagNetwork`. | Servidor |
| `MatchManager` | NetworkBehaviour | Countdown, timer, puntaje, resultado, spawn y retorno. | Servidor |
| `HudUI` | MonoBehaviour | Timer, scores, bandera, cooldown, stun. | UI local |
| `ResultUI` | MonoBehaviour | Victoria/derrota/empate y botón de retorno. | UI local |

### 9.4. Prefabs y objetos

- **`NetworkRoot.prefab`:** persistente; `NetworkManager`, `UnityTransport`, `ConnectionApprovalService`, `SessionService`, `UgsAuthService`.
- **`Player.prefab`:** persistente; `NetworkObject`, `AnticipatedNetworkTransform`, `CharacterController`, `PlayerNetwork`, `PlayerMotor`, `PlayerInputReader`, `PlayerCamera`, `PlayerStun`, `StunWeapon`, `PlayerReconciliation`, `PlayerPresentation`, `FlagAnchor`, `AudioSource`. Todos los `NetworkBehaviour` cuelgan del mismo `NetworkObject` raíz.
- **`LobbyManager`:** in-scene en `Lobby`.
- **`MatchManager`:** in-scene en `Arena`.
- **`FlagNetwork`:** in-scene en `Arena`.
- **UI:** Canvas por escena; no se usan prefabs de red para UI.

### 9.5. Convenciones

- Clases, métodos, campos y eventos en inglés; `PascalCase` para tipos y métodos, `camelCase` para parámetros y locales, `_camelCase` para campos privados.
- Constantes en `GameConstants` y `SceneNames`.
- Nombres de RPC con sufijo `Rpc`.
- `NetworkVariable` con nombre de estado, no de acción (`Team`, no `SetTeam`).
- Comentarios solo donde explican una decisión o una restricción de red; no comentar lo obvio.
- Evitar `FindObjectsOfType` por frame; cachear en `Awake`/`OnNetworkSpawn`.

### 9.6. Assembly Definitions (recomendado)

Se pueden crear asmdefs para forzar la separación:

- `FinalProject.Core`
- `FinalProject.Infrastructure` (referencia Core y paquetes UGS)
- `FinalProject.Network` (referencia Core, Infrastructure, NGO)
- `FinalProject.Gameplay` (referencia Core, Network)
- `FinalProject.UI` (referencia Core, Gameplay)
- `FinalProject.Debug` (referencia todo, solo para diagnóstico)

Si los asmdefs complican la primera compilación, se arranca con carpetas/namespaces y se agregan en la Etapa 7. No es un requisito del enunciado, pero ayuda a la modularidad.

### 9.7. Separación UI / lógica

- La UI no tiene `NetworkBehaviour` salvo que sea estrictamente necesario.
- La UI lee `NetworkVariable.Value` y se suscribe a `OnValueChanged` en `OnEnable`; se desuscribe en `OnDisable`.
- La UI llama RPCs o métodos de petición; no modifica `NetworkVariable`.
- Los textos de UI están en español; las claves y los nombres técnicos en inglés.

---

## 10. Plan de implementación por etapas

Cada etapa debe compilar sin errores, no romper lo anterior y tener una prueba concreta. No se avanza si la anterior está defectuosa.

### 10.1. Resumen

| Etapa | Objetivo | Requisitos que cubre | Prueba de aceptación |
|---|---|---|---|
| E0 | Base del proyecto, paquetes, carpetas, escenas vacías y build. | Versión, stack, build. | Compila; build abre el menú. |
| E1 | Auth + Sessions + Relay + NGO + escena Lobby. | Infraestructura, sesión, escena. | Host crea; cliente se une por código; ambos ven Lobby. |
| E2 | Lobby con equipos, ready e inicio. | Equipos, lobby, transición a Arena. | 4 jugadores, 2/2, Host inicia; todos cargan Arena. |
| E3 | Movimiento, cámara, anticipación y reconciliación. | Movimiento, `AnticipatedNetworkTransform`, reconciliación. | 4 jugadores se mueven; con 100 ms/5 % se corrige sin romper. |
| E4 | Stun. | Stun, RPCs, NetworkVariables. | Disparo válido aturde; inválido se rechaza; compañero no se stunea. |
| E5 | Bandera. | Bandera, captura, drop, retorno. | Tomar, llevar, capturar, soltar y volver al centro. |
| E6 | Ronda, resultado y retorno al menú. | Timer, victoria/derrota/empate, retorno. | Partida completa; resultado igual en 4; Host vuelve y limpia. |
| E7 | Pruebas finales, profiling, pulido y defensa. | Cuatro instancias, evidencia, calidad. | Matriz completa y video. |

### 10.2. Etapa 0 — Base y configuración

**Objetivo:** dejar el proyecto listo para implementar, sin gameplay.

**Tareas:**

1. Instalar paquetes y fijar versiones en `Packages/manifest.json`.
2. Crear la estructura de carpetas y namespaces.
3. Crear `NetworkRoot.prefab` con `NetworkManager` y `UnityTransport` (sin lógica de sesión todavía).
4. Crear las tres escenas con UI placeholder y `EventSystem` con `InputSystemUIInputModule`.
5. Agregar las escenas al build en el orden correcto.
6. Configurar capas, tags y el asset de input.
7. Verificar que el proyecto compila y que el build abre `MainMenu`.

**Prueba:** Play en el editor; el menú se ve; los botones imprimen logs; el build de Windows abre y no hay errores de consola.

**Criterio de aceptación:** compilación limpia; build reproducible; ninguna escena falta en el build.

**Resultado de ejecución (2026-12-09):** E0 completada. Las tres escenas, `NetworkRoot.prefab`, el asset de input, los tags/capas y el orden de build existen. Unity compiló, el build de Windows terminó con código 0 y el `.exe` abrió `MainMenu` (ver `registro-decisiones.md`, T01/T02). Nota: NGO 2.14.0 se instaló desde su tarball oficial local porque el CDN de UPM abortaba la descarga de ~100,6 MB; la versión no cambió.

### 10.3. Etapa 1 — Autenticación, sesiones, Relay y NGO

**Objetivo:** que dos instancias se conecten por código y compartan el lobby.

**Tareas:**

1. Implementar `UgsAuthService` (initialize, profile, anonymous sign-in).
2. Implementar `SessionService` (create, start relay, join by code, leave, delete, events).
3. Implementar `ConnectionApprovalService` y el payload.
4. Implementar `GameBootstrapper` y la UI de crear/unir.
5. Cargar `Lobby` con `NetworkManager.SceneManager.LoadScene` desde el Host.
6. Mostrar el código de sesión y el estado de conexión.
7. Manejar errores de sala llena, código inválido y sesión bloqueada.

**Prueba:** Host crea sala; un cliente se une con el código; ambos ven `Lobby`; el código coincide; el cliente recibe el player object; al salir, la sesión se limpia.

**Criterio de aceptación:** dos instancias conectadas por Relay; escena sincronizada; sin errores de autenticación.

**Riesgo principal:** permisos de UGS o perfiles de autenticación. Se prueba primero con dos instancias y se escala a cuatro.

**Resultado de ejecución (2026-12-10):** E1 completada. Authentication anónima, Sessions, Relay y la carga de `Lobby` por NGO funcionaron con cuatro instancias reales en la misma máquina (perfiles `p1`–`p4`). Evidencia: `Logs/host4.log`, `Logs/clientA.log`, `Logs/clientB.log`, `Logs/clientC.log` y capturas `Logs/evidence/four-pid*.png` (las cuatro ventanas muestran el mismo código y los mismos cuatro jugadores). T05: un quinto intento fue rechazado con `SessionException: session is full` sin afectar la sala (`Logs/t05-extra.log`). T06: al salir un cliente, el Host pasó a 3/4 y liberó el slot (`Logs/t05-host.log`, `Logs/t06-clientA.log`, `Logs/evidence/t06-host-after-client-left.png`). Desbloqueado: la habilitación de UGS quedó confirmada por el uso real. Nota: el cliente registra un aviso no bloqueante `GameObjectsNetcodeNetworkHandler.StopAsync: Failed to stop session: session was never started` al salir; la sesión se cierra y el Host libera el slot correctamente.

### 10.4. Etapa 2 — Lobby, equipos y transición a la arena

**Objetivo:** cuatro jugadores, equipos 2/2 y comienzo de partida.

**Tareas:**

1. `PlayerNetwork` con `Team`, `IsReady`, `DisplayName`.
2. RPCs de equipo y ready; validación de cupo.
3. UI de cuatro slots, código, botones de equipo, ready e inicio.
4. `LobbyManager`: validación de 4 jugadores, 2/2, auto-balance, bloqueo de sesión y carga de `Arena`.
5. Spawns por equipo y teleport inicial con `NetworkTransform.Teleport`.
6. HUD mínimo de arena.

**Prueba:** cuatro instancias; elegir equipos; el tercero en un equipo es rechazado; todos ready; el Host inicia; las cuatro cargan `Arena` y aparecen en su spawn.

**Criterio de aceptación:** 2/2 correcto; inicio solo con 4; transición sincronizada; sin jugadores duplicados.

**Resultado de ejecución (2026-12-10):** E2 completada. Cuatro instancias reales eligieron equipos 2/2, se marcaron listas y el Host inició la partida; la sesión quedó bloqueada y las cuatro cargaron `Arena` con spawns por equipo (`BlueSpawn1/2`, `RedSpawn1/2`). Evidencia: `Logs/e2f-host.log` y `Logs/evidence/e2f-*-arena.png` (dos cápsulas azules y dos rojas en sus bases, HUD con el equipo local). A03/T07: un intento de pasar a un equipo lleno fue rechazado y el jugador conservó su equipo (`Logs/e2r-host.log`). A05: un cliente que intentó iniciar recibió `Solo el Host puede iniciar la partida.` y la escena no cambió (`Logs/e2r-clientC.log`). Captura del lobby 4/4, 2/2, 4 listos: `Logs/evidence/e2r-lobby-final.png`.

### 10.5. Etapa 3 — Movimiento, anticipación y reconciliación

**Objetivo:** movimiento fluido y autoritativo con corrección real.

**Tareas:**

1. `PlayerInputReader` con Input System; solo owner.
2. `PlayerMotor` con `CharacterController`, gravedad, salto y velocidad.
3. `AnticipatedNetworkTransform` en el prefab; configuración `Reanticipate`.
4. `InputSample`, `InputBuffer`, envío de los últimos 3 samples por RPC no confiable.
5. Servidor: cola de inputs, límite de catch-up, aplicación por tick.
6. `PlayerReconciliation.OnReanticipate`: descartar confirmados, re-simular, umbral y `Smooth`.
7. `PlayerCamera` de tercera persona; cursor bloqueado mientras la ronda está en juego y liberado al terminar.
8. Host sin doble movimiento.

**Prueba:** cuatro jugadores se mueven; el host y los clientes ven posiciones consistentes; con Network Simulator 100 ms/5 % el jugador local responde y las correcciones son suaves; no hay rubber-banding grave.

**Criterio de aceptación:** movimiento local inmediato; estado remoto interpolado; reconciliación observable y documentada; sin errores de consola.

**Riesgo principal:** no determinismo del `CharacterController`. Se mitiga con umbral, suavizado y una prueba explícita de latencia.

**Resultado de ejecución (2026-12-10):** E3 completada y probada con cuatro instancias reales conectadas por Relay.

- **Movimiento y cámara:** las cuatro cápsulas aparecieron en su spawn y se movieron; el dueño responde al instante, los remotos se ven suavizados y el Host se mueve una sola vez por el camino del servidor. Evidencia: `Logs/e3l-host.log`, `Logs/e3l-clientA|B|C.log`, capturas `Logs/evidence/e3l-*-moving.png` y `Logs/e3m-*-moving.png`.
- **Convergencia:** al terminar la caminata automática de 5–6 s, las cuatro vistas coinciden en las mismas posiciones con diferencias de 0,2–0,6 m atribuibles a la predicción del dueño y a la interpolación de los remotos. Ejemplo de `Logs/e3l-host.log`: `#0 Blue (16,00, 0,12, -2,50) | #1 Red (-16,80, ...) | #2 Red (-16,20, ...) | #3 Blue (16,40, ...)`.
- **Latencia:** con 100 ms/5 % (`e3m-clientB`), 200 ms/10 % (`e3m-clientC`), 200 ms/20 ms/2 % (`e3j-clientC`) y 400 ms/60 ms/5 % (`e3k-clientC`) el movimiento local siguió siendo inmediato, se registraron correcciones de 0,27–0,40 m con `Smooth`, cero snaps y todas las instancias volvieron a converger. Evidencia: `Logs/e3j-*.log`, `Logs/e3k-*.log`, `Logs/e3m-*.log`.
- **Sin latencia:** `corrections=0 snaps=0` en las cuatro instancias (`Logs/e3l-*` y `Logs/e3m-*`), lo que confirma que el umbral de 0,25 m no genera correcciones falsas.
- **Bug encontrado y corregido:** el `CharacterController` guarda su propia posición interna de la cápsula; cuando `NetworkTransform` escribía `transform.position` para el teleport o para una corrección, el siguiente `Move()` devolvía al jugador a la posición vieja. El síntoma era una instancia que quedaba en el spawn fuera del mapa `(0,-100,09,0)` mientras el servidor y los demás la veían en la arena. La corrección desactiva y reactiva el controlador alrededor de todo cambio autoritativo (`ApplyAuthoritativeTeleport`) y durante la ventana de `Smooth`, y reinicia la velocidad vertical.
- **Desviaciones respecto del plan:**
  - `AnticipatedNetworkTransform.Interpolate = false` (el plan decía `true`). El componente copia esa bandera del estado recibido, así que el suavizado de los remotos se hace explícitamente con `Smooth` en `OnReanticipate`.
  - Radio del `CharacterController` 0,35 (el plan decía 0,4) para que dos cápsulas quepan mejor en los pasillos del graybox; no cambia la jugabilidad.
  - Colisiones jugador-jugador desactivadas con `Physics.IgnoreLayerCollision(Player, Player, true)`: no hay bloqueo corporal; la única interacción es el stun de E4.
  - `ArenaReady` (`NetworkVariable<bool>`, servidor → todos) bloquea la simulación del dueño hasta que el servidor ya lo teleportó, para no predecir gravedad en el spawn fuera del mapa.
  - La predicción se pausa 0,1 s durante cada corrección suavizada, como se explica en 7.5.
- **Limitación declarada:** el replay usa `PredictHorizontal` (sin colisiones) y el `CharacterController` no es determinista; ambos efectos quedan dentro del umbral y del suavizado. No hay rollback determinista ni lag compensation con rewind.

### 10.6. Etapa 4 — Stun

**Objetivo:** combate de aturdimiento autoritativo.

**Tareas:**

1. `StunWeapon` con `FireStunRpc`.
2. Validación del servidor: fase, cooldown, origen cercano, dirección, rango, LOS y equipo.
3. `PlayerStun` con `IsStunned` y `StunEndServerTime`.
4. Bloqueo de movimiento y overlay en el cliente.
5. Efectos: tracer local, hit marker, VFX/SFX por RPC.
6. Hook de drop de bandera (se puede dejar preparado hasta E5).

**Prueba:** disparar a un enemigo a 5 m lo aturde 1,8 s; a 10 m no; a un compañero no; dos disparos seguidos respetan el cooldown; el cliente no puede inventar un stun.

**Criterio de aceptación:** stun consistente en las cuatro instancias; validación visible en logs; sin errores.

**Resultado de ejecución (2026-12-11):** E4 completada y probada con cuatro instancias reales.

- **Implementado:** `StunWeapon` (hitscan, `FireStunRpc` al servidor, validación y efectos), `PlayerStun` (`IsStunned` y `StunEndServerTime` como `NetworkVariable` de escritura del servidor), `StunTracer` (línea cosmética con material propio incluido en el build), `StunHUD` (tinte, contador, crosshair y hit marker) y bloqueo de movimiento en `PlayerReconciliation`.
- **Validación del servidor:** fase/escena, cooldown de 2,5 s, dirección unitaria, origen a ≤1 m del pecho del jugador (0,9 m), `SphereCastAll` de radio 0,2 m y 8 m de alcance, línea de visión, ignorar el propio jugador y rechazo de compañeros.
- **T13:** con los equipos a ~4 m, los cuatro clientes vieron a los objetivos aturdidos durante 1,8 s (`rem` entre 1,1 y 1,6 s al registrar 0,4 s después del disparo). Evidencia: `Logs/e4c-host.log`, `Logs/e4c-clientA|B|C.log`.
- **Bloqueo de movimiento:** el instancia aturdida intentó caminar 0,6 s y se movió 0,00 m (`[StunTest] Stunned movement attempt moved 0,00 m`). Evidencia: `Logs/e4c-clientA.log`, `Logs/e4c-clientC.log`.
- **T14:** desde los spawns (28 m) los cuatro disparos quedaron fuera de alcance: `missed (no target within 8 m)`.
- **T15:** los cuatro disparos a un compañero fueron rechazados con `rejected: client N is a teammate`; ningún compañero quedó aturdido.
- **T16:** dentro de la ventana de cooldown, el segundo disparo fue rechazado con `rejected: cooldown (2,35 s)`.
- **A04:** un disparo con origen forjado a 50 m fue rechazado con `rejected: origin 49,80–50,20 m away from the player`.
- **Captura:** `Logs/evidence/e4c-*-stun.png` muestra el tinte rojo, `ATURDIDO x.x s`, el crosshair y el hit marker en las cuatro ventanas.
- **Pendiente / observaciones:**
  - El gate por fase (`Playing`) se agregó con `MatchManager` en E6; además se valida escena `Arena`, `ArenaReady` y que el tirador no esté aturdido.
  - El impacto se resuelve contra la posición autoritativa actual, sin rewind; a 100 ms el desfase es de centímetros y se acepta como limitación declarada.
  - El soltar la bandera al recibir stun se conecta en E5.

### 10.7. Etapa 5 — Bandera

**Objetivo:** captura de bandera completa.

**Tareas:**

1. `FlagNetwork` con estado, portador, equipo y timer de retorno.
2. `FlagController` en el servidor: pickup, drop, retorno y captura.
3. `CaptureZone` en cada base; solo el servidor evalúa.
4. `FlagVisual` con material neutro y tinte del equipo portador.
5. HUD de bandera.
6. Drop por stun y por desconexión.
7. Reset de la bandera al capturar.

**Prueba:** tomar en el centro; llevar a la base propia; capturar; el marcador sube; la bandera vuelve al centro; soltar por stun; esperar 15 s y ver el retorno; un compañero puede tomarla.

**Criterio de aceptación:** las cuatro instancias ven el mismo estado y la misma posición; no hay doble captura; el retorno funciona.

**Resultado de ejecución (2026-12-11/12):** E5 completada y probada con cuatro instancias reales.

- **Implementado:** `FlagNetwork` (estado, portador, equipo y `ReturnAtServerTime` como `NetworkVariable` de escritura del servidor), `FlagController` (pickup, drop, retorno, captura y reset solo en el servidor), `CaptureZone` (radio de 3 m sin física), `FlagVisual` (tinte neutro/del equipo), `MatchManager` (contadores `BlueCaptures`/`RedCaptures`), `ArenaHUD` (marcador, estado de bandera y banner de eventos), `InputSample.Speed` y velocidad dinámica del portador en `PlayerReconciliation`, la bandera y el ancla serializadas en `Arena.unity`, y el hook `-autoFlagSuite`/`-autoFlagWatch` de `DebugFlowDriver`.
- **T17:** el servidor teleportó al portador al centro y otorgó la bandera; las cuatro instancias registraron `state=Carried carrier=0 team=Blue`. Evidencia: `Logs/e5a-host.log`, `Logs/e5d-host.log`, `Logs/evidence/e5b-host-carried.png` (bandera sobre el jugador y banner `Bandera tomada por AZUL`).
- **Velocidad del portador:** con la bandera, el jugador recorrió 5,40 m en 1 s (5,4 m/s esperados) y la bandera quedó a 0,30 m horizontales del ancla. Evidencia: `Logs/e5d-host.log` (`Carrier moved 5,40 m in 1 s ... offset 0,30 m`).
- **T19:** `ServerApplyStun` sobre el portador produjo `state=Dropped`, `dropReason=carrier stunned` y un timer de 15 s (`returnIn=14,91`); la bandera quedó en la posición del portador. Evidencia: `Logs/e5d-host.log`, `Logs/e5a-host.log`.
- **T21:** un compañero tomó la bandera antes del retorno: `state=Carried carrier=3`, `returnIn=-`; la espera de 600 ms confirmó que el retorno se canceló. Evidencia: `Logs/e5d-host.log`.
- **T20:** tras 15 s sin que nadie la tomara, el servidor pasó por `Returning` y volvió a `AtCenter` en `(0,00; 1,60; 0,00)`; las cuatro instancias lo vieron. Evidencia: `Logs/e5d-host.log`, `Logs/e5d-clientA|B|C.log`.
- **T18:** la entrada a la base propia produjo una sola captura: `MatchManager: Capture for Blue. Score blue=1 red=0.`, la bandera volvió al centro y el HUD mostró `¡AZUL captura!` en Host y clientes. Evidencia: `Logs/e5d-host.log`, `Logs/evidence/e5d-host-capturebanner.png`, `Logs/evidence/e5d-clientA-capturebanner.png`.
- **T22:** al desconectar al portador no-Host, la bandera cayó en su última posición con `dropReason=carrier disconnected or despawned` y timer de 15 s. Evidencia: `Logs/e5d-host.log`, `Logs/e5a-host.log`.
- **Convergencia:** las cuatro instancias coincidieron en estado, portador, equipo y marcador. La posición visual de la bandera llega interpolada por `NetworkTransform`, por lo que en las transiciones puede verse un instante desfasada (por ejemplo `y≈1,2–2,0` mientras cae); no es una divergencia de autoridad y el estado/HUD son consistentes.
- **Pendiente / observaciones:**
  - El drop por desconexión se probó con `DisconnectClient` del Host; el retorno al menú y la ronda completa se cerraron en E6 (T25–T28).
  - El cliente desconectado registra `Received error message from Relay: not connected`, esperado al cerrar su transporte.
  - `FlagController` cachea la referencia del portador y la invalida al despawnear para no recorrer el registro cada frame.

### 10.8. Etapa 6 — Ronda, resultado y retorno

**Objetivo:** ciclo de partida completo.

**Tareas:**

1. `MatchManager`: countdown, `RoundEndServerTime`, scores, `Phase`, `Result`.
2. Fin por 3 capturas o por tiempo; empate si están igualados.
3. `ResultUI` con victoria/derrota/empate.
4. Retorno al menú con NGO; espera de `OnLoadEventCompleted`.
5. Limpieza de sesión y red; clientes en `MainMenu`.
6. Desconexiones en partida: drop de bandera, equipo vacío, Host fuera.

**Prueba:** partida completa con 4; ganar por 3; repetir y dejar que el tiempo termine igualado para ver empate; el Host vuelve; los clientes siguen; se puede crear una sala nueva.

**Criterio de aceptación:** resultado idéntico en las cuatro instancias; retorno sincronizado; sesión eliminada; sin objetos persistentes duplicados.

**Resultado de ejecución (2026-12-12):** E6 completada y probada con cuatro instancias reales.

- **Implementado:** `MatchManager` con `Phase` (`Waiting/Countdown/Playing/Finished`), `Result` (`None/BlueWin/RedWin/Draw`), `CountdownEndServerTime` y `RoundEndServerTime` como `NetworkVariable` de escritura del servidor; countdown de 3 s cuando hay 4 jugadores con `ArenaReady`; ronda de 5 minutos; victoria al llegar a 3 capturas; empate o ganador por marcador al expirar el tiempo; victoria del equipo restante si el otro queda vacío; reset de la bandera al centro al finalizar. Se agregaron `ArenaHUD` con temporizador y ocultamiento del banner al terminar, `ResultUI`, `SessionLifetimeWatcher`, `NetworkFlow.IsLeaving`, los gates de fase en movimiento/stun/bandera, el temporizador y el panel de resultado serializados en `Arena.unity`, y las suites `-autoMatchSuite`, `-autoDrawSuite`, `-autoLeaveSuite` y `-autoMatchWatch`.
- **T23:** el Host forzó tres capturas azules consecutivas; el servidor registró `Round finished (capture limit). Result=BlueWin score blue=3 red=0` y las cuatro instancias observaron `phase=Finished result=BlueWin`. Evidencia: `Logs/e6a-host.log`, `Logs/e6h-host.log`, `Logs/e6h-clientA|B|C.log`, `Logs/evidence/e6h-*-result.png`.
- **T24:** con `-autoRoundSeconds 12` y sin capturas, el servidor cerró la ronda con `Round finished (time expired with a tie). Result=Draw score blue=0 red=0`; las cuatro instancias vieron `result=Draw`. Evidencia: `Logs/e6b-host.log`, `Logs/e6b-clientA|B|C.log`, `Logs/evidence/e6b-host-timer.png`, `Logs/evidence/e6b-host-draw.png`.
- **Countdown y temporizador:** el countdown solo arranca con el roster completo en `ArenaReady`; el HUD muestra la cuenta regresiva y luego el reloj de la ronda calculado con `NetworkManager.ServerTime.Time`. Evidencia: `Logs/e6h-host.log` (`Countdown started: 3,0 s with 4 players`), `Logs/evidence/e6h-host-countdown.png`, `Logs/evidence/e6b-host-timer.png`.
- **T25:** el Host usó el mismo entry point del botón (`ResultUI.RequestReturnToMenu`); NGO cargó `MainMenu` en las cuatro instancias y la sesión quedó eliminada (`T25 returned to MainMenu. Session=cleared`). Evidencia: `Logs/e6h-host.log`, `Logs/e6h-clientA|B|C.log`, `Logs/evidence/e6h-*-rehost.png`. Regresión del 2026-12-14: `Logs/t25-host.log` registra `T25 result screen: cursor lockState=None visible=True` antes del retorno, y los tres clientes cargan `MainMenu` con la sesión cerrada.
- **T26:** se creó una sala nueva desde el mismo proceso Host y se llegó a `Lobby` con código nuevo (`T26 new room ready. code=MTLTWK scene=Lobby` en `e6g`; `e6h` repitió el flujo con `KFHRLR`). La primera corrida (`e6a`) detectó que `LobbyManager.IsStarting` quedaba pegado en `true` tras el retorno; se corrigió reseteando ese estado al abrir la escena `Lobby`, y `e6g`/`e6h` confirmaron el flujo completo. Evidencia: `Logs/e6g-host.log`, `Logs/e6h-host.log`, `Logs/evidence/e6g-host-rehost.png`. Regresión del 2026-12-14: `Logs/t25-host.log` repitió T25/T26 y abrió la sala `CWMTW7` desde el mismo proceso.
- **T27:** al desconectar al portador no-Host, su jugador desapareció y la bandera cayó (`flag=Dropped`, `players=2v1`); al desconectar el último jugador rojo, el servidor cerró la ronda con `Round finished (empty team). Result=BlueWin`. Evidencia: `Logs/e6c-host.log`, `Logs/e6c-clientA|B|C.log`.
- **T28:** con el proceso Host terminado durante `Playing`, las tres instancias clientes registraron `SessionLifetimeWatcher: Unexpected disconnect. Returning to MainMenu.`, limpiaron su sesión local y volvieron al menú con el mensaje `Se perdió la conexión con la sala. Volviste al menú.`. Evidencia: `Logs/e6f-clientA|B|C.log`, `Logs/evidence/e6f-clientA-host-left.png`.
- **A06:** un cliente intentó cargar `Arena` por su cuenta y recibió `Only the server can load networked scenes` (`A06 client scene-load denied=True`). Evidencia: `Logs/e6h-clientA.log`, `Logs/e6a-clientC.log`, `Logs/e6e-clientA|B|C.log`, `Logs/e6f-clientA|B|C.log`.
- **Build final:** `e6h` revalidó T23/T25/T26/A06 sobre el build que oculta el banner de captura al terminar; T24/T27/T28 se ejecutaron en `e6b`/`e6c`/`e6f`, antes de ese ajuste visual. El cambio posterior solo afecta la visibilidad del banner, no la lógica de ronda.
- **Pendiente / observaciones:**
  - E7 (profiling, prueba con 1 editor + 3 builds y ensayo de defensa): cerrada el 2026-12-13; ver 10.9.
  - Si el Host desaparece, no hay host migration: el cliente ya no tiene NGO y carga `MainMenu` localmente como fallback; es una limitación declarada, no una transición de red.
  - `-autoRoundSeconds` es un hook de prueba que solo lee el servidor; no cambia las reglas del build normal.
  - No hay rematch ni pausa; el único camino de salida es el botón del Host o el cierre de la aplicación.

### 10.9. Etapa 7 — Validación, profiling y defensa

**Objetivo:** demostrar que el proyecto funciona y está listo para defender.

**Tareas:**

1. Matriz de pruebas completa (sección 14.3).
2. Cuatro instancias reales con perfiles distintos.
3. Network Simulator: 100 ms/5 % y 200 ms/10 %.
4. Network Profiler: captura de 30 s; anotar RPCs, NetworkVariables y ancho de banda.
5. Unity Profiler: CPU/GC; corregir allocaciones por frame.
6. Pulido de UI, textos, colores y SFX simples.
7. `registro-decisiones.md` completo.
8. Guion de defensa y ensayo cronometrado.
9. Build final y evidencia.

**Criterio de aceptación:** todas las pruebas mínimas ejecutadas; evidencia guardada; video de 10 minutos listo.

**Resultado de ejecución (2026-12-13):** E7 completada en su parte técnica. Quedan el ensayo cronometrado y el video de 10 minutos, que requieren una grabación humana.

- **Implementado:**
  - `RuntimeMetricsProbe`: lee los contadores que usa el módulo Network Profiler de Multiplayer Tools (`Total Bytes Sent/Received`, `Rpc Bytes`, `Network Variable Bytes`), más `GC Allocated In Frame` y `Main Thread`; con `ENABLE_PROFILER` guarda una captura del Unity Profiler en `Logs/profiles/e7-host.data` y dibuja un resumen en pantalla.
  - Build Development configurada para leer los contadores (Editor o Development Build); el build Release sigue siendo el entregable.
  - Corrida manual de cuatro instancias (1 Host + 3 builds) con perfiles UGS distintos; las ventanas se capturan con las herramientas del sistema.
  - Suites `-autoAuthoritySuite` (A01/A02), `-autoProfileSuite` (ventana de 30 s con los cuatro jugadores caminando) y `-latency` (Network Simulator por instancia).
  - Optimizaciones de E7: tope de 60 fps, `UseHalfFloatPrecision`, `UseUnreliableDeltas`, rotación solo en Y, `PlayerRegistry` cacheado, HUD sin reformateo por frame y cámara sin `Scene.name` por frame.
- **Probado:**
  - **T29 (ancho de banda):** Host Development + 3 builds Release, cuatro jugadores caminando 30 s: **518.672 B enviados = 16,88 KiB/s totales; 5,63 KiB/s por par remoto** (objetivo < 10). NetworkVariables 18.092 B (3,5 %); RPC 0 B. El Host en Editor midió **4,58 KiB/s por par** con la misma configuración. Evidencia: `Logs/e7i-host.log`, `Logs/e7h-host.log`, `Logs/evidence/e7i-host-profile.png`.
  - **T30 (CPU/GC):** el mismo Host Development midió **1.985.684 B de GC en 30 s = 1.103 B/frame promedio** (pico 112.688 B/frame) y **16,67 ms/frame** a 60 fps. La captura del Unity Profiler quedó en `Logs/profiles/e7-host.data` (801 MB) y las allocaciones propias de los `Update` de gameplay quedaron eliminadas (HUD, registro y cámara). El residuo de ≈1,1 KB/frame proviene de NGO y de la instrumentación de medición; **no se alcanzó cero absoluto**.
  - **A01:** las tres builds intentaron escribir `Team` e `IsReady` localmente; NGO respondió `Write permissions (Server) ... not allowed!` y el Host mantuvo el mismo estado antes y después. Evidencia: `Logs/e7h-clienta|b|c.log`, `Logs/e7h-host.log` y `Logs/e7k-*`.
  - **A02:** las tres builds enviaron `SetReadyServerRpc` desde `Arena`; el Host registró `Ready request from client N rejected outside the lobby.` y el ready de los clientes no cambió (`A02 after 1.5 s: ready=True unchanged=True`). Evidencia: `Logs/e7h-host.log`, `Logs/e7k-host.log`.
  - **Regresión de movimiento (build final):** cuatro instancias caminaron 6 s (la misma duración que E3). El Host terminó con `corrections=0 snaps=0`; los clientes con 1–2 correcciones de **0,27–0,40 m** y **0 snaps**. Las cuatro instancias quedaron en las mismas posiciones (±19,13), sin excepciones. Evidencia: `Logs/e7m-*.log`.
  - **Regresión de latencia (build final):** en la misma corrida, con Network Simulator en los clientes (100 ms/5 % y 200 ms/10 %), B registró 2 correcciones (0,27–0,40 m) y C una (0,27 m), todas suavizadas en 0,1 s y con **0 snaps**; las posiciones finales coincidieron con el Host. Evidencia: `Logs/e7m-clientb|c.log`.
  - **Corrida larga (12 s):** `e7k`/`e7l` repitieron la caminata con 12 s. Los últimos 6 s los jugadores empujan contra la pared del fondo, lo que produjo correcciones de hasta 1 m (siempre < 2,5 m, suavizadas y sin snaps). Se documenta como costo del paso de predicción a 60 fps, no como desincronización.
  - **Configuración:** 1 Editor + 3 builds simultáneas y también 1 build Development + 3 builds Release, todas con perfiles UGS distintos.
  - **Build final:** el build Release usado en E7 compila sin errores y completa lobby, arena, movimiento y autoridad como cliente; el profiling lo hace el build Development, que es el único que emite contadores en un player.
- **Observaciones y límites:**
  - Los contadores de red solo existen con `ENABLE_PROFILER`; las builds Release no los emiten y por eso solo generan tráfico. El número por par es el egreso del Host dividido por sus tres pares; el egreso de cada cliente hacia el Host es menor (solo su propio input) y no se midió por separado.
  - La captura del Unity Profiler en el Editor infla el GC del Editor (140.662 B/frame); por eso el número limpio de GC/CPU es el del build Development.
  - A 60 fps el paso de predicción es mayor que en E3 (sin tope); aparecen correcciones pequeñas de 0,27–0,40 m incluso sin simulador, y de hasta 1 m al empujar contra la pared durante la corrida de 12 s. Siempre se suavizan y nunca se llegó a un snap. Es el costo de bajar el tráfico de anticipación por frame; se documenta como trade-off.
  - No se agregaron SFX: el pulido de la etapa fue de UI y legibilidad; el alcance de audio no estaba en los requisitos obligatorios.
  - No se repitieron las capturas del Network Simulator de E3, pero sí una caminata de regresión con el build final que repitió 100 ms/5 % y 200 ms/10 % (`e7m`).
- **Pendiente:**
  - Ensayo cronometrado del guion de 10 minutos (el guion está en `registro-decisiones.md`, sección 7).
  - Grabación del video de 10 minutos.

### 10.10. Definición de “hecho” por etapa

Una etapa está hecha cuando:

- compila sin errores,
- la prueba de aceptación se ejecutó,
- no rompió las etapas anteriores,
- los requisitos cubiertos están marcados en `registro-decisiones.md`,
- lo que no se probó quedó marcado como `[Pendiente]`, no como `[Probado]`.

---

## 11. Riesgos técnicos y cómo se mitigan

| Riesgo | Impacto | Mitigación | Plan de contingencia | Etapa |
|---|---|---|---|---|
| Servicios UGS no habilitados o sin permisos | Alto | Verificar dashboard antes de E1; el usuario confirmó acceso. | Crear un proyecto UGS nuevo y revincular. | E0/E1 |
| Cambio de API entre versiones | Medio | Fijar versiones; compilar temprano; leer docs del paquete instalado. | Ajustar la llamada y registrar la diferencia. | E0/E1 |
| Colisión de perfiles de Authentication en 4 instancias | Alto | `-ugsProfile` único; cerrar sesión antes de `SwitchProfile`; probar IDs. | Usar cuentas de Windows separadas o ParrelSync con perfiles. | E1/E7 |
| Sincronización de escenas y player objects | Alto | `ConnectionApproval`, `DestroyWithScene=false`, `OnLoadEventCompleted`; probar cada transición. | Spawnear jugadores por escena si la persistencia falla. | E1/E2 |
| Doble movimiento en el Host | Medio | El Host usa el camino servidor; no ejecuta anticipación de cliente. | Separar el input del Host en un `HostInputProvider`. | E3 |
| `CharacterController` no determinista | Medio | Mismo cálculo en cliente/servidor, tick fijo, umbral y `Smooth`. | Cambiar a un motor kinemático con capsule casts; documentar. | E3 |
| Desfase entre el transform y el tick confirmado | Medio | Umbral de 0,25 m (un tick a velocidad máxima) y clamp de replay. | Reducir el tick o enviar el tick dentro del mensaje de transform. | E3 |
| Bandera siguiendo al portador | Medio | No parentar; seguir con offset de 0,30 m y `NetworkTransform`; en E5 se probaron stun y desconexión del portador con las cuatro instancias. | Parentar con `TrySetParent` y limpiar al desparentar. | E5 |
| Limpieza de sesión y retorno al menú | Alto | Eventos, flags de idempotencia y timeout; probar Host y clientes. En E6 se verificó el retorno sincronizado con cuatro instancias, la sala nueva y la caída del Host. | Host hace shutdown y los clientes cargan el menú localmente. | E6 |
| Latencia/región de Relay | Medio | QoS automático; probar 100 ms simulados; medir. | Forzar una región o usar Direct Network solo para desarrollo local. | E1/E7 |
| Foco de input en 4 ventanas | Bajo | Ventana, no fullscreen; click en cada una; MPPM opcional. | Probar en dos máquinas. | E7 |
| Scope creep | Alto | Alcance fijo y etapas; no agregar sistemas sin aprobación. | Mover ideas a “futuro”. | Todas |
| Host cheating | Medio | Se acepta el modelo Host; se valida a los clientes comunes. | Documentar como limitación; no prometer anti-cheat. | Defensa |
| Sin host migration | Medio | Se declara fuera de alcance. | Si el Host se va, la sesión termina ordenadamente. | E6 |
| Conflictos con el template URP | Bajo | No tocar `SampleScene` ni assets URP existentes; agregar escenas nuevas. | Revertir cambios locales no relacionados. | E0 |
| Tiempo de pruebas con 4 instancias | Medio | Pruebas tempranas con 2, luego 4; builds automatizados. | Reducir a 1 editor + 2 builds y una sesión de 4 al final. | E1–E7 |
| `AnticipatedNetworkTransform` no es rollback | Medio | Se explica y se implementa reconciliación propia. | No sobrevender; mostrar el código y las pruebas. | E3/Defensa |

---

## 12. Datos que faltan y decisiones que necesito que tomes

### 12.1. Decisiones ya tomadas

Las siete decisiones de diseño de la sección 0.2 están confirmadas por el usuario. También quedan fijadas estas decisiones técnicas:

- **Lobby con red:** el lobby es una escena de NGO para que la transición Menú → Lobby también esté sincronizada. El Host inicia Relay y carga el lobby antes de compartir el código.
- **Movimiento con `CharacterController`:** se elige por estabilidad en tercera persona y se acepta la limitación de no determinismo.
- **Reconciliación por ticks:** se usa `LastProcessedTick` como fuente principal; el umbral de 0,25 m absorbe el desfase de un tick entre el transform autoritativo y el tick confirmado. No se usa la estimación temporal como respaldo porque introducía correcciones falsas en LAN.
- **Stun hitscan:** sin proyectil ni lag compensation con rewind.
- **Sin host migration, sin servidor dedicado, sin persistencia, sin matchmaking público.**
- **Sesión privada por código:** no hay navegador de salas públicas.

### 12.2. Datos que todavía necesito

1. **Ruta del proyecto de ejemplo de la cátedra (si existe).** No fue provista. No es bloqueante: el material y las transcripciones alcanzan. Si la tenés, la uso solo para comparar patrones, no para copiar.
2. **Confirmación de habilitación en UGS.** **Resuelto en E1:** Authentication anónima, Lobby y Relay funcionaron contra el proyecto `Final Multijugador` con cuatro instancias reales (2026-12-10). El entorno usado fue el asociado al proyecto en el dashboard.
3. **Entorno de UGS.** Recomiendo `Development` para la materia. Confirmar si preferís otro.
4. **Hardware de prueba.** **Resuelto:** 4 builds simultáneos a 1296x759 funcionaron en E1 y E7 repitió el escenario de la defensa con **1 Editor + 3 builds** (`e7h`) y con **1 build Development + 3 builds** (`e7i`).
5. **Arte y audio.** Confirmo graybox URP y SFX simples generados o gratuitos; no se importan modelos externos.
6. **`SampleScene`.** Se conserva sin modificar. Confirmar que no querés que la renombre o elimine.
7. **Nombre visible del juego.** Propongo **“Captura 2v2”** para la UI y “Final Multijugador” para el proyecto. Si querés otro, decime.
8. **Rematch y pausa.** No están en el alcance. Si los querés, suman una etapa y deben aprobarse antes.

### 12.3. Lo que necesito para arrancar la Etapa 2

1. **Aprobación explícita de este documento.** Sin eso, no se escribe código ni se instalan paquetes.
2. **Habilitación de Authentication, Lobby y Relay** en el dashboard (o autorización para hacerlo).
3. **Confirmación de los datos de 12.2** que puedan afectar la implementación (hardware, entorno, nombre).
4. **Autorización para modificar `Packages/manifest.json` y crear los archivos de la Etapa 2.**

---

## 13. Tabla de trazabilidad (obligatoria)

> **Estado:** la columna “Cómo se verifica” describe la prueba ejecutada o prevista. Las pruebas ya ejecutadas se marcan con evidencia en la matriz de la sección 14 y en `registro-decisiones.md`; las demás siguen **[Planificado]**.

| Requisito | Cómo se implementa | Qué clase o unidad lo respalda | Scripts / sistemas | Cómo se verifica |
|---|---|---|---|---|
| Unity 6000.3.17f1 | Se usa la versión existente del proyecto; no se cambia. | Clase 04; enunciado | `ProjectSettings/ProjectVersion.txt` | Abrir el proyecto; verificar `m_EditorVersion`; compilar sin errores. |
| Netcode for GameObjects (no Mirror/FishNet/Photon) | Instalar `com.unity.netcode.gameobjects@2.14.0`; usar `Unity.Netcode`. | Clases 04–06; Unidad 2 | `NetworkRoot`, `Player.prefab`, todos los `NetworkBehaviour` | Paquete en `manifest.json`; scripts compilan; host/cliente inician. |
| Topología cliente-servidor | Host = servidor + cliente; clientes se conectan por Relay. | Unidad 1; Clase 04; Clase 09 | `NetworkRoot`, `SessionService` | Host crea; clientes se unen; `NetworkManager.IsHost`/`IsClient` correctos. |
| Un jugador Host; sin servidor dedicado | `CreateSessionAsync` + `StartRelayNetworkAsync` inicia Host; no hay build de servidor. | Clases 09/10 | `SessionService` | Inspeccionar roles; no existe escena/build de dedicated server. |
| Dos equipos de dos (4 total) | `MaxPlayers = 4`; `TeamId` Azul/Rojo; máximo 2 por equipo. | Clase 07; enunciado | `PlayerNetwork`, `LobbyManager` | Cuatro instancias; 2/2; el quinto es rechazado. |
| Sistema de equipos | Asignación con validación y auto-balance; colores, spawns y friendly fire. | Clase 07; Unidad 1 | `TeamId`, `PlayerNetwork`, `LobbyManager`, `MatchManager` | Elegir equipo; tercero rechazado; colores y spawns correctos. |
| Bandera central | `FlagNetwork` in-scene en el centro; estados `AtCenter`, `Carried`, `Dropped`, `Returning`. | Unidad 1 (diseño); diseño propio | `FlagNetwork`, `FlagController` | La bandera se ve en el centro; el estado inicial es `AtCenter`. |
| Tomar, llevar, capturar y devolver | Pickup por proximidad (radio 1,5 m, sin trigger); sigue al portador; captura por radio de 3 m en la base propia; retorno a los 15 s. | Diseño propio; Unidad 1 | `FlagNetwork`, `FlagController`, `CaptureZone`, `FlagAnchor` | Probar cada transición; HUD y posición consistentes (T17–T22). |
| Disparo / stun | Hitscan de 8 m, 1,8 s, cooldown 2,5 s; validación en servidor; sin daño letal. | Clase 08 (latencia); diseño propio | `StunWeapon`, `PlayerStun`, `PlayerNetwork` | Enemigo a 5 m se aturde; a 10 m no; compañero no; cooldown respetado. |
| Temporizador de ronda | `RoundEndServerTime` server-write; clientes calculan restante; 300 s. | Unidad 1; diseño propio | `MatchManager`, `ArenaHUD` | El timer coincide en las cuatro instancias; llega a 0 (T24). |
| Condición de victoria y derrota | Primero a 3 capturas o más capturas al terminar; `Result` server-write. | Unidad 1; diseño propio | `MatchManager`, `ResultUI` | Llegar a 3; ver “Ganó Azul/Rojo” en todas (T23/T27). |
| Empate | Si el tiempo termina con capturas iguales, `RoundResult.Draw`. | Unidad 1; diseño propio | `MatchManager`, `ResultUI` | Dejar terminar el tiempo igualado; ver “Empate” en todas (T24). |
| Escena de menú principal | `MainMenu.unity` con crear/unir/salir. | Clases 04/09 | `MainMenuUI`, `GameBootstrapper` | Abrir el juego; botones y estados funcionan. |
| Escena de lobby prepartida | `Lobby.unity` con 4 slots, código, equipos y ready. | Clases 09/10 | `LobbyManager`, `LobbyController`, `LobbyPlayerSlotUI` | Cuatro jugadores ven slots, código y equipos. |
| Escena principal de juego | `Arena.unity` con arena, bases, bandera, spawns y HUD. | Clases 04/10 | `MatchManager`, `FlagNetwork`, `ArenaHUD` | Cargar la arena; gameplay visible. |
| Transiciones sincronizadas con NGO | `NetworkManager.SceneManager.LoadScene` en el servidor; clientes siguen; `OnLoadEventCompleted`. | Clase 04; Clase 10; Unidad 2 | `LobbyManager`, `MatchManager`, `NetworkSceneLoader` | Menú→Lobby→Arena→Menú en Host y clientes; sin `SceneManager.LoadScene` en el flujo. |
| Interfaz para volver al menú | Botón en `ResultUI` (Host); NGO carga `MainMenu`; limpieza de sesión. | Clase 10; enunciado | `ResultUI`, `MatchManager`, `SessionService` | Host vuelve; clientes siguen; se puede crear otra sala (T25/T26). |
| Unity Lobby | Sessions usa Lobby; propiedades de sesión y roster. | Clases 09/10; Unidad 3 | `SessionService`, `LobbyController` | La sala aparece; el roster y el código son correctos. |
| Unity Relay | `IHostSessionNetwork.StartRelayNetworkAsync` tras crear la sesión; sin allocation manual. | Clases 09/10; Unidad 3 | `SessionService` | Clientes conectan por Relay; el transporte usa el allocation. |
| Multiplayer Services SDK | `com.unity.services.multiplayer@2.5.1`; namespace `Unity.Services.Multiplayer`. | Clases 09/10; Unidad 3 | `SessionService`, `UgsAuthService` | Paquete en manifest; namespace usado; compila. |
| Sessions API: crear, código, unirse, Relay | `CreateSessionAsync`, `session.Code`, `JoinSessionByCodeAsync`, `AsHost`, `Network.StartRelayNetworkAsync`. | Clases 09/10 | `SessionService` | Host crea; muestra código; cliente se une; Relay inicia. |
| No usar la integración vieja de Lobby + Relay | No se usan `Unity.Services.Lobbies` ni `Unity.Services.Relay` por separado. | Clases 09/10; Unidad 3 (histórico) | `SessionService` | Búsqueda de código: sin APIs viejas; flujo por Sessions. |
| RPCs con propósito de gameplay | Input, equipo, ready, inicio, stun, efectos y retorno. | Clases 05/06; Unidad 2 | `PlayerNetwork`, `StunWeapon`, `LobbyManager`, `MatchManager` | Network Profiler muestra RPCs; las acciones funcionan. |
| NetworkVariables solo para estado justificado | Team, ready, nombre, stun, cooldown, bandera, scores, timer, fase y resultado. | Clase 06; Unidad 2 | `PlayerNetwork`, `FlagNetwork`, `MatchManager` | Valores sincronizados; permisos server-write; revisar catálogo 7.3. |
| `AnticipatedNetworkTransform` | En `Player.prefab`; `Reanticipate`; estado autoritativo del servidor. | Clase 08; Unidad 2 | `Player.prefab`, `PlayerMotor`, `PlayerReconciliation` | Movimiento local responsivo; correcciones bajo latencia. |
| Anticipación del lado del cliente | Owner aplica input local y `AnticipateState`; envía samples al servidor. | Clase 08 | `PlayerMotor`, `PlayerInputReader`, `InputBuffer` | Con 100 ms, el movimiento local es inmediato. |
| Reconciliación correspondiente | Buffer, tick confirmado, replay, umbral y `Smooth` en `OnReanticipate`. | Clase 08 | `InputBuffer`, `PlayerReconciliation` | Network Simulator; comparar estado local/servidor; sin rubber-banding grave. |
| Explicar que `AnticipatedNetworkTransform` no reconcilia solo | Sección 7.5 y 7.10; el componente solo anticipa/suaviza; la reconciliación es propia. | Clase 08; docs NGO | `PlayerReconciliation`, `registro-decisiones.md` | Defensa oral y recorrido de código. |
| Autoridad del servidor | Todas las NetworkVariables de gameplay son server-write; RPCs validados; servidor posee bandera, scores y timer. | Unidad 1; Clase 07 | Todos los scripts de red | Un cliente no puede cambiar equipo/score/bandera; el servidor rechaza RPCs inválidos. |
| Estado relevante sincronizado | Matriz de replicación; transform, NetworkVariables y RPCs. | Unidad 2; Clases 05–08 | Ver sección 7 | Cuatro instancias muestran el mismo estado. |
| Cambios de escena para todos | Misma implementación que la fila de transiciones; probar todas las transiciones. | Clase 04/10 | `LobbyManager`, `MatchManager` | Todos cargan la misma escena; los in-scene objects spawnean. |
| Equipos y bandera autoritativos | Servidor asigna equipos y decide pickup/drop/captura; clientes solo piden. | Unidad 1; diseño propio | `LobbyManager`, `FlagController`, `PlayerNetwork` | Intentos inválidos del cliente rechazados; estado consistente. |
| Victoria, derrota y empate consistentes | El servidor calcula una vez y replica `Result`; la UI lee. | Unidad 1 | `MatchManager`, `ResultUI` | Cuatro instancias muestran el mismo resultado (T23/T24). |
| Anticipación y reconciliación reales | Prueba con Network Simulator; replay y correcciones visibles. | Clase 08; Clase 13 | `PlayerReconciliation` | 100 ms/5 %; observar corrección; capturas. |
| Sessions + Lobby + Relay con jugadores reales | Cuatro instancias con perfiles distintos; sesión privada por código. | Clases 09/10/12/13 | `SessionService`, `UgsAuthService` | Cuatro instancias conectan; partida 2v2 completa. |
| Cuatro instancias reales y configuración manual | Build + editor; `-ugsProfile`; ventana; MPPM opcional. | Clases 12/13; enunciado | Builds, `GameBootstrapper` | Ejecutar cuatro; todas conectan; pasos documentados. |
| Código modular y separado | Carpetas/namespaces: Core, Infrastructure, Network, Lobby, Game, Player, Flag, Combat, UI. | Unidad 2; enunciado | Todos los scripts | Revisión de código; dependencias en una dirección; sin scripts gigantes. |
| Identificadores y comentarios en inglés | Nombres de clases/métodos/campos en inglés; UI en español. | Enunciado | Todos los scripts | Revisión de código; textos de UI. |
| Diferenciar implementado, probado y pendiente | Estados en este documento y en `registro-decisiones.md`; no afirmar pruebas no ejecutadas. | Enunciado | Documentación | Revisar el documento después de cada etapa. |
| `registro-decisiones.md` | Se crea en E2; se actualiza por etapa; base del guion. | Enunciado; Clase 13 | `registro-decisiones.md` | Archivo existe; entradas por etapa y evidencia. |
| Defensa de 10 minutos | 7 min técnicos + 3 min de demo; evidencia de profiling. | Clase 13; enunciado | `registro-decisiones.md`, video | Ensayo cronometrado; video grabado. |
| Evidencia de profiling de red | Network Profiler y Unity Profiler; capturas de 30 s. | Clase 13; Unidad 4 | Multiplayer Tools, Profiler | Capturas y logs en la entrega. |
| Configuración manual de Unity y UGS | Checklist de la sección 5.7. | Clases 04/09/12/13 | Dashboard, Project Settings, prefabs, build | Seguir la checklist; el proyecto funciona desde cero. |
| Proyecto de ejemplo de la cátedra | No fue provisto; no es bloqueante. | Enunciado | N/A | Confirmación del usuario; se usa el material disponible. |
| No inventar contenido de la materia | Cada requisito cita clase/unidad; lo que es diseño propio se declara. | Enunciado | Este documento; sección 13 | Revisar citas y bibliografía. |
| No escribir código antes de la aprobación | Etapa 1 solo produce este documento; no se crean scripts ni se instalan paquetes. | Enunciado | N/A | `git status`; revisar que no haya código nuevo. |
| Preservar el proyecto existente | No se toca `SampleScene` ni assets URP; se agregan escenas y scripts nuevos. | Enunciado | N/A | `git diff`; no se borran archivos existentes. |

### 13.1. Trazabilidad de reglas de trabajo

| Regla | Cómo se cumple | Verificación |
|---|---|---|
| Explicar decisiones importantes antes de implementar | Este documento y `registro-decisiones.md`. | Revisión antes de cada etapa. |
| Comparar alternativas y recomendar | Sección 0.2, 5.2, 8.3 y 12.1. | Decisión registrada con justificación. |
| Verificar APIs en la versión instalada | Sección 5.8; docs oficiales citadas. | Revisión de firmas al compilar. |
| Investigar errores antes de parchear | Cada etapa tiene diagnóstico y plan de contingencia. | Log de decisiones. |
| No modificar sistemas que funcionan | Las etapas son incrementales; no se reescribe lo aprobado sin motivo. | Regresión por etapa. |
| Informar archivos creados/modificados | Al final de cada etapa se lista el cambio. | `git status` y resumen. |
| Indicar configuración manual | Sección 5.7 y pasos por etapa. | Checklist ejecutada. |
| No afirmar pruebas no ejecutadas | Estados `[Planificado]`/`[Probado]`. | Evidencia por prueba. |

---

## 14. Plan de pruebas y evidencia

### 14.1. Estrategia por niveles

| Nivel | Cuándo | Qué prueba | Instancias | Criterio |
|---|---|---|---|---|
| N0 — Compilación | Cada cambio | Que el proyecto compile sin errores ni warnings nuevos. | 0 | Consola limpia; build reproducible. |
| N1 — Humo local | Fin de cada etapa | Que la escena arranque y el flujo básico no arroje excepciones. | 1 | Sin errores en consola. |
| N2 — Dos instancias | E1 en adelante | Sesión, Relay, escena sincronizada, player object. | 2 (editor + build) | Ambos ven el mismo estado. |
| N3 — Cuatro instancias | E2 en adelante | Equipos 2/2, partida completa, resultado. | 4 | Comportamiento consistente. |
| N4 — Red degradada | E3, E4, E5, E7 | Anticipación, reconciliación, stun y bandera con latencia/pérdida. | 4 | Sin rupturas de estado; correcciones suaves. |
| N5 — Regresión | Fin de cada etapa | Que lo anterior siga funcionando. | 2–4 | La matriz mínima vuelve a pasar. |

### 14.2. Entornos de prueba

- **Editor:** Unity `6000.3.17f1`, perfil de Authentication `editor`; se usa como Host con `Play` desde `MainMenu` (`GameBootstrapper` resuelve el perfil solo).
- **Builds:** Windows 64-bit en `Builds/Captura2v2/Captura2v2.exe`, ejecutadas con `-ugsProfile v1|v2|v3` (un perfil UGS por instancia) y ventana de ~1296x759. El perfil `v4` queda libre para una corrida de cuatro builds.
- **Build Development:** `Builds/Captura2v2Dev/Captura2v2.exe`, generada con `Development Build`; solo se usa para leer los contadores del Profiler. No es el entregable.
- **Red real:** misma máquina con Relay (el tráfico sale a UGS); las pruebas de E2–E6 usaron 1 Host y 3 clientes build simultáneos.
- **Red simulada:** `NetworkSimulator` de Multiplayer Tools con los presets de la sección 7.9.
- **Opcional:** `Multiplayer Play Mode` para iterar rápido; no reemplaza la prueba con builds.

### 14.3. Matriz de pruebas mínimas

> **Estado:** las pruebas ejecutadas figuran como `[Probado]` con su evidencia; las demás siguen `[Planificado]` y pasan a `[Pendiente]` si aparece un bloqueo con motivo.

| ID | Etapa | Precondición | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|---|
| T01 | E0 | Paquetes instalados | Abrir el proyecto y compilar | Sin errores; versiones correctas en `manifest.json` | [Probado] - `Logs/build-windows.log` (compilación y build exitosos) |
| T02 | E0 | Build de Windows | Ejecutar el `.exe` | Abre `MainMenu`; sin errores en `Player.log` | [Probado] — `Builds/Captura2v2/Captura2v2.exe`; `Player.log` con `[MainMenuUI]` |
| T03 | E1 | UGS habilitado | Host crea sesión | Se crea `IHostSession`; Relay inicia; carga `Lobby` | [Probado] — `Logs/host4.log`: sesión `TDDNC8`, Relay `Started`, `Loaded 'Lobby'` |
| T04 | E1 | Host en lobby | Cliente ingresa el código | Cliente entra; ve la misma escena; recibe player object | [Probado] — `Logs/clientA-C.log`; 4 ventanas con el mismo roster (`Logs/evidence/four-pid*.png`) |
| T05 | E1 | Sala con 4 | Quinto intento de unión | Rechazado con motivo; no se rompe la sala | [Probado] — `Logs/t05-extra.log`: `session is full`; Host conserva 4/4 (`Logs/t05-host.log`) |
| T06 | E1 | Cliente en lobby | Cliente sale | Slot liberado; UI actualizada; sin excepciones | [Probado] — `Logs/t06-clientA.log`; Host pasa a 3/4 (`Logs/evidence/t06-host-after-client-left.png`) |
| T07 | E2 | 4 jugadores | Elegir equipos y ready | 2/2; tercero en un equipo rechazado; ready visible | [Probado] — `Logs/e2r-host.log`; lobby 4/4 2/2 4 listos (`Logs/evidence/e2r-lobby-final.png`) |
| T08 | E2 | 4 jugadores, 2/2, ready | Host inicia | Las 4 instancias cargan `Arena`; spawns por equipo | [Probado] — `Logs/e2f-host.log`: `Loaded 'Arena'`, spawns Blue/Red; `Logs/evidence/e2f-*-arena.png` |
| T09 | E2/E3 | En arena | Mover a los 4 | Cada jugador se ve en la posición correcta | [Probado] — `Logs/e3l-host.log`, `Logs/e3l-clientA\|B\|C.log`; las cuatro vistas convergen al terminar la caminata; `Logs/evidence/e3l-*-moving.png` |
| T10 | E3 | 4 jugadores | Mover con 0 ms | Movimiento fluido; host sin doble movimiento | [Probado] — `Logs/e3l-*` y `Logs/e3m-*`: `corrections=0 snaps=0`; el Host avanza una sola vez |
| T11 | E3 | 4 jugadores | Mover con 100 ms / 5 % | Movimiento local inmediato; correcciones suaves | [Probado] — `Logs/e3m-clientB.log`: `Corrected 0,270 m`, `smoothing finished`; 0 snaps; converge |
| T12 | E3 | 4 jugadores | Mover con 200 ms / 10 % | Sin rubber-banding grave; estado converge | [Probado] — `Logs/e3m-clientC.log`: 2 correcciones de 0,27–0,40 m, 0 snaps; las cuatro vistas terminan en ±19,13 |
| T13 | E4 | 2 enemigos a 5 m | Disparar stun | El objetivo queda aturdido 1,8 s en las 4 instancias | [Probado] — `Logs/e4c-host.log`: `stunned=True rem=1,40`; el aturdido no puede moverse (`Logs/e4c-clientA.log`: `moved 0,00 m`); `Logs/evidence/e4c-*-stun.png` |
| T14 | E4 | Enemigo a 10 m | Disparar stun | Sin efecto; el servidor rechaza por rango | [Probado] — `Logs/e4c-host.log`: cuatro disparos desde 28 m, `missed (no target within 8 m)` |
| T15 | E4 | Compañero de equipo | Disparar stun | Sin efecto; el servidor rechaza por equipo | [Probado] — `Logs/e4c-host.log`: `rejected: client N is a teammate`; nadie quedó aturdido |
| T16 | E4 | Cooldown activo | Disparar dos veces | El segundo disparo se rechaza hasta cumplir 2,5 s | [Probado] — `Logs/e4c-host.log`: `rejected: cooldown (2,35 s)` en las cuatro instancias |
| T17 | E5 | Bandera en el centro | Un jugador la toca | Estado `Carried`; el portador la ve sobre `FlagAnchor` | [Probado] — `Logs/e5d-host.log`: `state=Carried carrier=0`, portador a 0,30 m del ancla; las cuatro instancias lo ven (`Logs/e5d-clientA\|B\|C.log`); `Logs/evidence/e5b-host-carried.png`. |
| T18 | E5 | Un jugador lleva la bandera | Entrar en la base de su propio equipo | Captura; +1 al equipo; bandera vuelve al centro | [Probado] — `Logs/e5d-host.log`: `Capture for Blue. Score blue=1 red=0.`; reset a `AtCenter`; `Logs/evidence/e5d-host-capturebanner.png` (`¡AZUL captura!`). |
| T19 | E5 | Portador | Recibir stun | Suelta la bandera; estado `Dropped`; timer 15 s | [Probado] — `Logs/e5d-host.log`: `dropReason=carrier stunned`, `returnIn=14,91`; posición en el portador. |
| T20 | E5 | Bandera en el piso | Esperar 15 s sin tomarla | Vuelve al centro; estado `AtCenter` | [Probado] — `Logs/e5d-host.log`: `T20 returned after 15 s ... state=AtCenter`; las cuatro instancias observan `Returning → AtCenter`. |
| T21 | E5 | Bandera en el piso | Tomarla antes de 15 s | Se cancela el retorno; estado `Carried` | [Probado] — `Logs/e5d-host.log`: `state=Carried carrier=3`, `returnIn=-`; espera de 600 ms sin retorno. |
| T22 | E5 | Portador | Desconectarse | La bandera se suelta en su última posición | [Probado] — `Logs/e5d-host.log`: `dropReason=carrier disconnected or despawned`, timer 15 s; `Logs/e5a-host.log`. |
| T23 | E6 | Partida en curso | Un equipo llega a 3 | `Phase = Finished`; `Result` correcto en las 4 | [Probado] — `Logs/e6a-host.log`, `Logs/e6h-host.log`: `Round finished (capture limit). Result=BlueWin score blue=3 red=0`; clientes `phase=Finished result=BlueWin`; `Logs/evidence/e6h-*-result.png`. |
| T24 | E6 | Partida en curso | Dejar terminar el tiempo igualado | `Result = Draw` en las 4 | [Probado] — `Logs/e6b-host.log`: `time expired with a tie`, `Result=Draw`; las cuatro instancias lo ven; `Logs/evidence/e6b-host-timer.png` y `e6b-host-draw.png`. |
| T25 | E6 | Partida terminada | Host vuelve al menú | Cursor libre; las 4 cargan `MainMenu`; sesión eliminada | [Probado] — `Logs/e6h-host.log`: `T25 returned to MainMenu. Session=cleared`; clientes `Scene=MainMenu`; `Logs/evidence/e6h-*-rehost.png`. Regresión 2026-12-14: `Logs/t25-host.log` → `T25 result screen: cursor lockState=None visible=True` y retorno completado. |
| T26 | E6 | Tras volver al menú | Crear una sala nueva | Flujo completo vuelve a funcionar | [Probado] — `Logs/e6g-host.log`: `T26 new room ready. code=MTLTWK scene=Lobby`; `e6h` repitió con `KFHRLR`; `Logs/evidence/e6g-host-rehost.png` muestra el lobby nuevo; se corrigió el estado pegado de `LobbyManager` detectado en `e6a`. Regresión 2026-12-14: `Logs/t25-host.log` abrió `CWMTW7`. |
| T27 | E6 | Partida en curso | Se va un cliente | Su jugador desaparece; se suelta la bandera si la llevaba | [Probado] — `Logs/e6c-host.log`: `T27 client left and flag dropped ... players=2v1 flag=Dropped`; el equipo vacío cierra la ronda con `Result=BlueWin`. |
| T28 | E6 | Partida en curso | Se va el Host | Sesión termina; clientes vuelven al menú con mensaje | [Probado] — `Logs/e6f-clientA\|B\|C.log`: `Unexpected disconnect. Returning to MainMenu`, `Scene=MainMenu`, mensaje visible en `Logs/evidence/e6f-clientA-host-left.png`. |
| T29 | E7 | Build final | Medir con Network Profiler 30 s | Ancho de banda dentro del presupuesto estimado | [Probado] — Host Development + 3 builds Release con los cuatro jugadores caminando: `518.672 B / 30 s = 16,88 KiB/s`, **5,63 KiB/s por par** (objetivo < 10); NetworkVariable 18.092 B (3,5 %). Host en Editor: 4,58 KiB/s por par. `Logs/e7i-host.log`, `Logs/e7h-host.log`, `Logs/evidence/e7i-host-profile.png`. |
| T30 | E7 | Build final | Medir CPU/GC con Unity Profiler | Sin allocaciones por frame en `Update` | [Probado con observación] — Development: `1.985.684 B` de GC en 30 s (**1.103 B/frame** promedio, pico 112.688 B) y 16,67 ms/frame a 60 fps; se eliminaron las allocaciones propias de los `Update` (HUD, registro, cámara), pero el residuo de NGO/instrumentación no es cero. Captura: `Logs/profiles/e7-host.data`. `Logs/e7i-host.log`. |

### 14.4. Pruebas de autoridad (cliente no impone estado)

| ID | Intento del cliente | Resultado esperado | Estado |
|---|---|---|---|
| A01 | Escribir `Team` o `IsReady` localmente | El valor no cambia en otros clientes; el servidor lo sobrescribe | [Probado] — `Logs/e7h-clienta\|b\|c.log`: NGO responde `Write permissions (Server) ... not allowed!`; el Host conserva el mismo equipo/ready antes y después (`Logs/e7h-host.log`, `Logs/e7k-host.log`). |
| A02 | Invocar `SetReadyRpc` fuera de la fase de lobby | Rechazado; sin cambio de estado | [Probado] — `Logs/e7h-host.log`, `Logs/e7k-host.log`: tres `Ready request from client N rejected outside the lobby.`; en los clientes `A02 after 1.5 s: ready=True unchanged=True`. |
| A03 | Unirse a un equipo lleno | Rechazado con motivo | [Probado] — `Logs/e2r-host.log`: `Team Blue is full. Request rejected.`; el jugador conserva su equipo. |
| A04 | Enviar `FireStunRpc` con origen lejano o dirección inválida | Rechazado; sin stun | [Probado] — `Logs/e4c-host.log`: origen forjado a 50 m, `rejected: origin 49,80–50,20 m away from the player`; sin stun. |
| A05 | Iniciar la partida desde un cliente que no es Host | Rechazado; la escena no cambia | [Probado] — `Logs/e2r-clientC.log`: `Solo el Host puede iniciar la partida.`, resultado `False`. |
| A06 | Llamar a `LoadScene` desde un cliente | No existe esa ruta; el cliente solo sigue al servidor | [Probado] — `Logs/e6h-clientA.log`: `Only the server can load networked scenes`, `A06 client scene-load denied=True`; mismo resultado en `Logs/e6a-clientC.log` y `Logs/e6f-clientA\|B\|C.log`. |

### 14.5. Evidencia a guardar

- Captura de consola limpia por etapa.
- Captura de las cuatro instancias en `Lobby` y en `Arena`.
- Captura del resultado (victoria, derrota y empate) y del countdown: `Logs/evidence/e6h-*-countdown.png`, `e6h-*-result.png`, `e6b-host-timer.png`, `e6b-host-draw.png`.
- Captura del retorno y de la sala nueva: `Logs/evidence/e6g-host-rehost.png` (lobby nuevo con código); captura del cliente cuando se cae el Host: `e6f-clientA-host-left.png`.
- Captura de `NetworkSimulator` configurado y del comportamiento observado.
- Captura de `Network Profiler` y `Unity Profiler`: `Logs/evidence/e7b-*-profile.png` (Editor), `e7c-host-profile.png` y `e7i-host-profile.png` (Development), `Logs/profiles/e7-host.data`.
- Logs de E7 con las cuatro instancias: `Logs/e7h-*.log` (Editor + 3 builds), `Logs/e7i-*.log` (Development + 3 builds), `Logs/e7k-*.log` (regresión de movimiento y autoridad), `Logs/e7l-*.log` (regresión con 100 ms/5 % y 200 ms/10 %).
- Log de cada sesión de prueba con fecha, perfil e ID.
- Entradas en `registro-decisiones.md` con el ID de prueba y el resultado.

### 14.6. Criterios de salida globales

El proyecto se considera listo para la defensa cuando:

1. Las pruebas T01–T30 y A01–A06 están ejecutadas y marcadas `[Probado]`, o las que falten están justificadas como `[Pendiente]` con impacto declarado.
2. La partida completa se ejecutó con cuatro instancias reales al menos una vez sin errores bloqueantes.
3. La anticipación y la reconciliación se observaron bajo latencia simulada y quedaron documentadas.
4. El retorno al menú y la creación de una nueva sala funcionan sin reiniciar la aplicación.
5. `registro-decisiones.md` está completo y el guion de 10 minutos está ensayado.
6. El build final abre, conecta y permite jugar una partida completa.

> **Estado al 2026-12-13:** los criterios 1–4 y 6 están cumplidos; el registro está completo y el guion está escrito. El ensayo cronometrado y el video quedan como acción de grabación.

---

## 15. Cronograma estimado

| Semana | Etapa | Entregable | Riesgo principal |
|---|---|---|---|
| 1 | E0 y E1 | Proyecto configurado; dos instancias conectadas por sesión | Permisos de UGS y perfiles de Authentication |
| 2 | E2 | Lobby 2/2 y transición a la arena | Sincronización de escena y player objects |
| 2–3 | E3 | Movimiento con anticipación y reconciliación | No determinismo del `CharacterController` |
| 3 | E4 | Stun autoritativo | Validación de RPCs y cooldown |
| 4 | E5 | Bandera completa | Seguimiento de la bandera y drops |
| 4–5 | E6 | Ronda, resultado y retorno | Limpieza de sesión y reconexión |
| 5 | E7 | Pruebas, profiling, video y defensa | Tiempo de ejecución de las 4 instancias |

El cronograma es una estimación de trabajo, no una promesa de fechas. Si una etapa se atrasa, se avisa antes de mover el alcance.

---

## 16. Referencias y fuentes

### 16.1. Material de la materia

- `MATERIA MULTIJUGADOR.pdf` y su copia editable `materia multijugador.docx` (Unidades 1–4).
- Transcripciones de clases 01–13 en `Transcripciones/` (la clase 14 no está en el material).
- En particular: `clase-04` (NGO y escenas), `clase-05` y `clase-06` (RPCs y NetworkVariables), `clase-07` (equipos), `clase-08` (`AnticipatedNetworkTransform` y reconciliación), `clase-09` y `clase-10` (Sessions, Lobby y Relay), `clase-12` y `clase-13` (pruebas, profiling y examen).

### 16.2. Documentación oficial consultada

- Netcode for GameObjects 2.14.0 — `NetworkManager`, `NetworkSceneManager`, `NetworkVariable<T>`, `RpcAttribute`, `AnticipatedNetworkTransform`, `NetworkTransform`, `ConnectionApprovalResponse`.
  - `https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.14/api/Unity.Netcode.NetworkManager.html`
  - `https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.14/api/Unity.Netcode.AnticipatedNetworkTransform.html`
- Multiplayer Services 2.5.1 — `IMultiplayerService`, `SessionOptions`, `ISession`, `IHostSession`, `IHostSessionNetwork`, `RelayNetworkOptions`.
  - `https://docs.unity3d.com/Packages/com.unity.services.multiplayer@2.5/api/Unity.Services.Multiplayer.IMultiplayerService.html`
  - `https://docs.unity3d.com/Packages/com.unity.services.multiplayer@2.5/api/Unity.Services.Multiplayer.SessionOptions.html`
  - `https://docs.unity3d.com/Packages/com.unity.services.multiplayer@2.5/api/Unity.Services.Multiplayer.SessionOptionsExtensions.html`
- Unity Authentication 3.9.1 — `AuthenticationService`, `SwitchProfile`, `SignInAnonymouslyAsync`.
- Multiplayer Tools 2.2.12 — Network Simulator y Network Profiler.

Las URLs se consultaron el 2026-12-09 contra la documentación de las versiones indicadas. Antes de implementar cada API se vuelve a verificar contra el paquete efectivamente instalado.

### 16.3. Aclaración sobre contenido propio

La mecánica exacta de captura de bandera con estas reglas (bandera central, captura en base propia, drop por stun y retorno a los 15 s) es una decisión de diseño de este proyecto. No se presenta como un ejemplo textual de la cátedra. Lo que sí proviene del material son los conceptos de topología, autoridad, RPCs, NetworkVariables, anticipación, reconciliación, Sessions, Lobby, Relay y pruebas con latencia.

---

## 17. Aprobación y próximo paso

### 17.1. Checklist de aprobación

- [ ] El alcance de la sección 0.4 es el correcto (sin servidor dedicado, sin host migration, sin persistencia, sin bots).
- [ ] Las reglas de la sección 8 son las definitivas (stun 1,8 s, cooldown 2,5 s, ronda 300 s, primero a 3, retorno 15 s).
- [ ] La arquitectura de las secciones 3–7 es aceptable (lobby como escena de red, `CharacterController`, reconciliación por ticks).
- [ ] El plan de etapas de la sección 10 es viable para el tiempo disponible.
- [ ] Los datos pendientes de la sección 12.2 están respondidos o se aceptan las propuestas.
- [ ] Se autoriza modificar `Packages/manifest.json` y crear los archivos de la Etapa 2.

### 17.2. Qué pasa después de la aprobación

1. Responder las preguntas abiertas de la sección 12.2 que afecten la implementación.
2. Crear `registro-decisiones.md` con las decisiones ya tomadas.
3. Ejecutar la Etapa 0: instalar paquetes, crear carpetas y escenas vacías, configurar build.
4. Ejecutar la Etapa 1: autenticación, sesión, Relay, aprobación de conexión y lobby sincronizado.
5. Informar al final de cada etapa qué se implementó, qué se probó y qué quedó pendiente, con evidencia.

### 17.3. Declaración de estado

- **Implementado:** únicamente este documento de planificación.
- **Probado:** nada del juego; no se ejecutó ninguna prueba de gameplay.
- **Pendiente:** todo el desarrollo, las pruebas con cuatro instancias y el video de defensa.

No se escribirá código ni se instalarán paquetes hasta recibir la aprobación explícita de este documento.
