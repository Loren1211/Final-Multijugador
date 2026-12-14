# Registro de decisiones — Proyecto Final Multijugador

**Proyecto:** Captura de bandera 2v2  
**Carpeta:** `E:\Unity\Final Multijugador`  
**Unity:** `6000.3.17f1` (revision `cf0352b38e81`)  
**Documento de planificación:** `planificacion-proyecto-final.md`  
**Inicio del registro:** 2026-12-09

> Este archivo es la memoria técnica del proyecto y la base del guion de defensa.
> Se actualiza al cerrar cada etapa. No se marca nada como probado sin evidencia.

---

## 1. Cómo leer este registro

| Estado | Significado |
|---|---|
| **Decidido** | La decisión está tomada y justificada; todavía puede no estar implementada. |
| **Implementado** | El código existe y compila. |
| **Probado** | La prueba se ejecutó y hay evidencia (captura, log o paso reproducible). |
| **Pendiente** | Todavía no se hizo o no se pudo verificar. |

Una decisión puede estar **Decidida** y **Pendiente** al mismo tiempo: significa que se resolvió el “qué”, pero falta el “hecho”.

---

## 2. Decisiones de diseño confirmadas por el usuario

| Tema | Decisión | Estado | Fuente |
|---|---|---|---|
| Perspectiva | Tercera persona, cámara detrás del personaje. | Decidido | Consulta previa a la planificación |
| Combate | Stun hitscan de corto alcance; sin vida, muerte ni respawn. | Decidido | Consulta previa |
| Bandera | Bandera central; se toma, se lleva y se captura en la base propia. | Decidido | Consulta previa |
| Bandera soltada | Queda en el piso y vuelve al centro a los 15 s. | Decidido | Consulta previa |
| Ronda | 5 minutos o primero a 3 capturas. | Decidido | Consulta previa |
| Empate | Si el tiempo termina igualado en capturas. | Decidido | Consulta previa |
| Equipos | Elección del jugador con auto-balance; máximo 2 por equipo. | Decidido | Consulta previa |
| Arte | Primitivas y graybox URP; materiales Azul/Rojo. | Decidido | Consulta previa |
| Acceso UGS | El usuario tiene acceso al dashboard de Unity Cloud. | Decidido | Consulta previa |
| Alcance | Sin servidor dedicado, sin host migration, sin persistencia, sin bots. | Decidido | `planificacion-proyecto-final.md`, sección 0.4 |

---

## 3. Decisiones técnicas y alternativas descartadas

### 3.1. Infraestructura: Sessions, no la API vieja

- **Decisión:** usar el SDK unificado `com.unity.services.multiplayer` con la Sessions API.
- **Por qué:** es lo que se vio en las clases 09 y 10; el enunciado lo exige explícitamente.
- **Alternativa descartada:** `Unity.Services.Lobbies` + `Unity.Services.Relay` por separado, que aparece en la Unidad 3 como flujo histórico.
- **Consecuencia:** el código de infraestructura no usa `LobbyService` ni `RelayService` directamente.

### 3.2. Relay: arranque explícito

- **Decisión:** crear la sesión sin `WithRelayNetwork()` y llamar a `IHostSessionNetwork.StartRelayNetworkAsync(RelayNetworkOptions.Default)` antes de cargar el lobby.
- **Por qué:** reproduce el flujo de la Clase 10 y permite controlar el momento exacto en que NGO queda disponible.
- **Alternativa descartada:** `SessionOptions.WithRelayNetwork()`, que inicia Relay automáticamente al crear la sesión.
- **Riesgo evitado:** llamar a `StartRelayNetworkAsync` después de `WithRelayNetwork()` produce un error de “network already started”.

### 3.3. Escenas: NGO para todo el flujo con sesión

- **Decisión:** `MainMenu` se carga localmente al arrancar; `MainMenu → Lobby → Arena → MainMenu` se hace con `NetworkManager.SceneManager.LoadScene` desde el servidor.
- **Por qué:** el enunciado prohíbe `SceneManager.LoadScene` suelto en cada cliente y pide transiciones sincronizadas.
- **Excepción documentada:** si un cliente ya fue desconectado y no puede recibir la escena, cae a `MainMenu` localmente para no quedar colgado.
- **Consecuencia:** el lobby es una escena de red, no una pantalla local.

### 3.4. Lobby con estado en NGO

- **Decisión:** equipo, ready y nombre viven en `NetworkVariable` de `PlayerNetwork`, con escritura del servidor.
- **Por qué:** el lobby ya es una escena de red y el servidor debe validar cupos, balance e inicio.
- **Alternativa descartada:** usar solo propiedades de sesión para equipos y ready; obligaría a duplicar validaciones y a mezclar infraestructura con gameplay.

### 3.5. Movimiento: `CharacterController`

- **Decisión:** movimiento kinemático con `CharacterController`, gravedad simple y salto.
- **Por qué:** es estable para tercera persona en graybox y no requiere `Rigidbody`.
- **Limitación aceptada:** no es determinista entre plataformas; la reconciliación usa umbral y suavizado.
- **Alternativa descartada:** `Rigidbody` con físicas; más difícil de predecir y de reconciliar en este alcance.

### 3.6. Anticipación y reconciliación: dos capas separadas

- **Decisión:** `AnticipatedNetworkTransform` para la anticipación visual del jugador local y `PlayerReconciliation` para el buffer, replay y corrección.
- **Por qué:** el componente de NGO **no** implementa reconciliación completa; no guarda historial de inputs ni re-simula.
- **Cómo se defiende:** se muestran ambas capas por separado y se explica que `OnReanticipate` es el punto de enganche, no la reconciliación en sí.
- **Limitación aceptada:** no hay rollback determinista ni lag compensation con rewind.

### 3.7. Stun: hitscan, no proyectil

- **Decisión:** raycast de 8 m, stun de 1,8 s, cooldown de 2,5 s, validado en el servidor.
- **Por qué:** menos sistemas que un proyectil y suficiente para el alcance.
- **Limitación aceptada:** a latencia alta el impacto se resuelve contra la posición actual del servidor, sin rewind.

### 3.8. Bandera: seguimiento sin parenting

- **Decisión:** la bandera no se parenta al jugador; el servidor la mueve con un offset sobre `FlagAnchor` y `NetworkTransform` replica.
- **Por qué:** evita problemas de reparenting, escala y desconexión.
- **Alternativa descartada:** `TrySetParent` al portador; se deja solo como plan de contingencia.

### 3.9. Autoridad y confianza

- **Decisión:** todas las `NetworkVariable` de gameplay son server-write; los clientes solo envían intención por RPC.
- **Por qué:** el enunciado exige que un cliente no pueda cambiar estado ajeno.
- **Limitación declarada:** el Host es jugador y servidor; no hay anti-cheat fuerte ni servidor dedicado. Se acepta el modelo de la materia.

### 3.10. Paquetes y versiones
| Paquete | Versión | Motivo |
|---|---|---|
| `com.unity.netcode.gameobjects` | `2.14.0` | NGO, requerido por el enunciado. |
| `com.unity.services.multiplayer` | `2.5.1` | Sessions, Lobby y Relay unificados. |
| `com.unity.multiplayer.tools` | `2.2.12` | Network Simulator y Network Profiler. |
| `com.unity.inputsystem` | `1.19.0` | Ya instalado; el proyecto usa el Input System nuevo. |

`com.unity.services.authentication` y `com.unity.transport` llegan como dependencias; no se fijan a mano salvo que Unity lo requiera.

**Nota de instalación (2026-12-09):** el registro de Unity descargó correctamente Multiplayer Services y Multiplayer Tools, pero abortó de forma repetida el tarball de NGO 2.14.0 (`Error: aborted`), que pesa ~100,6 MB. La descarga directa por HTTPS sí funcionó y el `package.json` interno confirma `"version": "2.14.0"`. Para no degradar la versión pedida, el mismo tarball oficial se instaló como dependencia local:

```json
"com.unity.netcode.gameobjects": "file:com.unity.netcode.gameobjects-2.14.0.tgz"
```

El archivo vive en `Packages/com.unity.netcode.gameobjects-2.14.0.tgz` y `packages-lock.json` lo registra con `"source": "local-tarball"`. No es un cambio de versión ni un reemplazo de NGO; es una vía de instalación soportada por Unity para evitar el fallo de descarga del CDN. Si en otra máquina el registro funciona, se puede volver a `"2.14.0"` sin tocar el código.

### 3.11. Reconciliación sobre `CharacterController`

- **Decisión:** el `CharacterController` es la fuente de verdad de la posición del jugador. Todo cambio autoritativo (teleport de arena, corrección suavizada, snap) desactiva y reactiva el controlador para que su cápsula interna se sincronice con `transform.position`.
- **Por qué:** en E3 se reprodujo un bug intermitente en el que una instancia quedaba en `(0, -100,09, 0)` mientras el servidor la veía en el spawn. `NetworkTransform` escribía el transform, pero el siguiente `Move()` partía de la cápsula vieja y pisaba el teleport.
- **Cómo se aplica:**
  - Teleport/snap: `ApplyAuthoritativeTeleport` desactiva el controlador, aplica el estado con `AnticipateState`, lo reactiva y reinicia la velocidad vertical.
  - Corrección entre 0,25 m y 2,5 m: `Smooth` sobre el transform con el controlador desactivado; la predicción se pausa 0,1 s para no enviar inputs de ticks que el cliente no simuló y luego el controlador se reactiva sobre la posición suavizada.
- **Costo aceptado:** una pausa de predicción de 0,1 s por corrección; en las pruebas fue de 1–2 correcciones por partida incluso a 400 ms, así que no afecta la sensación general.
- **Alternativa descartada:** suavizar un hijo visual manteniendo el controlador como raíz; se descartó para no duplicar la representación de posición y porque el plan pide usar `Smooth` en `OnReanticipate`.

### 3.12. Ajustes de E3 respecto del plan

| Tema | Plan | Implementación | Motivo |
|---|---|---|---|
| `Interpolate` del `AnticipatedNetworkTransform` | `true` | `false` | El componente copia la bandera del estado recibido; el suavizado de remotos se hace explícitamente con `Smooth`. |
| Radio del `CharacterController` | 0,4 | 0,35 | Mejor encaje en el graybox; sin impacto de jugabilidad. |
| Colisión jugador-jugador | No especificada | Desactivada (`Physics.IgnoreLayerCollision`) | No hay bloqueo corporal; la interacción es el stun. Evita empujes no autoritativos. |
| Simulación antes del spawn | No especificada | Bloqueada por `ArenaReady` | Evita predecir gravedad en el spawn fuera del mapa. |
| Umbral de corrección | 0,01 m² | 0,25 m | Absorbe el desfase de un tick entre el transform y `LastProcessedTick`; evita correcciones falsas en LAN. |

### 3.13. Stun: validación y presentación

- **Decisión:** el cliente solo propone el disparo; el servidor valida y aplica. `StunWeapon` envía `origin` y `direction`; el servidor comprueba escena, cooldown, dirección unitaria, origen a ≤1 m del pecho (0,9 m), alcance de 8 m, línea de visión y equipo antes de tocar `PlayerStun`.
- **Detección:** `Physics.SphereCastAll` de radio 0,2 m ordenado por distancia; se ignora el propio jugador; un obstáculo corta el disparo; un compañero lo corta sin aturdir.
- **Estado:** `IsStunned` y `StunEndServerTime` son `NetworkVariable` de escritura del servidor. El cliente no puede adelantar ni cancelar el stun; `PlayerReconciliation` deja de predecir y de enviar inputs mientras dura.
- **Presentación:** tracer local inmediato para el tirador, `StunEffectRpc` a todos con el resultado confirmado, hit marker solo para el tirador y overlay con contador para el aturdido.
- **Material del tracer:** asset `Assets/Materials/StunTracer.mat` referenciado por el prefab, para que el shader no se elimine del build por no estar en uso.
- **Pendiente declarado:** el gate por fase `Playing` se agrega en E6 con `MatchManager`; el soltar la bandera al recibir stun se conecta en E5.

### 3.14. Bandera: estado autoritativo, seguimiento y velocidad del portador

- **Decisión:** la bandera es un `NetworkObject` in-scene con `NetworkTransform` común (`Interpolate = true`), no un prefab spawneado ni un hijo del portador. El servidor la mueve siguiendo `FlagAnchor` con un offset de 0,30 m; al soltarse queda a 0,45 m del piso con 65° de inclinación. No parentar evita relaciones padre/hijo obsoletas ante teleport o desconexión.
- **Máquina de estados:** `FlagController` corre solo en el servidor y decide `AtCenter → Carried → Dropped → Returning → AtCenter`, más `Captured` como evento. El cliente nunca llama pickup/drop/capture; solo lee `FlagNetwork` y la posición replicada.
- **Captura:** `CaptureZone` es una comprobación de radio (3 m) sin trigger ni física; el servidor la evalúa y `MatchManager` suma una sola vez. El HUD y el banner leen `BlueCaptures`/`RedCaptures` y `PlayFlagEventRpc`.
- **Timer de retorno:** vive en `FlagNetwork.ReturnAtServerTime` (server-write). El HUD calcula el restante con `NetworkManager.ServerTime.Time`; no se replica un contador por frame.
- **Velocidad del portador:** `PlayerReconciliation` usa `PlayerSpeed * 0.9` (5,4 m/s) cuando el estado replicado indica que ese jugador lleva la bandera. `InputSample.Speed` guarda la velocidad con la que se predijo cada muestra para que el replay del servidor no mezcle tramos con y sin bandera.
- **Rendimiento:** la búsqueda de pickup se limita a 10 Hz y `FlagController` cachea la referencia del portador, invalidándola cuando el objeto deja de estar spawneado.
- **Prueba:** `-autoFlagSuite` usa teleports del servidor (mismo camino que `ArenaBootstrap`, solo test) para forzar T17–T22 de forma determinista; `-autoFlagWatch` registra el estado replicado en las otras instancias. Este hook no es una ruta de gameplay.

### 3.15. Ronda, resultado y retorno al menú

- **Decisión:** `MatchManager` es la única autoridad de la fase y del resultado. `MatchPhase` (`Waiting/Countdown/Playing/Finished`) y `RoundResult` (`None/BlueWin/RedWin/Draw`) se replican como `NetworkVariable` de escritura del servidor.
- **Inicio:** el countdown de 3 s arranca solo cuando la escena es `Arena` y los 4 jugadores tienen `ArenaReady`; después la ronda dura 5 minutos. Se publican `CountdownEndServerTime` y `RoundEndServerTime`; cada cliente calcula el restante con `NetworkManager.ServerTime.Time`, sin replicar un contador por frame.
- **Fin:** gana el primero en llegar a 3 capturas. Si expira el tiempo, gana el que tiene más capturas y empatan si están igualados. Si un equipo queda sin jugadores, gana el otro; si ambos quedan vacíos, es empate. Al terminar, la bandera vuelve al centro.
- **Gates de fase:** movimiento, stun y bandera solo se aceptan en `Playing`; el servidor vuelve a comprobar la fase antes de simular o aplicar cada acción, y el cliente no puede iniciar, extender ni cerrar la ronda.
- **Resultado y retorno:** `ResultUI` lee fase/resultado y muestra victoria, derrota o empate según el equipo local. Solo el Host ve el botón **Volver al menú**; llama a `NetworkFlow.LeaveGameAsync()`, que marca `IsLeaving`, carga `MainMenu` por NGO y luego elimina la sesión. Los clientes siguen la escena y limpian su sesión. No hay rematch ni pausa.
- **Caída del Host:** `SessionLifetimeWatcher` vive en el bootstrap persistente. Ante una desconexión inesperada de un cliente o una falla de transporte, limpia la sesión local y carga `MainMenu` localmente con un mensaje; `NetworkFlow.IsLeaving` evita que una salida intencional dispare ese camino. No hay host migration: es una limitación declarada.
- **Prueba:** `-autoMatchSuite` fuerza 3 capturas, el retorno y una sala nueva; `-autoDrawSuite` usa `-autoRoundSeconds` para un empate por tiempo; `-autoLeaveSuite` desconecta al portador y luego al último jugador de un equipo; `-autoMatchWatch` registra fase/resultado/escena en los clientes y comprueba A06. Son hooks de test, no rutas de gameplay.
- **Bug encontrado y corregido:** en la primera corrida de retorno (`e6a`), `LobbyManager.IsStarting` quedaba en `true` y la sala nueva se veía como “Iniciando partida…”. Se resetea ese estado al abrir la escena `Lobby`; `e6h` confirmó el flujo completo con código nuevo.

### 3.16. E7: medición, presupuesto de red y allocations

- **Decisión:** medir con dos configuraciones porque cumplen funciones distintas. El **Host en el Editor** permite guardar la captura del Unity Profiler (`ProfilerDriver.SaveProfile`) y leer los contadores del módulo Network Profiler. El **Host Development** da números limpios de GC/CPU a 60 fps estables; las builds Release no emiten contadores (`ENABLE_PROFILER` no está definido) y solo generan tráfico. Los números que se informan como definitivos son los del build Development.
- **Contadores:** `RuntimeMetricsProbe` usa `ProfilerRecorder` sobre las mismas categorías que muestra Multiplayer Tools: `Total Bytes Sent/Received`, `Rpc Bytes`, `Network Variable Bytes`, `GC Allocated In Frame` y `Main Thread`. No se inventan valores cuando el contador no está disponible: se registra `counterAvailable=False`.
- **Presupuesto:** la estimación de diseño era < 10 KB/s por cliente. La primera medición (`e7a`) dio 36,35 KiB/s totales (12,12 por par) y obligó a optimizar. Con el build final (`e7i`), 16,88 KiB/s totales y **5,63 KiB/s por par** con los cuatro jugadores caminando; el Host en Editor repitió 4,58 por par (`e7h`).
- **Optimizaciones aplicadas:**
  - tope de **60 fps** (`Application.targetFrameRate`, VSync apagado): el sistema de anticipación de NGO emite un ping/pong por frame y el Editor corría a más de 150 fps;
  - `UseHalfFloatPrecision` en el transform del jugador;
  - `UseUnreliableDeltas` y rotación solo en Y (el personaje no se inclina ni rueda); NGO resincroniza un eje completo cada segundo y ante pérdida, y el siguiente estado corrige el hueco. La bandera sigue con `NetworkTransform` confiable y sin comprimir porque cambia poco y no debe quedar desincronizada;
  - `PlayerRegistry` con caché invalidada por spawn/despawn, HUD que solo reformatea cuando cambia el valor mostrado y cámara que compara el índice de escena en lugar de `Scene.name`.
- **Trade-off declarado:** a 60 fps el paso de predicción es mayor que en E3 (que corrió sin tope). En la regresión de 6 s (`e7m`) aparecen correcciones de 0,27–0,40 m incluso en el cliente sin simulador, y al empujar 6 s contra la pared (`e7k`/`e7l`) llegan hasta 1 m. Siempre están por debajo del umbral de snap (2,5 m), se suavizan en 0,1 s y terminaron con **0 snaps**. Se priorizó el presupuesto de red; el comportamiento sigue siendo estable.
- **GC:** el build Development midió 1.985.684 B en 30 s (**1.103 B/frame** promedio, pico 112.688 B). Se eliminaron las allocaciones propias de los `Update` de gameplay; el residuo proviene de NGO y de la instrumentación de medición. **No se alcanzó cero absoluto** y así se declara en T30.
- **Autoridad A01/A02:** las escrituras locales de `Team`/`IsReady` las bloquea NGO (`Write permissions (Server) ... not allowed!`). Para A02 se corrigió el orden de validación en `SetReadyServerRpc`: primero se comprueba que la escena sea `Lobby` y después la existencia de `LobbyManager`, para que el Host registre el rechazo en lugar de fallar en silencio.
- **Corrida de medición:** se lanza 1 Host (Editor o build Development) y 3 builds Release con perfiles UGS distintos; cada instancia se inicia a mano. El build Development se genera desde Build Settings con Development Build; el Release sigue siendo el entregable.

---

## 4. Bitácora por etapa

### Etapa 1 — Planificación

- **Fecha:** 2026-12-09.
- **Estado:** completada y aprobada por el usuario.
- **Entregable:** `planificacion-proyecto-final.md`.
- **Probado:** nada de gameplay; solo revisión documental.
- **Observación:** no se escribió código ni se instalaron paquetes en esta etapa.

### Etapa 0 — Base del proyecto

- **Fecha de inicio y cierre:** 2026-12-09.
- **Objetivo:** paquetes, carpetas, escenas base, `NetworkRoot`, build settings, tags/layers e input asset.
- **Estado:** completada.
- **Implementado:**
  - Paquetes fijados: NGO `2.14.0`, Multiplayer Services `2.5.1`, Multiplayer Tools `2.2.12`, Input System `1.19.0`.
  - Estructura `Assets/Scripts/{Core,Infrastructure,Network,Lobby,Game,Player,Flag,Combat,UI,Debug}`.
  - `MainMenu.unity`, `Lobby.unity` y `Arena.unity` con UI placeholder, cámara, luz y `EventSystem` + `InputSystemUIInputModule`.
  - `Assets/Prefabs/Network/NetworkRoot.prefab` con `NetworkManager` y `UnityTransport`; tick rate 30, scene management y connection approval activos.
  - `Assets/Input/PlayerControls.inputactions` con `Move`, `Look`, `Jump` y `Fire` (JSON válido).
  - Tags `Flag`; capas `Player`, `Ground`, `Flag`, `StunHit`.
  - Build settings en orden `MainMenu`, `Lobby`, `Arena`.
  - Escenas, prefab, input y build settings serializados directamente en el proyecto.
- **Probado:**
  - T01: el proyecto abrió y compiló sin errores; la build Windows x64 terminó con código de salida 0. Evidencia: `Logs/build-windows.log`.
  - T02: build Windows x64 con código de salida 0. Evidencia: `Builds/Captura2v2/Captura2v2.exe`.
  - T02 (apertura): el `.exe` se mantuvo en ejecución, `MainMenu` quedó visible y `Player.log` no registró excepciones. Evidencia: `%USERPROFILE%\AppData\LocalLow\Lorenzo\Captura 2v2\Player.log`.
- **Pendiente:**
  - Probar clics reales de los botones en Play mode (la UI existe; el flujo se cablea en E1).
  - Habilitar/verificar Authentication anónima, Lobby y Relay en el dashboard de UGS antes de E1.
  - Prueba con cuatro instancias (corresponde a E1/E2/E7). **Cumplido** en E1–E7.

### Etapa E1 — Autenticación, sesiones, Relay y lobby NGO

- **Fecha de inicio y cierre:** 2026-12-09 / 2026-12-10.
- **Objetivo:** autenticación anónima, creación/unión de sesión por código, Relay, aprobación de conexión y lobby sincronizado con cuatro jugadores.
- **Estado:** completada y probada con instancias reales.
- **Implementado:**
  - `UgsAuthService`: inicialización de Unity Services, perfil por instancia y sign-in anónimo.
  - `SessionService`: creación de sesión privada de 4, arranque explícito de Relay con `StartRelayNetworkAsync`, unión por código, desbloqueo, salida y borrado.
  - `ConnectionPayload` y `ConnectionApprovalService`: aprobación del lado servidor, límite de 4, versión de protocolo, nombre visible único y spawn del player object.
  - `GameBootstrapper`: instancia única, `DontDestroyOnLoad`, perfil `-ugsProfile`, autenticación idempotente y preparación del payload.
  - `NetworkFlow`: secuencia Host/Join/Leave compartida por menú y lobby.
  - `NetworkSceneLoader`: carga de `Lobby` y `MainMenu` solo desde el servidor con `OnLoadEventCompleted`.
  - `PlayerNetwork` + `PlayerRegistry`: nombre y equipo como `NetworkVariable` de escritura del servidor; roster observable por la UI.
  - `MainMenuUI` y `LobbyUI`: nombre, código, crear/unir, estado, slots y salida.
  - `DebugFlowDriver`: driver opcional por línea de comandos (`-autoMode host|join`, `-autoCode`, `-autoLeaveAfter`) para pruebas con varias instancias.
  - Prefab del jugador, `NetworkRoot`, inputs y UI del menú/lobby serializados directamente en los assets; el `GlobalObjectIdHash` del prefab queda incluido en el YAML.
- **Probado:**
  - T03: Host crea sesión `TDDNC8`, Relay pasa a `Started`, se aprueba al Host y se carga `Lobby`. Evidencia: `Logs/host4.log`.
  - T04: tres clientes se unen con el mismo código; las cuatro ventanas muestran `Host4 (Host)`, `ClientA`, `ClientB`, `ClientC` y 4/4. Evidencia: `Logs/clientA.log`, `Logs/clientB.log`, `Logs/clientC.log`, `Logs/evidence/four-pid*.png`.
  - T05: un quinto intento recibe `SessionException: session is full`; el Host mantiene sus 4 jugadores. Evidencia: `Logs/t05-extra.log`, `Logs/t05-host.log`.
  - T06: `ClientA` sale; el Host pasa a 3/4 y muestra el slot libre. Evidencia: `Logs/t06-clientA.log`, `Logs/evidence/t06-host-after-client-left.png`.
  - Cierre de sesión: el Host vuelve a `MainMenu` por NGO, borra la sesión y el cliente queda en el menú sin errores de autenticación. Evidencia: `Logs/host-leave2.log`, `Logs/evidence/client-after-host-leave.png`.
- **Pendiente / observaciones:**
  - El cliente registra un aviso no bloqueante al salir: `GameObjectsNetcodeNetworkHandler.StopAsync: Failed to stop session: session was never started`. La sesión se cierra y el slot se libera; se documenta como comportamiento del SDK, no como fallo de la lógica propia.
  - El rechazo por sala llena ocurre primero en Sessions; `ConnectionApprovalService` mantiene además el chequeo de 4 como defensa en profundidad.
  - La UI de equipos, ready e inicio corresponde a E2; los botones ya existen deshabilitados.

### Etapa E2 — Lobby, equipos y transición a la arena

- **Fecha:** 2026-12-10.
- **Objetivo:** cuatro jugadores, equipos 2/2, listo, inicio del Host y carga sincronizada de `Arena` con spawns por equipo.
- **Estado:** completada y probada con cuatro instancias reales.
- **Implementado:**
  - `LobbyManager`: reglas de inicio en el servidor (4 jugadores, 2/2, todos listos, escena `Lobby`), bloqueo de sesión y carga de `Arena` por NGO.
  - `PlayerNetwork`: `RequestTeamServerRpc`, `SetReadyServerRpc`, auto-balance, rechazo de equipo lleno, reset de listo al cambiar de equipo, color del jugador según equipo y equipo/nombre como `NetworkVariable` de escritura del servidor.
  - `LobbyUI`: slots con equipo y estado, botones de equipo, auto, listo, inicio (solo Host) y salida; estado detallado 4/4 · 2/2 · listos.
  - `ArenaBootstrap` + `TeamSpawnPoint`: colocación del lado servidor en `BlueSpawn1/2` y `RedSpawn1/2` con `NetworkTransform.Teleport`.
  - `ArenaHUD`: equipo local en la arena.
  - `NetworkTransform` en el prefab del jugador (E3 lo reemplaza por `AnticipatedNetworkTransform`).
  - `SessionService.LockAsync`: la sala se cierra al iniciar para que nadie entre a partida empezada.
  - Botones y layout del lobby, marcadores de spawn, HUD y cableado del prefab serializados en `Lobby.unity` y `Arena.unity`.
  - `DebugFlowDriver`: `-autoTeam`, `-autoReady`, `-autoStart`, `-autoSwitchTeam` para las pruebas.
- **Probado:**
  - T07: cuatro instancias, equipos 2/2, listos visibles; un intento de pasar a un equipo lleno fue rechazado y el jugador conservó el suyo. Evidencia: `Logs/e2r-host.log`, `Logs/evidence/e2r-lobby-final.png`.
  - T08: el Host inició, la sesión se bloqueó y las cuatro instancias cargaron `Arena`; spawns `BlueSpawn1`, `RedSpawn1`, `RedSpawn2`, `BlueSpawn2`. Evidencia: `Logs/e2f-host.log`, `Logs/evidence/e2f-*-arena.png`.
  - A03: rechazo de equipo lleno con motivo, sin corrupción del roster. Evidencia: `Logs/e2r-host.log`.
  - A05: un cliente intentó iniciar y recibió `Solo el Host puede iniciar la partida.`; la escena no cambió. Evidencia: `Logs/e2r-clientC.log`.
- **Pendiente:**
  - T09 (movimiento y posición correcta al moverse) corresponde a E3; en E2 solo se verifica el spawn.
  - El `NetworkTransform` actual es autoritativo y sin anticipación; la sustitución por `AnticipatedNetworkTransform` es parte de E3.
- **Observaciones:**
  - El Host solo habilita “Iniciar partida” cuando se cumple 4/4, 2/2 y todos listos; el cliente nunca puede iniciar.
  - Los botones de equipo se deshabilitan cuando el equipo está lleno; el servidor vuelve a validar aunque la UI falle.

### Etapa E3 — Movimiento, anticipación y reconciliación

- **Fecha:** 2026-12-10.
- **Objetivo:** movimiento autoritativo fluido con predicción del dueño, cámara de tercera persona y reconciliación real.
- **Estado:** completada y probada con cuatro instancias reales, incluida latencia simulada.
- **Implementado:**
  - `InputSample` (`INetworkSerializable`), `InputBuffer` (historial por tick) y `PlayerInputReader` (Input System, salto/disparo latcheados, hooks de automatización).
  - `PlayerMotor` con `CharacterController`, gravedad, salto, giro y `PredictHorizontal` para el replay.
  - `PlayerCamera` de tercera persona con órbita local, bloqueo de cursor en `Arena` mientras la ronda está en juego (se libera al terminar) y colisión por esfera.
  - `PlayerReconciliation`: predicción por tick, `AnticipateState`, `SubmitInputRpc` no confiable con los últimos 3 samples, cola y catch-up en el servidor, `LastProcessedTick`, replay en `OnReanticipate`, umbral, `Smooth` y snap.
  - `PlayerNetwork`: `LastProcessedTick` (lectura del dueño) y `ArenaReady` (servidor → todos).
  - `ArenaBootstrap`: teleport del lado servidor con el controlador desactivado y activación de `ArenaReady` al completar la carga.
  - `GameBootstrapper`: colisiones jugador-jugador desactivadas.
  - Prefab y escena cableados y serializados; `DebugFlowDriver` con `-autoMove`, `-latency`, `-jitter` y `-loss`.
- **Probado:**
  - T09: las cuatro instancias se movieron y todas las vistas coincidieron al terminar. Evidencia: `Logs/e3l-host.log`, `Logs/e3l-clientA|B|C.log`, `Logs/evidence/e3l-*-moving.png`.
  - T10: sin latencia, `corrections=0 snaps=0` y el Host se movió una sola vez. Evidencia: `Logs/e3l-*`, `Logs/e3m-*`.
  - T11: 100 ms/5 % en `ClientB`: una corrección de 0,27 m suavizada, cero snaps, convergencia. Evidencia: `Logs/e3m-clientB.log`.
  - T12: 200 ms/10 % en `ClientC`: dos correcciones de 0,27–0,40 m, cero snaps, las cuatro vistas terminaron en ±19,13. Evidencia: `Logs/e3m-clientC.log`.
  - Extra: 200 ms/20 ms/2 % (`Logs/e3j-clientC.log`) y 400 ms/60 ms/5 % (`Logs/e3k-clientC.log`) también convergen sin snaps.
  - Regresión del teleport: cuatro corridas consecutivas (`e3f`, `e3i`, `e3j`, `e3k`, `e3l`, `e3m`) con las cuatro instancias apareciendo en su spawn; el fallo de `(0,-100,09,0)` no volvió a aparecer.
- **Pendiente / observaciones:**
  - La pausa de predicción durante el suavizado es una decisión consciente; se defiende como parte de la reconciliación simplificada.
  - El replay no simula colisiones (`PredictHorizontal`); la diferencia queda dentro del umbral en el graybox actual.
  - La prueba con 1 editor + 3 builds quedó pendiente en E3; se ejecutó en E7 (`e7h`, `e7i`).

### Etapa E4 — Stun

- **Fecha:** 2026-12-11.
- **Objetivo:** combate de aturdimiento autoritativo con validación completa en el servidor.
- **Estado:** completada y probada con cuatro instancias reales.
- **Implementado:**
  - `StunWeapon`: hitscan de 8 m con cooldown de 2,5 s, `FireStunRpc` al servidor, validación de escena, tirador aturdido, cooldown, dirección, origen, alcance, LOS y equipo; efectos por `StunEffectRpc` a todos.
  - `PlayerStun`: `IsStunned` y `StunEndServerTime` como `NetworkVariable` de escritura del servidor; expiración en el servidor y `RemainingSeconds` calculado con el reloj sincronizado.
  - `StunTracer`: línea cosmética de corta duración con material propio (`Assets/Materials/StunTracer.mat`).
  - `StunHUD`: overlay rojo, contador `ATURDIDO`, crosshair, hit marker confirmado y aviso de fallo.
  - `PlayerReconciliation`: bloquea predicción e inputs mientras el jugador está aturdido y limpia el buffer al confirmarse el stun.
  - `PlayerCamera`: `AimDirection` y `SetAim` para que el disparo use la dirección real de la cámara; se corrigió la convención de yaw del aim.
  - `DebugFlowDriver`: `-autoStunSuite` ejecuta disparo lejano, acercamiento, disparo en rango, intento de movimiento aturdido, doble disparo, disparo a compañero y origen forjado.
- **Probado:**
  - T13: los cuatro clientes vieron el stun de 1,8 s y los aturdidos no se movieron (`moved 0,00 m`). Evidencia: `Logs/e4c-host.log`, `Logs/e4c-clientA|B|C.log`, `Logs/evidence/e4c-*-stun.png`.
  - T14: disparos desde 28 m sin efecto, `missed (no target within 8 m)`.
  - T15: disparos a compañeros rechazados, `rejected: client N is a teammate`.
  - T16: segundo disparo dentro del cooldown rechazado, `rejected: cooldown (2,35 s)`.
  - A04: origen forjado a 50 m rechazado, `rejected: origin 49,80–50,20 m away from the player`.
  - Regresión: E1–E3 siguen funcionando (misma sesión, lobby, arena, movimiento y reconciliación).
- **Pendiente / observaciones:**
  - Gate por fase `Playing` en E6.
  - El drop de bandera por stun se conecta en E5.
  - Sin lag compensation: el impacto usa la posición autoritativa actual.

### Etapa E5 — Bandera

- **Fecha:** 2026-12-11/12.
- **Objetivo:** captura de bandera completa y autoritativa con cuatro instancias.
- **Estado:** completada y probada con cuatro instancias reales.
- **Implementado:**
  - `FlagNetwork`: `State`, `CarrierClientId`, `CarrierTeam` y `ReturnAtServerTime` como `NetworkVariable` de escritura del servidor; `PlayFlagEventRpc` para los banners.
  - `FlagController`: pickup por proximidad (1,5 m), drop por stun o desconexión, retorno a los 15 s, captura en base propia y reset al centro; todo solo en el servidor.
  - `CaptureZone`: radio de 3 m sin trigger; `MatchManager` suma `BlueCaptures`/`RedCaptures` una sola vez.
  - `FlagVisual`: material neutro en el centro y tinte del equipo que la lleva.
  - `ArenaHUD`: marcador, estado de bandera con contador de retorno y banner de pickup/drop/return/captura.
  - `PlayerReconciliation` + `InputSample.Speed`: velocidad de 5,4 m/s con bandera, predicción del dueño y replay con la velocidad original de cada muestra.
  - Bandera in-scene con hash válido, serializada en `Arena.unity`; `DebugFlowDriver` con la suite `-autoFlagSuite` y el observador `-autoFlagWatch`.
- **Probado:**
  - T17: pickup en el centro; las cuatro instancias vieron `state=Carried carrier=0 team=Blue`. Evidencia: `Logs/e5a-host.log`, `Logs/e5d-host.log`, `Logs/evidence/e5b-host-carried.png`.
  - Velocidad: 5,40 m en 1 s con bandera y offset horizontal de 0,30 m. Evidencia: `Logs/e5d-host.log`.
  - T19: stun al portador → `Dropped`, `carrier stunned`, timer 14,91 s. Evidencia: `Logs/e5d-host.log`.
  - T21: compañero la toma antes del retorno → `Carried carrier=3`, `returnIn=-`, sin retorno tras 600 ms. Evidencia: `Logs/e5d-host.log`.
  - T20: tras 15 s → `Returning → AtCenter` en el centro; observado por las cuatro instancias. Evidencia: `Logs/e5d-host.log`, `Logs/e5d-clientA|B|C.log`.
  - T18: captura → `Score blue=1 red=0`, reset al centro y banner `¡AZUL captura!` en Host y clientes. Evidencia: `Logs/e5d-host.log`, `Logs/evidence/e5d-host-capturebanner.png`, `Logs/evidence/e5d-clientA-capturebanner.png`.
  - T22: desconexión del portador → `Dropped`, `carrier disconnected or despawned`, timer 15 s. Evidencia: `Logs/e5d-host.log`.
  - Regresión: las corridas `e5a`–`e5d` completaron menú, sesión, lobby, arena y todas las transiciones sin excepciones; solo aparece `Relay: not connected` en el cliente desconectado, que es esperado.
- **Pendiente / observaciones:**
  - La posición visual de la bandera en clientes llega interpolada y puede verse desfasada un instante en las transiciones; estado, portador y HUD coinciden.
  - El fin de ronda por 3 capturas o tiempo, el resultado y el retorno al menú se implementaron y probaron en E6 (T23–T28).
  - El gate de bandera durante countdown/finished se conectó con `MatchManager.Phase` en E6.

### Etapa E6 — Ronda, resultado y retorno

- **Fecha:** 2026-12-12.
- **Objetivo:** cerrar el ciclo de partida: countdown, temporizador, fin por capturas o tiempo, resultado, retorno sincronizado y manejo de desconexiones.
- **Estado:** completada y probada con cuatro instancias reales.
- **Implementado:**
  - `MatchPhase` y `RoundResult`; `MatchManager` con `Phase`, `CountdownEndServerTime`, `RoundEndServerTime` y `Result` como `NetworkVariable` de escritura del servidor.
  - Countdown de 3 s al detectar 4 jugadores `ArenaReady` en `Arena`; ronda de 5 minutos; victoria a 3 capturas; empate o ganador por marcador al expirar; victoria por equipo vacío y empate si ambos quedan vacíos.
  - `ArenaHUD` con temporizador de countdown/ronda/fin y ocultamiento del banner de captura al terminar; `ResultUI` con victoria, derrota o empate según el equipo local y botón de retorno solo para el Host.
  - `NetworkFlow.LeaveGameAsync` con `IsLeaving`; retorno por NGO a `MainMenu` y limpieza de sesión; clientes siguen la escena.
  - `SessionLifetimeWatcher` en el bootstrap persistente para la caída inesperada del Host o del transporte, con mensaje en el menú.
  - Gates de `MatchPhase.Playing` en `PlayerReconciliation`, `StunWeapon` y `FlagController`; reset de la bandera al centro al finalizar.
  - Temporizador y panel de resultado serializados en `Arena.unity`; suites `-autoMatchSuite`, `-autoDrawSuite`, `-autoLeaveSuite` y `-autoMatchWatch`.
  - Corrección de `LobbyManager`: el estado `IsStarting` se resetea al abrir `Lobby`, para que una sala nueva creada después de volver al menú no quede bloqueada.
- **Probado:**
  - T23: tres capturas azules → `Round finished (capture limit). Result=BlueWin score blue=3 red=0`; las cuatro instancias vieron `phase=Finished result=BlueWin`. Evidencia: `Logs/e6a-host.log`, `Logs/e6h-host.log`, `Logs/e6h-clientA|B|C.log`, `Logs/evidence/e6h-*-result.png`.
  - T24: ronda corta de 12 s sin capturas → `time expired with a tie`, `Result=Draw`; las cuatro instancias lo vieron y el panel mostró `EMPATE`. Evidencia: `Logs/e6b-host.log`, `Logs/e6b-clientA|B|C.log`, `Logs/evidence/e6b-host-timer.png`, `Logs/evidence/e6b-host-draw.png`.
  - T25: el Host usó el mismo entry point del botón → `T25 returned to MainMenu. Session=cleared`; las cuatro instancias cargaron `MainMenu`. Evidencia: `Logs/e6h-host.log`, `Logs/e6h-clientA|B|C.log`, `Logs/evidence/e6h-*-rehost.png`. Regresión 2026-12-14: `Logs/t25-host.log` (`cursor lockState=None visible=True`).
  - T26: sala nueva desde el mismo proceso → `T26 new room ready. code=MTLTWK scene=Lobby` en `e6g` (`KFHRLR` en `e6h`); evidencia `Logs/e6g-host.log`, `Logs/e6h-host.log`, `Logs/evidence/e6g-host-rehost.png`. Regresión 2026-12-14: `Logs/t25-host.log` (`CWMTW7`).
  - T27: desconexión del portador → jugador eliminado, `flag=Dropped`, `players=2v1`; al desconectar el último rojo, `Round finished (empty team). Result=BlueWin`. Evidencia: `Logs/e6c-host.log`, `Logs/e6c-clientA|B|C.log`.
  - T28: proceso Host terminado en `Playing` → las tres instancias registraron `Unexpected disconnect. Returning to MainMenu.`, limpiaron sesión y volvieron al menú con el mensaje de desconexión. Evidencia: `Logs/e6f-clientA|B|C.log`, `Logs/evidence/e6f-clientA-host-left.png`.
  - A06: un cliente intentó cargar `Arena` → `Only the server can load networked scenes`, `A06 client scene-load denied=True`. Evidencia: `Logs/e6h-clientA.log`, `Logs/e6a-clientC.log`, `Logs/e6f-clientA|B|C.log`.
  - Countdown: `Countdown started: 3,0 s with 4 players`; captura `Logs/evidence/e6h-host-countdown.png`. Temporizador de ronda visible en `Logs/evidence/e6b-host-timer.png`.
  - Build final: `e6h` revalidó T23/T25/T26/A06 con el banner de captura ya oculto al terminar; T24/T27/T28 se ejecutaron en `e6b`/`e6c`/`e6f`, antes de ese ajuste puramente visual.
  - Regresión: `e6a`–`e6h` completaron menú, sesión, lobby, arena, ronda, resultado, retorno y rehost sin excepciones bloqueantes.
- **Pendiente / observaciones:**
  - E7: profiling con Network/Unity Profiler, prueba con 1 editor + 3 builds y ensayo de la defensa. **Cerrado en E7** (2026-12-13); ver la bitácora de E7.
  - Si se cae el Host no hay host migration: el cliente carga `MainMenu` localmente porque ya no tiene NGO; es el fallback declarado.
  - `-autoRoundSeconds` es solo un hook del servidor para el test de empate; el build normal usa 300 s.
  - No hay rematch ni pausa; el retorno al menú es la única salida ordenada.

### Etapa E7 — Validación, profiling y defensa

- **Fecha de cierre:** 2026-12-13.
- **Estado:** completada en su parte técnica; quedan el ensayo cronometrado y el video, que requieren grabación humana.
- **Objetivo:** demostrar con evidencia que el build final funciona con cuatro instancias reales, que el estado es autoritativo y que el costo de red/CPU está medido.
- **Implementado:**
  - `RuntimeMetricsProbe` (contadores del Network Profiler, GC y main thread; captura del Unity Profiler en el Editor; overlay de 60 s).
  - `DebugFlowDriver` con `-autoAuthoritySuite`, `-autoProfileSuite` y `-latency`; `-autoMove` ya existía de E3.
  - Build Development generada desde Build Settings (Development Build) para leer los contadores; el Release sigue siendo el entregable.
  - Corrida manual de cuatro instancias (1 Host + 3 builds), con perfiles UGS distintos y captura de ventanas desde el sistema operativo.
  - Tope de 60 fps, compresión half-float, deltas no confiables, rotación solo en Y y eliminación de allocaciones por frame en HUD/registro/cámara.
  - Corrección del orden de validación de `SetReadyServerRpc` (escena antes que `LobbyManager`) para que A02 quede registrado por el Host.
- **Probado (2026-12-13):**
  - **T29 — ancho de banda:** Host Development + 3 builds Release, cuatro jugadores caminando 30 s. Enviados 518.672 B (16,88 KiB/s); **5,63 KiB/s por par** (objetivo < 10); NetworkVariable 18.092 B (3,5 %); RPC 0 B. El Host en Editor midió 505.912 B en 36 s (13,74 KiB/s; 4,58 por par). Evidencia: `Logs/e7i-host.log`, `Logs/e7h-host.log`, `Logs/evidence/e7i-host-profile.png`.
  - **T30 — CPU/GC:** el Host Development midió 1.985.684 B de GC en 30 s (**1.103 B/frame** promedio; pico 112.688 B) y 16,67 ms/frame a 60 fps. La captura del Unity Profiler quedó en `Logs/profiles/e7-host.data` (801.234.960 B). El Editor midió 140.662 B/frame porque la captura del Profiler contamina la medición; por eso no se usa ese número. Evidencia: `Logs/e7i-host.log`, `Logs/e7h-host.log`.
  - **A01:** las tres builds intentaron escribir `Team` e `IsReady` localmente; NGO respondió `Write permissions (Server) for this client instance is not allowed!`, los valores locales no cambiaron y el Host conservó el mismo estado antes y después. Evidencia: `Logs/e7h-clienta|b|c.log`, `Logs/e7h-host.log`, `Logs/e7k-*.log`.
  - **A02:** las tres builds invocaron `SetReadyServerRpc` desde `Arena`; el Host registró tres `Ready request from client N rejected outside the lobby.` y los clientes quedaron `ready=True unchanged=True`. Evidencia: `Logs/e7h-host.log`, `Logs/e7k-host.log`.
  - **Regresión de movimiento:** `e7m` caminó 6 s (la misma duración que E3) con las cuatro instancias sobre el build final: Host `corrections=0 snaps=0`; clientes con 1–2 correcciones de 0,27–0,40 m y 0 snaps. Las cuatro instancias terminaron en ±19,13 y no hubo excepciones. Evidencia: `Logs/e7m-*.log`.
  - **Regresión de latencia:** `e7m` aplicó Network Simulator a los clientes (B: 100 ms/5 %, C: 200 ms/10 %). B: 2 correcciones (0,27–0,40 m); C: 1 corrección (0,27 m); **0 snaps**; posiciones finales iguales al Host. Evidencia: `Logs/e7m-clientb|c.log`.
  - **Corrida larga:** `e7k`/`e7l` caminaron 12 s; los 6 s extra empujando contra la pared del fondo produjeron correcciones de hasta 1 m, suavizadas y sin snaps. Se usa `e7m` para comparar con E3 y la corrida larga como prueba de estrés.
  - **Escenario de defensa:** 1 Editor + 3 builds (`e7h`) y 1 build Development + 3 builds (`e7i`), con cuatro perfiles UGS distintos, funcionaron sin errores bloqueantes.
- **Pendiente:**
  - Ensayo cronometrado del guion (sección 7) y grabación del video de 10 minutos.
  - No se agregaron SFX; el pulido de E7 fue de UI y legibilidad.
- **Observaciones:**
  - Los contadores de red solo existen con `ENABLE_PROFILER`; las builds Release no los emiten. El valor “por par” es el egreso total del Host dividido por sus tres pares; el egreso de cada cliente hacia el Host es menor y no se midió por separado.
  - Con el tope de 60 fps el paso de predicción es mayor que en E3; las correcciones de hasta 1 m son el costo visible de haber bajado el tráfico de anticipación. Nunca se llegó al umbral de snap (2,5 m).
  - La primera corrida de A02 (`e7a`) no mostró el rechazo porque `LobbyManager.Instance` era nulo en `Arena` y el método salía antes de registrar nada; se invirtió el orden de las comprobaciones.

---

## 5. Evidencia de pruebas

| ID | Fecha | Prueba | Resultado | Evidencia |
|---|---|---|---|---|
| T01 | 2026-12-09 | Abrir el proyecto y compilar | Aprobado | `Logs/build-windows.log`: compilación y build Windows x64 sin errores, exit code 0. |
| T02 | 2026-12-09 | Build Windows x64 y apertura del `.exe` | Aprobado | `Builds/Captura2v2/Captura2v2.exe`; `Player.log` sin excepciones y `MainMenu` visible. |
| T03 | 2026-12-10 | Host crea sesión, inicia Relay y carga `Lobby` | Aprobado | `Logs/host4.log`: `Sala abierta. Código: TDDNC8`, `Relay iniciado. Red: Started`, `Loaded 'Lobby'`. |
| T04 | 2026-12-10 | Tres clientes se unen por código a la sesión del Host | Aprobado | `Logs/clientA.log`, `Logs/clientB.log`, `Logs/clientC.log`; `Logs/evidence/four-pid*.png` con el mismo roster 4/4. |
| T05 | 2026-12-10 | Quinto intento de unión a una sala de 4 | Aprobado | `Logs/t05-extra.log`: `SessionException: session is full`; `Logs/t05-host.log` conserva 4 jugadores. |
| T06 | 2026-12-10 | Un cliente sale del lobby | Aprobado | `Logs/t06-clientA.log`; Host en 3/4 (`Logs/evidence/t06-host-after-client-left.png`). |
| T07 | 2026-12-10 | Cuatro instancias eligen equipos 2/2 y se marcan listas; un jugador intenta un equipo lleno | Aprobado | `Logs/e2r-host.log`; `Logs/evidence/e2r-lobby-final.png` (4/4, 2/2, 4 listos). |
| T08 | 2026-12-10 | El Host inicia con 4/4, 2/2 y todos listos | Aprobado | `Logs/e2f-host.log`: `Loaded 'Arena'` y cuatro spawns; `Logs/evidence/e2f-*-arena.png`. |
| T09 | 2026-12-10 | Las cuatro instancias se mueven en la arena | Aprobado | `Logs/e3l-host.log`, `Logs/e3l-clientA\|B\|C.log`; las cuatro vistas convergen; `Logs/evidence/e3l-*-moving.png`. |
| T10 | 2026-12-10 | Movimiento sin latencia (0 ms) | Aprobado | `Logs/e3l-*` y `Logs/e3m-*`: `corrections=0 snaps=0`; el Host avanza una sola vez. |
| T11 | 2026-12-10 | Movimiento con 100 ms / 5 % en un cliente | Aprobado | `Logs/e3m-clientB.log`: `Corrected 0,270 m`, `smoothing finished`; 0 snaps. |
| T12 | 2026-12-10 | Movimiento con 200 ms / 10 % en un cliente | Aprobado | `Logs/e3m-clientC.log`: dos correcciones de 0,27–0,40 m, 0 snaps; las cuatro vistas terminan en ±19,13. |
| T13 | 2026-12-11 | Stun a un enemigo a ~4 m con cuatro instancias | Aprobado | `Logs/e4c-host.log`: `stunned=True rem=1,40`; aturdido inmóvil (`Logs/e4c-clientA.log`: `moved 0,00 m`); `Logs/evidence/e4c-*-stun.png`. |
| T14 | 2026-12-11 | Stun desde los spawns (28 m) | Aprobado | `Logs/e4c-host.log`: `missed (no target within 8 m)` en los cuatro disparos. |
| T15 | 2026-12-11 | Stun a un compañero de equipo | Aprobado | `Logs/e4c-host.log`: `rejected: client N is a teammate`; sin stun. |
| T16 | 2026-12-11 | Dos disparos dentro del cooldown | Aprobado | `Logs/e4c-host.log`: `rejected: cooldown (2,35 s)` en las cuatro instancias. |
| T17 | 2026-12-11 | Pickup de la bandera en el centro | Aprobado | `Logs/e5d-host.log`: `state=Carried carrier=0`; las cuatro instancias lo ven; `Logs/evidence/e5b-host-carried.png`. |
| T18 | 2026-12-12 | Captura en la base propia | Aprobado | `Logs/e5d-host.log`: `Capture for Blue. Score blue=1 red=0.`; `Logs/evidence/e5d-host-capturebanner.png` (`¡AZUL captura!`). |
| T19 | 2026-12-12 | Drop de la bandera por stun | Aprobado | `Logs/e5d-host.log`: `dropReason=carrier stunned`, `returnIn=14,91`; posición sobre el portador. |
| T20 | 2026-12-12 | Retorno de la bandera a los 15 s | Aprobado | `Logs/e5d-host.log`: `T20 returned after 15 s ... state=AtCenter`; las cuatro instancias observan el retorno. |
| T21 | 2026-12-12 | Pickup antes de que expire el retorno | Aprobado | `Logs/e5d-host.log`: `state=Carried carrier=3`, `returnIn=-`; sin retorno tras 600 ms. |
| T22 | 2026-12-12 | Desconexión del portador | Aprobado | `Logs/e5d-host.log`: `carrier disconnected or despawned`, timer 15 s; `Logs/e5a-host.log`. |
| T23 | 2026-12-12 | Tres capturas azules cierran la ronda | Aprobado | `Logs/e6h-host.log`: `Round finished (capture limit). Result=BlueWin score blue=3 red=0`; clientes `phase=Finished result=BlueWin`; `Logs/evidence/e6h-*-result.png`. |
| T24 | 2026-12-12 | Empate por expiración del tiempo | Aprobado | `Logs/e6b-host.log`: `time expired with a tie`, `Result=Draw`; `Logs/evidence/e6b-host-timer.png`, `e6b-host-draw.png`. |
| T25 | 2026-12-12 | Retorno sincronizado al menú | Aprobado | `Logs/e6h-host.log`: `T25 returned to MainMenu. Session=cleared`; clientes `Scene=MainMenu`; `Logs/evidence/e6h-*-rehost.png`. |
| T26 | 2026-12-12 | Sala nueva tras el retorno | Aprobado | `Logs/e6g-host.log`: `T26 new room ready. code=MTLTWK scene=Lobby`; `e6h` repitió con `KFHRLR`; `Logs/evidence/e6g-host-rehost.png`; se corrigió el estado pegado de `LobbyManager` visto en `e6a`. |
| T27 | 2026-12-12 | Cliente se va en partida con la bandera y equipo vacío | Aprobado | `Logs/e6c-host.log`: `T27 client left and flag dropped ... players=2v1 flag=Dropped`; `T27b empty team finished ... Result=BlueWin`. |
| T28 | 2026-12-12 | Caída del Host en partida | Aprobado | `Logs/e6f-clientA\|B\|C.log`: `Unexpected disconnect. Returning to MainMenu`, `Scene=MainMenu`; `Logs/evidence/e6f-clientA-host-left.png`. |
| T29 | 2026-12-13 | Build final con Network Profiler, 30 s y cuatro jugadores caminando | Aprobado | Host Development + 3 builds: `Logs/e7i-host.log`: 518.672 B (16,88 KiB/s; 5,63 por par); Editor: `Logs/e7h-host.log` (4,58 por par); `Logs/evidence/e7i-host-profile.png`, `e7c-host-profile.png`. |
| T30 | 2026-12-13 | Build final con Unity Profiler: CPU/GC | Aprobado con observación | `Logs/e7i-host.log`: 1.985.684 B de GC (1.103 B/frame, pico 112.688) y 16,67 ms/frame; captura `Logs/profiles/e7-host.data`; quedan allocaciones internas de NGO/instrumentación, no cero absoluto. |
| A01 | 2026-12-13 | Cliente escribe `Team`/`IsReady` localmente | Aprobado | `Logs/e7h-clienta\|b\|c.log`: `Write permissions (Server) ... not allowed!`; estado del Host idéntico antes/después (`Logs/e7h-host.log`, `Logs/e7k-host.log`). |
| A02 | 2026-12-13 | Cliente invoca `SetReadyServerRpc` fuera del lobby | Aprobado | `Logs/e7h-host.log`, `Logs/e7k-host.log`: tres `Ready request from client N rejected outside the lobby.`; clientes `A02 after 1.5 s: ready=True unchanged=True`. |
| A06 | 2026-12-12 | Un cliente intenta cargar una escena de red | Aprobado | `Logs/e6h-clientA.log`: `Only the server can load networked scenes`, `A06 client scene-load denied=True`; mismo resultado en `e6a` y `e6f`. |
| A04 | 2026-12-11 | Disparo con origen forjado a 50 m | Aprobado | `Logs/e4c-host.log`: `rejected: origin 49,80–50,20 m away from the player`. |
| A03 | 2026-12-10 | Un cliente pide un equipo lleno | Aprobado | `Logs/e2r-host.log`: `Team Blue is full. Request rejected.`; el jugador conserva su equipo. |
| A05 | 2026-12-10 | Un cliente intenta iniciar la partida | Aprobado | `Logs/e2r-clientC.log`: `Solo el Host puede iniciar la partida.`; resultado `False`, sin cambio de escena. |

Cuando se ejecute una prueba, se agrega una fila con el ID de la matriz (`T01`, `A01`, etc.), la fecha, el entorno y la ruta de la captura o del log.

---

## 6. Preguntas abiertas

| Pregunta | Impacto | Valor por defecto si no se responde |
|---|---|---|
| ¿La máquina aguanta 1 editor + 3 builds a 1280x720? | Pruebas de cuatro instancias | **Resuelto en E7:** 1 Editor + 3 builds (`e7h`) y 1 build Development + 3 builds (`e7i`) funcionaron a 1296×759 sin errores bloqueantes. |
| ¿Entorno UGS `Development`? | Sesiones y Relay | Usar `Development`. |
| ¿Nombre visible “Captura 2v2”? | UI | Usar “Captura 2v2”. |
| ¿Agregar rematch o pausa? | Alcance | No agregar; queda fuera de alcance. |
| ¿Ruta del proyecto de ejemplo de la cátedra? | Referencia | No es bloqueante; se usa el material disponible. |

---

## 7. Guion de la defensa de 10 minutos

> **Estado:** guion escrito y datos verificados con las corridas de E7 y las regresiones finales `t25`/`t26`. El **ensayo cronometrado y la grabación** quedan pendientes; no se afirma que ya se hicieron.
>
> **Guion completo:** el texto literal, las marcas de tiempo, el mapa de requisitos, el plan de demo/edición y las respuestas están en `guion-video-10-min.md`. Este apartado es el resumen de defensa.

### 7.1. Preparación previa

- Dejar las cuatro instancias listas (1 Editor o build Development + 3 builds Release) con perfiles UGS distintos y las ventanas a 1296×759.
- Tener abiertos `registro-decisiones.md`, `planificacion-proyecto-final.md`, `PlayerReconciliation.cs`, `StunWeapon.cs` y `FlagController.cs`.
- Tener a mano las capturas de `Logs/evidence` y los logs de `Logs/e7h-*`, `e7i-*`, `e7k-*`, `e7l-*` y `e7m-*` por si falla la demo en vivo.
- Regla: si algo no sale en vivo, se muestra la evidencia ya ejecutada y se dice que es evidencia de una corrida anterior. No se inventa un resultado.

### 7.1.1. Corrida manual de cuatro instancias (sin herramientas externas)

1. **Compilar:** `File > Build Settings`, `Windows x64`, escenas `MainMenu`, `Lobby`, `Arena` habilitadas en ese orden. Compilar el Release en `Builds/Captura2v2/`. Opcional: otra compilación con `Development Build` en `Builds/Captura2v2Dev/` para el Profiler.
2. **Host:** abrir el proyecto en el Editor, cargar `Assets/Scenes/MainMenu.unity` y presionar `Play`. Completar el nombre y usar `Crear sala`; anotar el código de 6 caracteres que muestra el lobby.
3. **Clientes:** abrir tres accesos directos al `.exe` Release, cada uno con `-ugsProfile v1`, `v2` y `v3` (más `-screen-width 1296 -screen-height 759 -screen-fullscreen 0`). En cada uno: nombre, pegar el código y `Unirse por código`.
4. **Lobby:** verificar 4/4 jugadores, repartir 2 por equipo con `Equipo azul`/`Equipo rojo` (o `Auto`) y marcar `Listo` en las cuatro ventanas. El Host presiona `Iniciar partida (Host)` cuando el estado diga 4/4, 2/2 y 4 listos.
5. **Partida:** comprobar que las cuatro ventanas cargan `Arena` a la vez y que el countdown de 3 s termina en el mismo instante. Probar movimiento (WASD, mouse, Space), stun (clic izquierdo) y captura de la bandera central.
6. **Resultado:** forzar el final (3 capturas o esperar el temporizador) y verificar que las cuatro pantallas muestran el mismo resultado. Al terminar, el cursor debe quedar visible y la cámara dejar de girar; el Host pulsa `Volver al menú` y los clientes deben seguirlo por NGO.
7. **Profiling:** con los cuatro jugadores caminando, abrir `Window > Analysis > Profiler`, habilitar `NGO Messages` y `NGO Objects`, capturar 30 s y guardar la captura. Si se usa el build Development, conectar el Profiler a esa instancia.
8. **Latencia (opcional):** relanzar cada instancia con `-latency 100 -jitter 20 -loss 5` (se aplica antes de conectar, sin `-autoMode`) o agregar `Network Simulator` a la escena antes de iniciar. El simulador retrasa los paquetes salientes: en el Host se nota en los avatares remotos que ven los clientes; en un cliente se nota en el stun/captura que ese cliente pide. Para ida y vuelta, aplicarlo en ambos. No comparar el movimiento propio, que la anticipación compensa.
9. **Cierre:** volver al menú, crear una sala nueva y confirmar que el flujo se puede repetir sin reiniciar las instancias.

### 7.2. Guion minuto a minuto

| Tiempo | Bloque | Qué mostrás | Qué decís |
|---|---|---|---|
| 0:00–0:30 | Apertura | Título y las cuatro ventanas en el menú | “Captura de bandera 2v2, cuatro jugadores, Host más tres clientes por Relay. El objetivo es llevar la bandera central a la base propia; el stun es la única interacción.” |
| 0:30–1:30 | Topología y autoridad | Diagrama o las cuatro ventanas | “Topología cliente-servidor con Host: el Host es servidor y cliente a la vez. No hay servidor dedicado porque el alcance es un prototipo de cuatro jugadores. Relay transporta, no simula: la autoridad sigue en el Host.” |
| 1:30–2:50 | Sessions, Lobby y Relay | Crear sala en el Host, código, unirse en las tres builds, equipos y ready | “Uso la Sessions API de Multiplayer Services: sesión privada bloqueada, Relay allocation y arranque de NGO. El lobby es una escena de red, así que también la transición Menú → Lobby está sincronizada. El Host valida 4/4, 2/2 y todos listos antes de iniciar.” |
| 2:50–3:50 | Qué se replica | `Team`, `IsReady`, `Phase`, `Result`, bandera; RPCs de input, stun, equipo y retorno | “Las NetworkVariables son solo estado justificado y de escritura del servidor. Los RPCs son acciones: el cliente propone, el servidor valida y decide. Nada de gameplay se escribe desde el cliente.” |
| 3:50–5:20 | Movimiento | Camino en la arena y, si se puede, el código de `PlayerReconciliation` | “El dueño muestrea input a 30 Hz, aplica movimiento local y anticipa con `AnticipatedNetworkTransform`. El servidor devuelve `LastProcessedTick`; el cliente guarda un buffer, descarta lo confirmado, reaplica lo pendiente y compara. Si el error supera 0,25 m, suaviza 0,1 s; si supera 2,5 m, hace snap. **`AnticipatedNetworkTransform` solo anticipa y suaviza: no reconcilia por sí solo.** La reconciliación es `PlayerReconciliation`, con historial de inputs y replay.” |
| 5:20–6:20 | Stun y bandera | Disparar stun a un enemigo; tomar la bandera | “El stun es hitscan de 8 m con cooldown de 2,5 s; el servidor valida origen, rango, línea de visión, equipo y cooldown. La bandera no se parenta: el servidor la sigue desde el ancla del portador, la suelta si lo aturden o se desconecta y la devuelve a los 15 s.” |
| 6:20–7:10 | Ronda, resultado y retorno | Countdown, marcador, resultado, botón del Host | “La ronda dura 5 minutos y gana el primero en llegar a 3 capturas; si el tiempo termina igualado, es empate. El servidor publica `RoundEndServerTime` y el cliente calcula el restante. Al terminar, el cursor se libera y la cámara deja de aceptar look, así que el Host puede pulsar el botón; NGO carga el menú, la sesión se elimina y se puede crear una sala nueva. Si se cae el Host, no hay host migration: el cliente limpia su sesión y vuelve al menú con un mensaje.” |
| 7:10–7:55 | Profiling y autoridad | `Logs/evidence/e7i-host-profile.png` y los logs | “Con el build final y los cuatro jugadores caminando, el Host Development envió 16,88 KiB/s totales: **5,63 KiB/s por par**, dentro del presupuesto de 10. El GC fue de **1.103 B/frame** y 16,67 ms/frame a 60 fps. No llegué a cero allocaciones: el residuo es de NGO y de la instrumentación, y lo declaro. En autoridad, las escrituras locales de `Team` e `IsReady` las rechaza NGO, y `SetReadyServerRpc` desde la arena lo rechaza el servidor.” |
| 7:55–9:40 | Demo | Flujo completo en las cuatro ventanas: menú, sala, lobby, arena, stun, captura, resultado y retorno | “Muestro el flujo completo con cuatro instancias reales: el mismo estado en las cuatro, la captura se acredita una sola vez y el retorno lo sigue el cliente.” |
| 9:40–10:00 | Cierre y límites | Resumen | “Queda fuera de alcance el servidor dedicado, la host migration, el rematch, la pausa y el ranking. La reconciliación es simplificada, no rollback determinista, y el Host sigue siendo confiable. El ensayo y el video son la última tarea de entrega.” |

### 7.3. Frases clave

- “El cliente propone, el servidor decide.”
- “`AnticipatedNetworkTransform` da anticipación visual y reanticipación; la reconciliación la implementa `PlayerReconciliation` con historial de inputs, tick confirmado y replay.”
- “El lobby es una escena de red para que la transición Menú → Lobby también esté sincronizada.”
- “Relay transporta, no simula; la autoridad sigue en el Host.”
- “No hay rollback determinista; hay reconciliación simplificada con umbral y suavizado, y lo digo explícitamente.”
- “El `CharacterController` es dueño de la posición: por eso el teleport y la corrección resincronizan la cápsula interna, no solo el transform.”
- “La bandera no se parenta: el servidor la sigue desde el ancla del portador; soltarla o desconectarse nunca deja un padre obsoleto.”
- “El presupuesto de red se midió, no se estimó: 5,63 KiB/s por par con los cuatro jugadores caminando.”
- “El GC no es cero: es 1,1 KB por frame, y el resto es NGO e instrumentación; prefiero decirlo antes de que lo pregunten.”

### 7.4. Preguntas probables y respuesta corta

| Pregunta | Respuesta |
|---|---|
| ¿Por qué no servidor dedicado? | El enunciado pide Host; el alcance es un prototipo de 4 jugadores. |
| ¿Por qué no Mirror/FishNet/Photon? | El enunciado exige NGO. |
| ¿Qué pasa si se va el Host? | La sesión termina; no hay host migration. `SessionLifetimeWatcher` detecta la caída, limpia la sesión local y devuelve al cliente al menú con un mensaje. Está declarado como limitación. |
| ¿Cómo evitás que un cliente haga trampa? | Server-write en NetworkVariables y validación de RPCs; el Host sigue siendo confiable. A01/A02 lo demuestran. |
| ¿Por qué el lobby es escena de red? | Para sincronizar también esa transición y mantener un solo flujo de escenas. |
| ¿Cómo se sincroniza el timer? | El servidor publica `RoundEndServerTime`; los clientes calculan el restante con `ServerTime.Time`. |
| ¿Qué se anticipa? | Solo el movimiento del jugador local; bandera, stun y puntaje son autoritativos. |
| ¿`AnticipatedNetworkTransform` no reconcilia? | Correcto. El componente interpola/anticipa y avisa la reanticipación; comparar el estado autoritativo con el predicho, reaplicar inputs y decidir corrección o snap es `PlayerReconciliation`. |
| ¿Cómo bajaste el ancho de banda? | Tope de 60 fps (el ping/pong de anticipación es por frame), half-float, deltas no confiables, rotación solo en Y y HUD sin allocations. De 12,12 a 5,63 KiB/s por par. |
| ¿Por qué 60 fps? | Para que el tráfico de anticipación no escale con los fps del monitor. El costo es un paso de predicción mayor: aparecen correcciones de 0,27–0,40 m (hasta 1 m al empujar contra la pared), suavizadas y sin snaps. |
| ¿Por qué deltas no confiables? | El estado de transform se reenvía cada tick y NGO resincroniza; una pérdida se corrige con el siguiente estado. La bandera sí usa entrega confiable porque cambia poco y no debe quedar desincronizada. |
| ¿Por qué no cero GC? | Se eliminaron las allocaciones propias de los `Update`; el residuo de 1,1 KB/frame es de NGO y de la instrumentación de medición. No lo presento como cero. |
| ¿Qué falta? | Técnicamente, nada del alcance obligatorio. Quedan el ensayo cronometrado y el video de 10 minutos; el guion y la evidencia están listos. |

---

## 8. Archivos importantes

| Archivo | Rol |
|---|---|
| `planificacion-proyecto-final.md` | Plan completo y trazabilidad. |
| `registro-decisiones.md` | Este registro. |
| `Packages/manifest.json` | Dependencias del proyecto. |
| `Assets/Scripts/...` | Código de gameplay, red, infraestructura y UI. |
| `Assets/Scenes/...` | `MainMenu`, `Lobby` y `Arena`. |
| `Assets/Scripts/Debug/RuntimeMetricsProbe.cs` | Contadores de red, GC y CPU; captura del Unity Profiler. |
| `Logs/profiles/e7-host.data` | Captura del Unity Profiler de la ventana de 30 s. |

---

## 9. Historial de cambios del registro

| Fecha | Cambio |
|---|---|
| 2026-12-09 | Creación del registro con decisiones aprobadas y comienzo de E0. |
| 2026-12-09 | E0 cerrada: paquetes, escenas, prefab, input, tags/layers, build y apertura del menú verificados. |
| 2026-12-10 | E1 cerrada: auth anónima, sesión por código, Relay, lobby sincronizado y cuatro instancias reales; T03–T06 aprobadas. |
| 2026-12-10 | E2 cerrada: equipos 2/2, listo, inicio solo del Host, bloqueo de sala, Arena con spawns por equipo y equipo local en el HUD; T07/T08/A03/A05 aprobadas. |
| 2026-12-10 | E3 cerrada: movimiento con `CharacterController`, cámara de tercera persona, `AnticipatedNetworkTransform`, buffer de inputs, `LastProcessedTick`, replay y `Smooth`; bug de cápsula del controlador corregido; T09–T12 aprobadas, incluidas 100 ms/5 % y 200 ms/10 %. |
| 2026-12-11 | E4 cerrada: stun hitscan autoritativo, validación de cooldown/origen/rango/LOS/equipo, `PlayerStun`, tracer y HUD; T13–T16 y A04 aprobadas con cuatro instancias. |
| 2026-12-12 | E5 cerrada: bandera autoritativa con pickup, seguimiento, drop por stun/desconexión, retorno a los 15 s y captura con marcador; velocidad del portador 5,4 m/s y banner de eventos; T17–T22 aprobadas con cuatro instancias. |
| 2026-12-12 | E6 cerrada: countdown de 3 s, ronda de 5 min, victoria a 3 capturas, empate/ganador por tiempo, victoria por equipo vacío, `ResultUI`, retorno por NGO, limpieza de sesión, sala nueva y caída del Host; T23–T28 y A06 aprobadas con cuatro instancias. |
| 2026-12-13 | E7 cerrada: `RuntimeMetricsProbe`, build Development, 1 editor + 3 builds, T29/T30, A01/A02, regresión de movimiento y de latencia, optimización de red y guion de defensa. T29 aprobada (5,63 KiB/s por par); T30 aprobada con observación (1.103 B/frame de GC residual). |
| 2026-12-13 | Limpieza de entrega: se quitaron los scripts de configuración de escenas y el lanzador de pruebas; la configuración quedó serializada en las escenas y prefabs. Se recompilaron Release y Development (exit code 0) y el `.exe` Release abrió el menú, autenticó y quedó operativo. No se repitieron las suites de cuatro instancias. |
| 2026-12-14 | Fix de fin de ronda: `PlayerCamera` libera el cursor y deja de aceptar look cuando `Phase == Finished`, para que el Host pueda pulsar `Volver al menú`. El hook `-latency` ahora se aplica sin `-autoMode` y antes de conectar. |
| 2026-12-14 | Fix verificado: Release y Development recompilados (exit code 0). Corrida `t25` con cuatro builds: T23 BlueWin, `T25 result screen: cursor lockState=None visible=True`, retorno a `MainMenu` con sesión eliminada y T26 con sala nueva. Corrida `t26`: `-latency` aplicado en ClientB (100 ms/5 %) y ClientC (200 ms/10 %) antes de conectar (camino cliente→Host); movimiento completo en las cuatro instancias (`corrections=2 snaps=0`), sin desconexiones ni pausas. Evidencia: `Logs/t25-*.log`, `Logs/t26-*.log`. |
