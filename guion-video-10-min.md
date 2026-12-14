# Guion del video de presentación — Captura 2v2 (10 minutos)

**Objetivo:** cubrir los dos entregables del video: explicación de requerimientos + análisis de scripts + evidencia de profiling de red (7 minutos) y demostración del flujo completo (3 minutos).

**Formato:** 1920×1080, 30 o 60 fps, voz en vivo. No leer el guion: usarlo como apoyo. Ritmo objetivo: 150–160 palabras por minuto.

## Reglas para que suene natural y honesto

- Cada bloque arranca con el requisito, sigue con el script que lo sostiene y cierra con la evidencia. Esa estructura hace que el profesor vea cobertura, implementación y prueba, en ese orden.
- El código se muestra 10–15 segundos. No se recorre línea por línea: se nombra el método y se explica la decisión.
- Si algo no sale en vivo, se muestra la evidencia ya grabada y se dice que es una corrida anterior. **No se inventa un resultado.**
- Los límites se dicen antes de que los pregunten: no hay servidor dedicado, host migration, rematch ni rollback determinista.
- No decir “cero GC”, “tiempo real” si hay cortes, ni “está perfecto”. Decir “medido”, “declarado”, “dentro del presupuesto”.

## Cómo usar las marcas “Mostrá”

Cada **Mostrá** indica el archivo, la línea y el fragmento exacto que tenés que dejar visible mientras decís la frase de arriba. Cambiá de pestaña en la pausa anterior, no en medio de la palabra. Si el archivo no está en esa línea, usá `Ctrl+G` y escribí el número antes de empezar el bloque. No scrollees en vivo: una pestaña por idea.

## Mapa rápido de requisitos

| Requisito | Script / prueba | Evidencia | Bloque |
|---|---|---|---|
| Host-cliente, sin servidor dedicado | `NetworkFlow.HostGameAsync`, `PlayerNetwork` | `Logs/e2-*`, `Logs/e3-*`, `Logs/t25-*` | 0:35 |
| Tres escenas sincronizadas | `NetworkSceneLoader`, `LobbyManager.StartGameAsync`, `ArenaBootstrap` | `Logs/e2-*`, `Logs/t25-*` | 1:18 |
| UI de fin de partida y vuelta al menú | `MatchManager.Finish`, `ResultUI`, `NetworkFlow.LeaveGameAsync`, `PlayerCamera` | `Logs/t25-*`, `Logs/evidence/e6h-*` | 4:03 |
| Sessions + Relay unificados | `SessionService`, `NetworkFlow` | `Logs/e2-*`, `Logs/t25-*` | 1:18 |
| Anticipación + reconciliación | `PlayerReconciliation`, `AnticipatedNetworkTransform` | `Logs/t26-*`, `Logs/e3-*` | 2:10 |
| Ejemplo de RPC, NetworkVariable y AnticipatedNetworkTransform | `StunWeapon`, `PlayerStun`, `PlayerNetwork`, `FlagNetwork`, `FlagController`, prefab `PlayerNetwork` | `Logs/e4c-*`, `Logs/e6h-*`, `Logs/e7h-*` | 3:25 |
| Profiling de red | `RuntimeMetricsProbe` | `Logs/e7i-host.log`, `Logs/evidence/e7i-host-profile.png` | 4:58 |

## Checklist antes de grabar

1. **Cuatro instancias:** Editor o build Development como Host y tres builds Release (`Builds/Captura2v2/Captura2v2.exe`) con `-ugsProfile v1`, `v2`, `v3`, a 1296×759, sin fullscreen.
2. **Nombres visibles:** Host, ClientA, ClientB, ClientC. Los mismos que aparecen en los logs.
3. **OBS:** escena con las cuatro ventanas acomodadas; micrófono y audio del sistema; notificaciones de Windows apagadas.
4. **Pestañas abiertas:** `planificacion-proyecto-final.md`, `registro-decisiones.md`, `SessionService.cs`, `NetworkFlow.cs`, `NetworkSceneLoader.cs`, `LobbyManager.cs`, `ArenaBootstrap.cs`, `PlayerReconciliation.cs`, `GameConstants.cs`, `StunWeapon.cs`, `PlayerStun.cs`, `MatchManager.cs`, `FlagNetwork.cs`, `FlagController.cs`, `ResultUI.cs`, `PlayerCamera.cs`, `RuntimeMetricsProbe.cs`, `DebugFlowDriver.cs`, `SessionLifetimeWatcher.cs`, `PlayerNetwork.prefab`.
5. **Evidencia a mano:** `Logs/evidence/e7i-host-profile.png`, `Logs/e7i-host.log`, `Logs/e7a-host.log`, `Logs/e7h-host.log`, `Logs/e7h-clienta.log`, `Logs/t25-host.log`, `Logs/t26-clientb.log`, `Logs/t26-clientc.log`, `Logs/evidence/e6h-*-result.png`, `Logs/evidence/e6h-*-rehost.png`.
6. **Ensayo técnico:** crear sala, unirse con los tres clientes, iniciar, caminar, aturdir, capturar, terminar y volver al menú. Una vez, sin grabar.
7. **Ensayo cronometrado:** leer el guion una vez con cronómetro. Si se pasa de 7:10, aplicar los recortes de la sección final.

---

# Parte 1 — Requerimientos, scripts y profiling (7:00)

## 0:00–0:35 — Apertura

**En pantalla:** las cuatro ventanas en el menú principal, con los nombres visibles. No muestres código todavía.

**Decís:**

“Buenas. Voy a presentar **Captura 2v2**, es un prototipo de captura la bandera con cuatro jugadores: un Host y tres clientes por Relay.

## 0:35–1:18 — Requisito 1: Host-cliente, sin servidor dedicado

**Pestañas:** `NetworkFlow.cs` en la línea 15 y `PlayerNetwork.cs` en la 22.

1. **DECIR:** “Hay un cliente-servidor con Host, sin servidor dedicado. El Host es servidor y cliente a la vez; los otros tres se conectan como clientes.”
   **Mostrá:** `NetworkFlow.cs`, línea 15: `public static async Task HostGameAsync(string displayName, Action<string> status)`.

2. **DECIR:** “El Relay transporta los paquetes, pero no simula ni tiene autoridad: la autoridad sigue en el Host.”
   **Mostrá:** `NetworkFlow.cs`, línea 28: `await SessionService.Instance.StartRelayAsync();`.

3. **DECIR:** “`NetworkFlow` autentica, crea la sesión, arranca Relay y recién ahí carga el lobby.”
   **Mostrá:** `NetworkFlow.cs`, líneas 25, 28, 31 y 37, en ese orden: `CreateHostSessionAsync`, `StartRelayAsync`, `LoadSceneAsync(SceneNames.Lobby)` y `UnlockAsync`.

4. **DECIR:** “La regla siempre es una: el cliente propone y el servidor decide. El input viaja como RPC, pero el que confirma la posición, valida el stun y cambia el puntaje es el Host.”
   **Mostrá:** `PlayerReconciliation.cs`, línea 277: `[Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]`. Es el mismo patrón de `StunWeapon` y de la bandera; no hace falta abrir los otros dos.

5. **DECIR:** “Por eso `Team` e `IsReady` son server-write: el cliente las lee y no las escribe.”
   **Mostrá:** `PlayerNetwork.cs`, líneas 22 a 26: las dos `NetworkVariable` con `NetworkVariableWritePermission.Server`.

## 1:18–2:10 — Requisitos 4 y 2: Sessions + Relay y tres escenas sincronizadas

**Pestañas:** `SessionService.cs` en la 25, `NetworkFlow.cs` en la 15, `NetworkSceneLoader.cs` en la 12, `LobbyManager.cs` en la 125 y `ArenaBootstrap.cs` en la 30.

1. **DECIR:** “Bueno está el **Sessions más el Relay unificados**. `SessionService` es el único dueño del ciclo: acá crea la sesión privada y bloqueada de cuatro jugadores…”
   **Mostrá:** `SessionService.cs`, líneas 25 a 40: `CreateHostSessionAsync`, `MaxPlayers = GameConstants.MaxPlayers`, `IsPrivate = true` e `IsLocked = true`.

2. **DECIR:** “…arranca Relay, carga el lobby y recién ahí la desbloquea para compartir el código de seis caracteres.”
   **Mostrá:** `SessionService.cs`, línea 59 (`StartRelayAsync`) y líneas 80 a 91 (`UnlockAsync`, `hostSession.IsLocked = false`). Después, `NetworkFlow.cs`, líneas 31 a 37, para que se vea el orden: cargar y después desbloquear.

3. **DECIR:** “Cuando arranca la partida la vuelve a bloquear; al salir, el Host elimina la sesión.”
   **Mostrá:** `SessionService.cs`, líneas 102 a 113 (`LockAsync`, `hostSession.IsLocked = true`) y líneas 152 a 182 (`LeaveAsync`, `DeleteAsync` para el Host).

4. **DECIR:** “Menú y lobby usan el mismo `NetworkFlow`.”
   **Mostrá:** `NetworkFlow.cs`, línea 15 (`HostGameAsync`) y línea 40 (`JoinGameAsync`).

5. **DECIR:** “Bueno hay tres escenas con transiciones sincronizadas por Network Game Objects que son: `MainMenu`, `Lobby` y `Arena` que están en Build Settings.”
   **Mostrá:** la ventana **Build Settings** con las tres escenas habilitadas. No es código, pero es la prueba de la configuración.

6. **DECIR:** “`NetworkSceneLoader` es el único que avanza escenas de red: solo el servidor llama a `LoadScene` y ahí espera `OnLoadEventCompleted`, que confirma que todos terminaron.”
   **Mostrá:** `NetworkSceneLoader.cs`, líneas 12 a 15 (método y guarda `!networkManager.IsServer`), línea 41 (`OnLoadEventCompleted += OnLoadCompleted`) y línea 43 (`LoadScene`).

7. **DECIR:** “El lobby es escena de red para que de Menú a Lobby también esté sincronizado.”
   **Mostrá:** `NetworkFlow.cs`, línea 31 (`LoadSceneAsync(SceneNames.Lobby)`) y línea 37 (`UnlockAsync` después de cargar).

8. **DECIR:** “`LobbyManager` bloquea la sala y carga `Arena`; `ArenaBootstrap` espera ese evento y teletransporta a los spawns y marca `ArenaReady`.”
   **Mostrá:** `LobbyManager.cs`, líneas 125 a 141 (`StartGameAsync`, `LockAsync`, `LoadSceneAsync(SceneNames.Arena)`). Después, `ArenaBootstrap.cs`, línea 30 (`OnLoadEventCompleted +=`), línea 107 (`networkTransform.Teleport`) y línea 126 (`player.ArenaReady.Value = true`).

## 2:10–3:25 — Requisito 5: anticipación y reconciliación

**Pestañas:** `PlayerReconciliation.cs` en la 158, `GameConstants.cs` en la 7, `PlayerNetwork.cs` en la 28 y `PlayerNetwork.prefab` en la 218.

1. **Decís:** “Bueno acá está la anticipación y reconciliación. El tickrate es de 30.”
   **Mostrá:** `GameConstants.cs`, línea 7: `public const int NetworkTickRate = 30;`.

2. **DECIR:** “En cada tick, el dueño muestrea input, mueve su personaje con `PlayerMotor.Step`, guarda el estado con `AnticipateState` y manda los últimos tres samples por un RPC no confiable y redundante.”
   **Mostrá:** `PlayerReconciliation.cs`, línea 158 (`HandleOwnerTick`), línea 196 (`motor.Step`), línea 204 (`anticipatedTransform.AnticipateState(state)`), línea 29 (`new InputSample[3]`) y líneas 220 y 221 (`FillRecent` y `SubmitInputRpc`).

3. **DECIR:** “ Digo no confiable porque el estado se reenvía cada tick: si se pierde un paquete, el siguiente lo corrige; un canal confiable agregaría latencia.”
   **Mostrá:** `PlayerReconciliation.cs`, línea 277: `Delivery = RpcDelivery.Unreliable`.

4. **DECIR:** “El servidor encola los samples, aplica hasta seis por tick y publica `LastProcessedTick`, que solo lee el dueño.”
   **Mostrá:** `PlayerReconciliation.cs`, línea 224 (`HandleServerTick`), línea 258 (`while (applied < maxCatchUpPerTick && _buffer.TryDequeue(...))`) y líneas 271 a 273 (`LastProcessedTick.Value = lastProcessed`). Después, `GameConstants.cs`, línea 21 (`MaxCatchUpPerTick = 6`) y `PlayerNetwork.cs`, líneas 28 y 29 (`NetworkVariableReadPermission.Owner`).

5. **DECIR:** “Ese tick es el acuse: el cliente descarta lo confirmado, reaplica los pendientes sobre el estado autoritativo y compara.”
   **Mostrá:** `PlayerReconciliation.cs`, líneas 337 y 338 (`acknowledged`, `RemoveUpTo`), línea 345 (`CopyPendingTo`), líneas 349 a 364 (replay) y línea 373 (`error`).

6. **DECIR:** “Si el error es menor a **0,25 m**, acepta el replay. Entre **0,25 y 2,5 m**, suaviza **0,1 s**; si supera los **2,5 m**, hace snap.”
   **Mostrá:** `PlayerReconciliation.cs`, líneas 375 a 394: el `if` que acepta, el `else if` que llama a `BeginSmoothCorrection` y el `else` que hace snap. Después, `GameConstants.cs`, líneas 22 a 24.

7. **Decís:** “Un salto mayor a **3 m** se lo trata como un teleport y resincroniza la cápsula del `CharacterController`.”
   **Mostrá:** `PlayerReconciliation.cs`, líneas 315 a 318 (`AuthoritativeTeleportThreshold` y `ApplyAuthoritativeTeleport`) y `GameConstants.cs`, línea 26 (`3f`).

8. **DECIR:** “Una aclaración: El `AnticipatedNetworkTransform` no reconcilia solo. Anticipa, interpola y avisa cuándo reanticipar; el que compara, reaplica y decide es `PlayerReconciliation`, en `OnReanticipate`.”
   **Mostrá:** `PlayerReconciliation.cs`, línea 305 (`OnReanticipate`) y línea 307 (`ShouldReanticipate`).

9. **DECIR:** “El prefab usa `StaleDataHandling.Reanticipate`, half-float, deltas no confiables y rotación solo en Y.”
   **Mostrá:** `PlayerNetwork.prefab`, línea 218 (componente `AnticipatedNetworkTransform`), línea 233 (`UseUnreliableDeltas: 1`), línea 238 (`SyncRotAngleY: 1`), línea 248 (`UseHalfFloatPrecision: 1`) y línea 253 (`StaleDataHandling: 1`).

## 3:25–4:03 — Requisito 6: un ejemplo de cada mecanismo

**Pestañas:** `StunWeapon.cs` en la 110, `PlayerNetwork.cs` en la 22, `MatchManager.cs` en la 21, `FlagNetwork.cs` en la 14 y `PlayerStun.cs` en la 9.

1. **DECIR:** “un ejemplo de cada mecanismo. RPC: `FireStunRpc` va al servidor con permiso del dueño.”
   **Mostrá:** `StunWeapon.cs`, líneas 110 y 111: `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]` y `private void FireStunRpc(...)`.

2. **DECIR:** “El cliente manda origen y dirección, y el servidor valida fase, cooldown, origen, dirección, rango, línea de visión y equipo antes de aplicar el stun.”
   **Mostrá:** `StunWeapon.cs`, línea 124 (fase), línea 138 (cooldown), línea 145 (dirección unitaria), líneas 154 y 155 (origen), línea 170 (`Physics.SphereCastAll` para línea de visión), línea 196 (equipo) y línea 208 (`targetStun.ServerApplyStun()`).

3. **DECIR:** “`StunEffectRpc` va a todos, pero solo lo invoca el servidor: el trazador no otorga el stun.”
   **Mostrá:** `StunWeapon.cs`, línea 216 (llamada), línea 225 (`[Rpc(SendTo.Everyone)]`) y línea 226 (método).

4. **DECIR:** “NetworkVariable: `Team` e `IsReady` son server-write; `LastProcessedTick` es owner-read; `Phase`, `Result` y el estado de la bandera también son del servidor.”
   **Mostrá:** `PlayerNetwork.cs`, líneas 22 a 32; `MatchManager.cs`, líneas 21 a 34; `FlagNetwork.cs`, líneas 14 a 27.

5. **DECIR:** “AnticipatedNetworkTransform: solo el movimiento local; bandera, stun y puntaje son autoritativos.”
   **Mostrá:** `PlayerNetwork.prefab`, línea 218; `PlayerStun.cs`, líneas 9 a 13; `FlagController.cs`, líneas 205 a 210 (`Capture` y `ServerAddCapture`).

## 4:03–4:58 — Requisito 3: ronda, resultado y retorno al menú

**Pestañas:** `MatchManager.cs` en la 119, `ResultUI.cs` en la 68, `NetworkFlow.cs` en la 55, `PlayerCamera.cs` en la 86 y `Logs/t25-host.log` en la 140.

1. **DECIR:** “La UI de victoria/derrota y vuelta al menú. El `MatchManager` es el dueño de la ronda: tiene un countdown de 3 s cuando hay cuatro `ArenaReady`. En 5 minutos; gana el primero en llegar a 3 capturas y hay empate si el tiempo termina igualado o victoria si el otro equipo queda vacío.”
   **Mostrá:** `MatchManager.cs`, líneas 119 a 128 (condición de countdown); `GameConstants.cs`, líneas 10 a 12 (300 s, 3 capturas, 3 s); `MatchManager.cs`, líneas 151 a 176 (captura y límite), líneas 179 a 190 (tiempo) y líneas 210 a 222 (equipo vacío).

2. **DECIR:** “Al terminar publica `Phase = Finished`, hace `Result` y resetea la bandera.”
   **Mostrá:** `MatchManager.cs`, líneas 226 a 240: `Phase.Value = MatchPhase.Finished`, `Result.Value = result` y `flag.ServerResetToCentre()`.

3. **DECIR:** “`ResultUI` muestra el mismo resultado; el título dice victoria o derrota según el equipo local, y solo el Host ve el botón.”
   **Mostrá:** `ResultUI.cs`, líneas 68 a 98: `Show`, `isServer`, `TitleFor(result, localTeam)` y `returnButton.gameObject.SetActive(isServer)`.

4. **DECIR:** “El retorno no es local: en el `NetworkFlow.LeaveGameAsync` carga `MainMenu` por NGO y después elimina la sesión, así los clientes siguen la escena.”
   **Mostrá:** `NetworkFlow.cs`, líneas 55 a 74: `LeaveGameAsync`, `LoadSceneAsync(SceneNames.MainMenu)` y `SessionService.Instance.LeaveAsync()`.

## 4:58–6:12 — Evidencia de profiling de red

**Pestañas:** `RuntimeMetricsProbe.cs` en la 97, `Logs/e7i-host.log` en la 3978, `Logs/e7a-host.log` en la 4660, `GameBootstrapper.cs` en la 37 y `PlayerNetwork.prefab` en la 233.

1. **DECIR:** “Para el tema del profiling. `RuntimeMetricsProbe` lee los contadores del Profiler que usa Multiplayer Tools”
   **Mostrá:** `RuntimeMetricsProbe.cs`, líneas 97 a 104: `Total Bytes Sent`, `Total Bytes Received`, `Rpc Bytes`, `Network Variable Bytes`, `GC Allocated In Frame` y `Main Thread`.

2. **DECIR:** “El probe corre solo en el flujo de prueba.”
   **Mostrá:** `DebugFlowDriver.cs`, línea 385: `RuntimeMetricsProbe.Begin(...)`.

3. **Decís:** “La run fue con un Host Development con el Profiler y tres builds Release, los cuatro caminando en la arena.”
   **Mostrá:** `Logs/e7i-host.log`, línea 3978: `[E7Profile] Summary label=host duration=30,0 s frames=1799 fps=60,0.`

4. **Decís:** “El Host envió **16,88 KiB/s** totales: **5,63 KiB/s por par**, con presupuesto de 10. El pico fue **17,53**.”
   **Mostrá:** `Logs/e7i-host.log`, línea 3990 (`Network sent=518672 B... 16,88 KiB/s, peak 17,53`) y línea 4026 (`Budget: ... 5,63 KiB/s per remote peer ... target < 10`).

5. **Decís:** “Del enviado, solo el **3,5 %** fueron NetworkVariables; el resto es transform. Del recibido, 145 KB de 400 KB son RPC, casi todo input; el resto, transform.”
   **Mostrá:** `Logs/e7i-host.log`, línea 4002 (`Breakdown sent: ... NetworkVariable=18092 B (3,5%)`) y línea 4014 (`Breakdown received: Rpc=144928 B`).

6. **Decís:** “En CPU, **16,67 ms por frame**, 60 fps estables. En GC, **1.103 bytes por frame** — mil ciento tres — en promedio. No llegué a cero: el residuo es de NGO y de la instrumentación. El pico fue 112 KB en un frame; el promedio es lo que importa.”
   **Mostrá:** `Logs/e7i-host.log`, línea 4038 (`GC: total=1985684 B, avg=1103 B/frame, peak=112688 B/frame`) y línea 4050 (`CPU: frame=16,67 ms`).

7. **Decís:** “Para bajarlo: tope de 60 fps, porque el ping/pong de anticipación es por frame; half-float; deltas no confiables; rotación solo en Y; HUD sin allocaciones; registro de jugadores cacheado.”
   **Mostrá:** `GameBootstrapper.cs`, líneas 37 y 38 (`vSyncCount = 0`, `targetFrameRate = 60`); `PlayerNetwork.prefab`, líneas 233, 238 y 248 (`UseUnreliableDeltas`, `SyncRotAngleY`, `UseHalfFloatPrecision`).

8. **Decís:** “Antes estaba en **12,12 KiB/s por par**; ahora **5,63**.”
   **Mostrá:** `Logs/e7a-host.log`, línea 4660: `Budget: 36,35 KiB/s ... 12,12 KiB/s per remote peer`.

## 6:12–7:00 — Autoridad, pruebas y límites

**Pestañas:** `PlayerNetwork.cs` en la 114, `Logs/e7h-clienta.log` en la 74, `Logs/e7h-host.log` en la 4468, `Logs/t26-clientb.log` en la 44, `DebugFlowDriver.cs` en la 1290 y `SessionLifetimeWatcher.cs` en la 83.

1. **Decís:** “Sobre autoridad: en **A01** el cliente intenta escribir `Team` e `IsReady` y NGO lo rechaza.”
   **Mostrá:** `PlayerNetwork.cs`, líneas 22 a 26 (server-write). Después, `Logs/e7h-clienta.log`, líneas 74 y 75: `Write permissions (Server) for this client instance is not allowed!`.

2. **Decís:** “En **A02** manda `SetReadyServerRpc` desde la arena y el servidor lo rechaza porque el lobby ya no existe. No hay confianza en el cliente para gameplay.”
   **Mostrá:** `PlayerNetwork.cs`, líneas 114 a 126: el `[ServerRpc]`, la comprobación de escena y el log `rejected outside the lobby`. Después, `Logs/e7h-host.log`, línea 4468.

3. **Decís:** “La matriz T01–T30 y A01–A06 está ejecutada; las regresiones finales son `t25` y `t26`.”
   **Mostrá:** la tabla de pruebas de `planificacion-proyecto-final.md` o de `registro-decisiones.md`; no hace falta leerla completa.

4. **Decís:** “La latencia se probó con 100 ms/5 % y 200 ms/10 % sin desconexiones.”
   **Mostrá:** `Logs/t26-clientb.log`, línea 44 (`delay=100 ms, loss=5%`) y línea 87 (`corrections=2 snaps=0`); `Logs/t26-clientc.log`, línea 44 (`delay=200 ms, loss=10%`) y línea 87 (mismo resultado).

5. **Decís:** “El simulador retrasa los paquetes **salientes**; para ver el avatar remoto lento hay que ponerlo en el Host.”
   **Mostrá:** `DebugFlowDriver.cs`, líneas 1290 a 1331: lectura de `-latency`, creación de `NetworkSimulatorPreset` y `simulator.enabled = true`.

6. **Decís:** “Límites declarados: no hay servidor dedicado porque el enunciado pide Host; no hay host migration: `SessionLifetimeWatcher` limpia la sesión y vuelve al menú; no hay rematch, pausa ni ranking; la reconciliación es simplificada, no rollback determinista. El Host sigue siendo confiable. Paso a la demo.”
   **Mostrá:** `SessionLifetimeWatcher.cs`, líneas 83 a 110: `Unexpected disconnect`, `LeaveAsync` y `LoadScene(MainMenu)`.

---

# Parte 2 — Demo (3:00)

**Idea:** grabar la partida completa y editarla para que entre en tres minutos: menú → lobby → arena → stun → bandera → captura → resultado → retorno. Si el final no entra o la partida no termina, se usa el fragmento de la corrida `t25`, que es el mismo build, y se dice en pantalla. No mezclar una toma en vivo con un resultado de otra corrida sin aclararlo.

**En pantalla durante toda la demo:** las cuatro ventanas, con el Host más grande. No tapar el HUD ni el marcador. No muestres código en esta parte.

## 7:00–7:12 — Presentar las instancias

**Decís:**

“Demo. Cuatro instancias reales: un Host y tres clientes. El flujo es el mismo que usa un jugador: menú, código, lobby, arena y partida.”

## 7:12–7:42 — Crear sala y unirse

**Acciones:**
1. Host: escribir nombre y pulsar **Crear sala**.
2. Copiar el **Código de sala** de seis caracteres que aparece en el lobby del Host.
3. En cada cliente: pegar el código y pulsar **Unirse por código**.

**Decís:**

“El Host crea la sesión privada, arranca Relay y carga el lobby por NGO. El código de seis caracteres recién aparece cuando el lobby terminó de cargar; los tres clientes entran con ese código.”

## 7:42–8:15 — Lobby: equipos y listo

**Acciones:** mostrar 4/4; en cada ventana elegir **Equipo azul** o **Equipo rojo** hasta quedar 2 y 2; pulsar **Listo** en las cuatro. El Host espera el estado 4/4, 2/2, 4 listos y el botón **Iniciar partida (Host)** habilitado.

**Decís:**

“El Host valida cuatro jugadores, dos por equipo y todos listos. El cliente no puede iniciar: el botón y la validación son del servidor.”

## 8:15–8:30 — Iniciar y carga sincronizada

**Acciones:** Host pulsa **Iniciar partida (Host)**. Mostrar las cuatro ventanas cargando `Arena` y el countdown de 3 s.

**Decís:**

“Al iniciar, bloquea la sala y carga `Arena` por NGO. El countdown arranca cuando los cuatro están `ArenaReady`.”

## 8:30–9:10 — Movimiento, stun y bandera

**Acciones:**
1. Caminar con WASD y mover el mouse en el Host y en un cliente.
2. Acercarse a un enemigo y hacer clic izquierdo para aturdir.
3. Tomar la bandera del centro y llevarla a la base azul.

**Decís:**

“El movimiento propio responde ya por anticipación; el avatar remoto se mueve con el estado del Host y se suaviza al corregir. El stun lo propone el cliente, pero lo confirma el servidor: valida distancia, línea de visión, equipo y cooldown. La bandera no está parentada al jugador: el servidor la sigue desde el ancla y la suelta si lo aturden o se desconecta.”

## 9:10–9:20 — Captura y marcador

**Acciones:** entrar a la base con la bandera; mostrar el marcador 1-0 en las cuatro ventanas.

**Decís:**

“La captura se acredita una sola vez en el servidor y se replica a las cuatro pantallas. El marcador no lo escribe ningún cliente.”

## 9:20–9:40 — Final de partida y cursor

**Acciones:** mostrar el resultado y el retorno (de la misma sesión acelerada en edición, o del fragmento de `t25`). Mover el mouse y pulsar **Volver al menú** en el Host.

**Decís:**

“[(Si usás el corte de `t25`): Este final es de la corrida de validación `t25`, mismo build. (Si es tu misma sesión acelerada): Aceleré la partida; el resultado es de esta misma sesión.] Las cuatro pantallas muestran el mismo resultado; el cursor se libera y la cámara deja de girar, así el Host puede pulsar el botón. Era un bug real; el log de `t25` lo confirma.”

## 9:40–10:00 — Retorno y cierre

**Acciones:** mostrar las cuatro ventanas en `MainMenu`. Opcional: crear una sala nueva para demostrar que el flujo se puede repetir.

**Decís:**

“El Host cargó el menú por NGO y después eliminó la sesión; los clientes siguieron la escena. Resumen: Host-cliente con Relay, tres escenas sincronizadas, resultado con retorno, anticipación con reconciliación propia, RPC, NetworkVariable y AnticipatedNetworkTransform, y profiling medido: 5,63 KiB/s por par. Lo que no está, está declarado. Gracias.”

---

# Edición y plan B

- **Cortes permitidos:** pantallas de carga, esperas de Relay y transiciones. Poner un rótulo discreto: “cortes de carga”.
- **Si la partida no llega al final en vivo:** usar el fragmento de `t25` y rotular “corrida de validación t25 — mismo build”. No presentarlo como si fuera la toma en vivo.
- **Si un cliente no entra:** mostrar el lobby 4/4 de `t25` y decir que es evidencia de una corrida anterior; después continuar con la toma buena.
- **Si falla el audio:** grabar la voz aparte con el guion; el video no depende del audio del juego.
- **Si el Host se cae en la demo:** es una limitación declarada; mostrar `SessionLifetimeWatcher` y el mensaje en el cliente, y volver al menú.

# Preguntas probables (respuesta corta)

| Pregunta | Respuesta |
|---|---|
| ¿Por qué no servidor dedicado? | El enunciado pide Host; el alcance es un prototipo de 4 jugadores. |
| ¿Relay no es un servidor? | Relay transporta paquetes; no simula ni tiene autoridad. La autoridad es el Host. |
| ¿Por qué el lobby es escena de red? | Para sincronizar también Menú → Lobby y tener un solo flujo de escenas. |
| ¿`AnticipatedNetworkTransform` no reconcilia? | Correcto. Anticipa, interpola y avisa; la reconciliación es `PlayerReconciliation` con buffer, replay y umbrales. |
| ¿Por qué input no confiable? | El estado se reenvía cada tick; una pérdida se corrige con el siguiente. Lo confiable agregaría latencia. |
| ¿Por qué 60 fps? | El ping/pong de anticipación se emite por frame; sin tope, el tráfico escala con los fps del monitor. El costo es un paso de predicción mayor, con correcciones suaves y 0 snaps. |
| ¿Por qué no cero GC? | Se eliminaron las allocaciones propias de `Update`; el residuo de 1,1 KB/frame es de NGO y de la instrumentación. |
| ¿Por qué el simulador a veces “no hace nada”? | Aplica a los paquetes salientes. En un cliente se retrasa lo que ese cliente envía; para ver el avatar remoto lento hay que ponerlo en el Host, y para ida y vuelta en ambos. |
| ¿Qué pasa si se cae el Host? | No hay host migration; `SessionLifetimeWatcher` detecta la caída, limpia la sesión local y vuelve al menú con un mensaje. |
| ¿Qué falta? | Técnicamente, nada del alcance obligatorio; quedan el video y el ensayo. Los límites están declarados. |

# Si te pasás o te quedás corto

**Si te pasás 30 s:** recortá el pico de GC y el detalle de A01/A02.

**Si te pasás 1 min:** en el requisito 6, dejá una frase por mecanismo: “RPC para acciones, NetworkVariable para estado, AnticipatedNetworkTransform para el movimiento local”.

**Si te sobra tiempo:** agregá la explicación de latencia (simulador saliente, Host vs. cliente) y la regresión `t26` sin desconexiones.

**Si te trabás en un nombre:** no improvises una API; decí “el script de reconciliación” o “el servicio de sesión” y seguí. El código se muestra después.

# Frases clave para tener a mano

- “El cliente propone, el servidor decide.”
- “Relay transporta, no simula; la autoridad sigue en el Host.”
- “El lobby es escena de red para que la transición también esté sincronizada.”
- “`AnticipatedNetworkTransform` anticipa y avisa; la reconciliación la hace `PlayerReconciliation`.”
- “El presupuesto de red se midió, no se estimó: 5,63 KiB/s por par.”
- “El GC no es cero: es 1,1 KB por frame, y el resto es NGO e instrumentación.”
- “Es una limitación declarada, no un olvido.”
