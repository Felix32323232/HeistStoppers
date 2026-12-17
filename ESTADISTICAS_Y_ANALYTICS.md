# Estadísticas (Cloud Save) y Analytics

HeistStoppers guarda las estadísticas de cada jugador en **Unity Cloud Save** y envía eventos de juego a **Unity Analytics**.
Todo el código está en `Assets/Scripts/Cloud/`. No hay que tocar ninguna escena: `ServicesBootstrap` crea al arrancar los objetos `CloudSaveManager` y `AnalyticsManager` (singletons con `DontDestroyOnLoad`, como en los ejercicios 9 y 10 de la asignatura).

Paquetes: `com.unity.services.cloudsave` 3.4.2 y `com.unity.services.analytics` 6.3.0.

## Scripts

| Script | Qué hace |
|---|---|
| `UnityServicesInitializer` | Inicializa Unity Services y hace el login anónimo **una sola vez** (Relay, Cloud Save y Analytics esperan a la misma tarea). Usa un perfil de autenticación distinto para cada jugador de Multiplayer Play Mode y para cada build lanzada con `-profile Nombre`, así cada uno tiene su propio `PlayerId`. |
| `PlayerStats` | Modelo serializable que se guarda en Cloud Save. `Merge(delta)` suma lo jugado desde el último guardado; el récord se queda con el máximo. |
| `CloudSaveManager` | Singleton (`CloudSaveManager.Instance`), único acceso a Cloud Save. Carga y guarda la clave `playerStats` guardando él mismo el **write lock** y trata las excepciones (`CloudSaveConflictException`, `CloudSaveRateLimitedException`, `CloudSaveValidationException`, `CloudSaveException`). La web dice que un write lock caducado lanza `CloudSaveValidationException`; con Cloud Save 3.x es `CloudSaveConflictException` (409), así que se capturan las dos. |
| `MatchMetrics` | Acumulador local de la partida en curso. Al acabar se envía un único evento `MatchSummary`. |
| `PlayerStatsTracker` | `NetworkBehaviour` del prefab del jugador. Solo trabaja el **dueño** (`IsOwner`): carga sus datos al aparecer y los guarda con el patrón **Dirty Flag**. Recibe RPCs del servidor (`SendTo.Owner`, solo invocables por el servidor). |
| `ServerMatchTelemetry` | Solo el **servidor/host** envía `MatchEnded`, un evento global por partida. |
| `AnalyticsConsentManager` | Singleton con `OnAcceptConsent`, `OnDeclineConsent`, `RevokeConsent` e `IsCollectionEnabled`, como en el ejercicio 10. El consentimiento se guarda en `PlayerPrefs` y se cambia con la tecla **F6** o en **Pausa > Ajustes**. Usa `EndUserConsent.SetConsentState` porque en Unity 6.3 `StartDataCollection` está obsoleto (tema 4). |
| `AnalyticsManager` | Singleton; todos los eventos pasan por aquí (`RecordMatchJoined`, `RecordMissionCompleted`, ...). `CanRecord()` comprueba el consentimiento antes de enviar nada, y `FlushEvents()` manda la cola al acabar la partida, al pausar y al salir. |
| `UI/PauseMenuUI` | Menú de pausa (**ESC**) con las pestañas MI ROL, CAMBIAR ROL, ESTADÍSTICAS y AJUSTES, y el aviso de privacidad. **TAB** abre las estadísticas, **I** tu rol y **F5** sincroniza. |
| `ServicesBootstrap` | Crea `CloudSaveManager` y `AnalyticsManager` (con el consentimiento y `ServerMatchTelemetry`) al arrancar el juego. |

Cambios en scripts existentes:

- `RelayManager` usa `UnityServicesInitializer.InitializeAsync()` en vez de inicializar por su cuenta.
- `Interactable.InteractuarNet()` y `NPCInteractable.InteractuarNet()` devuelven `bool` (true si la interacción se completó).
- `PlayerInteractor`: si la interacción se completa, el servidor avisa al `PlayerStatsTracker` del jugador (misión o NPC atendido).
- `PlayerPunch`: solo avisa a las estadísticas. Una patada a un NPC cuenta cuando el servidor la valida, y un golpe a otro jugador lo cuenta su dueño. La lógica del puñetazo no cambia: golpear a un jugador sigue sin tener efecto en el juego.

Ningún cambio altera la lógica del juego: solo se añaden avisos a las estadísticas.
- `PlayerArmature_Networked.prefab` lleva el componente `PlayerStatsTracker`.

## Datos guardados (Cloud Save, clave `playerStats`)

| Campo | Significado |
|---|---|
| `matchesPlayed` | Partidas jugadas |
| `matchesRed`, `matchesBlue`, `matchesGreen`, `matchesYellow` | Partidas según el rol con el que empezó |
| `npcsKicked` | NPCs pateados |
| `playersKicked` | Jugadores pateados (golpes a otros jugadores; en el juego no tienen efecto) |
| `bestScore` | Récord: mejor puntuación de equipo al acabar una partida |
| `totalScore` | Puntos históricos: suma de la puntuación final de todas las partidas |
| `secondsPlayed` | Tiempo total jugado (segundos) |
| `secondsRed`, `secondsBlue`, `secondsGreen`, `secondsYellow` | Tiempo jugado con cada rol |
| `npcsInteracted` | NPCs atendidos |
| `missionsCompleted` | Misiones completadas |

### Cuándo se guarda (Dirty Flag)

Cada cambio marca los datos como sucios. Solo se guarda si están sucios y además:

- cada 30 s (corrutina `SaveStatsCoroutine`, `saveInterval`),
- al acabar la partida (el jugador sale o se cierra la sesión de red),
- al pausar la aplicación,
- al salir del juego,
- al pulsar F5.

### Write locks

Cada guardado manda el write lock de la última lectura. Si otro dispositivo escribió entretanto, Cloud Save responde con un conflicto: se recargan los datos de la nube, se vuelve a aplicar lo jugado desde el último guardado (`PlayerStats.Merge`) y se reintenta. Si falla por cualquier otro motivo, lo pendiente se conserva y se reintenta en el siguiente ciclo. Nunca se guarda sin haber leído antes la nube, para no pisar los datos.

## Eventos de Analytics

Solo se envían si el jugador ha aceptado el aviso de privacidad. Cada evento debe existir y estar **activado** en el Event Manager del Dashboard con estos parámetros y tipos; si no, Analytics lo descarta sin avisar.

| Evento | Quién lo envía | Parámetros |
|---|---|---|
| `MatchJoined` | Dueño, al empezar la partida | `role` (string), `isHost` (bool), `matchNumber` (int) |
| `MissionCompleted` | Dueño, al completar una misión | `role` (string), `missionType` (string), `posX`, `posY`, `posZ` (float) |
| `NpcServed` | Dueño, al atender a un NPC | `role` (string), `posX`, `posY`, `posZ` (float) |
| `MatchSummary` | Dueño, al acabar la partida | `role`, `startRole` (string); `matchSeconds`, `secondsRed`, `secondsBlue`, `secondsGreen`, `secondsYellow`, `npcsKicked`, `playersKicked`, `npcsInteracted`, `missionsCompleted`, `teamScore` (int); `newRecord` (bool) |
| `MatchEnded` | Servidor/host, al acabar la partida | `teamScore`, `matchSeconds`, `playerCount` (int) |

Las acciones repetidas (patadas, tiempo por rol) no generan un evento cada vez: se acumulan en `MatchMetrics` y van juntas en `MatchSummary`. Los eventos de fin de partida hacen `Flush()` para no esperar al envío por lotes.

## Cómo probarlo

1. En **Project Settings → Services**, comprueba que el proyecto está vinculado (cloudProjectId `f0c8e721-fcd4-4cf4-9e09-fe56edf98699`).
2. En el Unity Dashboard, en **Analytics → Event Manager**, crea y activa los 5 eventos de la tabla anterior.
3. Dale a Play, acepta el aviso de privacidad (o pulsa F6) y crea o únete a una partida.
4. Pulsa **ESC** (pestaña ESTADÍSTICAS) o **TAB** para ver tus estadísticas y tu `PlayerId`, y **F5** o el botón SINCRONIZAR para forzar guardado y recarga.
5. Para probar con varios jugadores, usa Multiplayer Play Mode: cada jugador virtual tiene su propio perfil y su propio `PlayerId`. En una build, lánzala con `-profile Jugador2`.
6. Revisa los resultados:
   - **Cloud Save → Player Data**: busca por el `PlayerId` que muestra el panel.
   - **Analytics → Event Browser**: los eventos tardan entre 1 y 5 minutos en aparecer.

## Interfaz del juego

La interfaz usa los colores del propio banco, sacados de capturas del juego: paneles azul marino (`#1E2735`) con contorno de tinta (`#0B0F17`) y ribete de latón (`#D6A84A`, como los postes de las cuerdas), cabeceras de terciopelo rojo, madera, jade y acero, y botones de caramelo (verde billete, latón, acero, rojo alarma). Todo tiene relieve: los paneles son más claros arriba con un bisel de luz y sombra, los botones tienen brillo y un labio más grueso, paneles y botones proyectan sombra, y los títulos llevan contorno y sombra sólida (material "Relieve" creado a partir de `Bangers SDF - Drop Shadow`, que ya está en Resources para que funcione también en la build). Los scripts están en `Assets/Scripts/UI/`.

| Script | Qué hace |
|---|---|
| `HeistUITheme` | Paleta, fuentes (Bangers para títulos y botones, Roboto Bold para el texto) y los sprites redondeados, que se generan en código. |
| `HeistUISkin` | Al arrancar pasa la interfaz de la escena al nuevo estilo: menú inicial, unirse con código, elegir rol, "¿preparado?", textos del HUD y el aviso de interacción. No modifica la escena ni los scripts del equipo: solo lee sus referencias y cambia el aspecto y la colocación. También pone el Canvas principal (que estaba en Constant Pixel Size) a escalar con la pantalla, para que nada se monte en ventanas más pequeñas que 1920x1080. |
| `PauseMenuUI` | Menú de pausa con **ESC**. Pestaña **MI ROL** (también con **I**): ver `RoleInfoPage`. Pestaña **CAMBIAR ROL**: el menú de cambio de rol del equipo (`RoleSwapUI`) sigue funcionando igual, ahora dentro de la ventana. Pestaña **ESTADÍSTICAS**: las estadísticas de Cloud Save. Pestaña **AJUSTES**: la privacidad de Analytics, el volumen y los controles. |
| `CandyButtonFx`, `HudChip` | El efecto de los botones al pasar el ratón y las placas del HUD. |
| Oleada de NPCs (debug) | Solo en el editor y en builds de desarrollo, y solo para el host: **F9** o el botón **SACAR OLEADA** de AJUSTES sacan de golpe `oleadaDebug` NPCs (4 por defecto) por la puerta del banco, aunque se pase del máximo. Usa `NPCSpawner.SacarOleadaDebug`. |
| `RoleInfoPage` | Pestaña MI ROL: qué hace tu rol, su habilidad (tecla, recarga y si está lista) y su pasiva. Los números se leen de `BlueRoleAbility`, `GreenRoleAbility`, `YellowRoleAbility` y `RedSecurityCameras`, así que siguen bien si se cambian en el Inspector. |
| `DebugStartCard` | Solo en el editor y en builds de desarrollo: tarjeta **DEBUG** a la derecha de "Elige tu rol" con el botón **EMPEZAR SOLO**, para que el host pruebe la partida sin más jugadores. Usa el mismo `SetReady` que la tecla Espacio y `LobbyManager.EmpezarSoloDebugServerRpc` para abrir la puerta. |

## Sonido

Todo el sonido está en `Assets/Scripts/Audio/` y no usa archivos: los efectos y la música se generan con código al arrancar, igual que los sprites de la interfaz. `ServicesBootstrap` crea el objeto `[HeistAudio]`.

| Script | Qué hace |
|---|---|
| `HeistSounds` | Los sonidos: clic y paso del ratón por los botones, abrir y cerrar la pausa, monedita al sumar puntos, "bwomp" al restar, sintonía al empezar la partida, campanilla de la puerta cuando entra un NPC, aviso cuando un NPC pide algo, tic de la barra de las tareas, puñetazo, golpe del NPC, una por habilidad (azul, verde, amarillo y la cámara del rojo) y la alarma del detector de metales. Música de ascensor en bucle: una tranquila en el lobby y otra con bajo y escobillas durante la partida. Para cambiar uno por un audio de verdad, pon un clip con el mismo nombre en `Assets/Resources/HeistAudio/` (por ejemplo `coin.wav` o `music_bank.wav`). |
| `GameAudio` | Escucha lo que ya pasa en el juego y pone el sonido, sin cambiar la lógica: la puntuación, `LobbyManager.unlocked`, los NPCs (si piden algo o salen volando de un puñetazo), la recarga de las habilidades, la cámara de seguridad y la barra de las tareas. Le da al `MetalDetector` el `AudioSource` de la alarma que tenía vacío y apaga el `AudioListener` de la cámara de seguridad, que estaba activo a la vez que el del jugador (Unity avisaba de "2 audio listeners"). |

El volumen **GENERAL** y el de la **MÚSICA** se cambian en AJUSTES y se guardan en el PC (`PlayerPrefs`).

La alarma del detector la oyen todos los jugadores: `NPCMetalDetectorVisitor` ya la manda a cada cliente con `AlarmClientRpc`.

## Revisión de NPCs y roles

Probado con una partida de 100 segundos con oleadas y atendiendo a 2 de cada 3 NPCs. Lo que estaba mal y cómo se arregló:

| Problema | Arreglo |
|---|---|
| La pasiva del **azul** (tareas 1,4 veces más rápidas) no hacía nada: `PlayerInteractor` buscaba `BlueRoleAbility` en el jugador, pero está en la escena. | `PlayerInteractor` usa `BlueRoleAbility.Instance`. |
| La pasiva del **amarillo** (+1,2 m de alcance del puñetazo) no hacía nada, por lo mismo en `PlayerPunch`. | `PlayerPunch` usa `YellowRoleAbility.Instance` si no la tiene el jugador. |
| Las **cámaras del rojo** solo funcionaban en el host: `RedSecurityCameras` está en la escena y su dueño es el host, y comprobaba `IsOwner` y el rol de `OwnerClientId`. | Mira el rol del jugador local. Las cámaras son de la escena, así que cada jugador mueve las suyas. |
| Los NPCs del **detector de metales** no podían cruzar el arco: el hueco mide 1,05 m y la NavMesh se horneó con agentes de 0,5 m de radio, así que dentro del arco no había NavMesh. Se quedaban dando vueltas hasta que saltaba el límite de 45 s y la cola entera se atascaba. | `NavMeshLink` en `MetalDetector/PasoArco`, de la cola al `exitPoint`, en los dos sentidos. No hace falta volver a hornear. |
| En el **mostrador**, `queueStart` era el mismo objeto que la ventanilla, así que el primero de la cola esperaba encima de la ventanilla y el que se iba se quedaba encajado contra el mostrador (el siguiente tardaba 45 s en llegar). | `ServicePoint/QueueStart`, 1,3 m detrás de la ventanilla, como ya estaba la cola del detector. |

Los puntos que bajan sin que falle ningún NPC son las tareas (agua, cajero) que caducan sin hacerse.

La partida no se congela al pausar, porque es multijugador. Mientras el menú está abierto solo se libera el ratón y se ignoran la cámara y el puñetazo de tu jugador, para poder hacer clic.

## Animación y ragdoll de los NPC

Los NPC ya no van en pose de T. Usan las animaciones de los Starter Assets (estar quieto, andar y correr) con el controlador `Assets/Prefabs/NPC_Locomotion.controller`: un blend tree que lee el parámetro `Speed`, que `NPCBase` ya calculaba en cada cliente a partir de la posición. La animación no mueve al NPC (root motion apagado); lo sigue moviendo el `NavMeshAgent`. La máscara se pega a la cabeza para que la siga.

Cuando a un NPC le dan un puñetazo, `NPCRagdoll` lo convierte en un muñeco de trapo al estilo de Roblox: torso y cabeza en una pieza y brazos y piernas sueltos. Al recuperarse se levanta y vuelve a andar. Es solo visual:

- El servidor avisa a todos con dos `ClientRpc` (golpe y recuperación) y cada cliente simula su propio muñeco.
- La cápsula del NPC, que es la que sincroniza la red y usa el juego, hace lo mismo que antes. `NPCKnockback` y `NPCBase` no se han tocado.
- Las piezas del muñeco no chocan con las cápsulas de NPCs ni con los jugadores, ni las ven los rayos (capa *Ignore Raycast*), así que no empujan nada ni tapan clics o puñetazos.
- Si el NPC desaparece mientras está en el suelo, el muñeco desaparece con él.

Comprobado en una partida: el NPC golpeado vuela, cae y se levanta a los 2 s. También se probaron dos golpes seguidos al mismo NPC y un NPC que desaparece estando en el suelo, y no queda ninguna pieza suelta.
