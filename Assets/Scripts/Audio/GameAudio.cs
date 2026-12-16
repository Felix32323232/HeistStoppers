using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;

// Todo el sonido de la partida. Solo escucha lo que ya pasa en el juego (puntos, NPCs, habilidades...)
// y pone el sonido; no cambia nada de la lógica. Lo crea ServicesBootstrap, igual que el menú de pausa.
public class GameAudio : MonoBehaviour
{
    private const string GeneralKey = "audio.general";
    private const string MusicKey = "audio.musica";
    private const float MusicLevel = 0.35f;

    private static GameAudio instance;

    private AudioSource ui;
    private readonly AudioSource[] music = new AudioSource[2];
    private readonly List<AudioSource> world = new List<AudioSource>();
    private int nextWorld;

    private Task<float[]> lobbyTask, bankTask;
    private AudioClip lobbyClip, bankClip;
    private int musicPlaying = -1;

    // Lo que había el frame anterior, para sonar solo cuando cambia.
    private int lastScore = int.MinValue;
    private bool wasUnlocked;
    private bool wasReady;
    private readonly Dictionary<NPCBase, NpcState> npcs = new Dictionary<NPCBase, NpcState>();
    private float nextNpcScan;
    private readonly Dictionary<Object, float> lastUse = new Dictionary<Object, float>();
    private readonly Dictionary<System.Type, Object> abilities = new Dictionary<System.Type, Object>();
    private GameObject securityCamera;
    private bool wasWatching;
    private GameObject promptRoot, skillRoot;
    private UnityEngine.UI.Image promptFill;
    private int lastQuarter;
    private bool wasSkill;
    private MetalDetector detector;

    private class NpcState
    {
        public NPCInteractable interactable;
        public bool wanted;
        public Vector3 lastPosition;
        public float quietUntil;
    }

    // ----- Volumen (se guarda entre partidas) -----

    public static float General
    {
        get => PlayerPrefs.GetFloat(GeneralKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(GeneralKey, Mathf.Clamp01(value));
            AudioListener.volume = General;
        }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.6f);
        set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
    }

    // Sonido de interfaz: igual de fuerte esté donde esté la cámara.
    public static void PlayUi(AudioClip clip, float volume = 1f)
    {
        if (instance != null && clip != null)
            instance.ui.PlayOneShot(clip, volume);
    }

    // Sonido en un punto del banco: se oye más flojo cuanto más lejos.
    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (instance == null || clip == null)
            return;

        AudioSource source = instance.world[instance.nextWorld];
        instance.nextWorld = (instance.nextWorld + 1) % instance.world.Count;
        source.transform.position = position;
        source.PlayOneShot(clip, volume);
    }

    // ----- Montaje -----

    private void Awake()
    {
        instance = this;
        AudioListener.volume = General;

        ui = gameObject.AddComponent<AudioSource>();
        ui.playOnAwake = false;

        for (int i = 0; i < music.Length; i++)
        {
            music[i] = gameObject.AddComponent<AudioSource>();
            music[i].loop = true;
            music[i].playOnAwake = false;
            music[i].volume = 0f;
        }

        for (int i = 0; i < 10; i++)
        {
            var go = new GameObject("Sonido3D");
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = 30f;
            world.Add(source);
        }

        // La música son 20 segundos de audio: se calcula en otro hilo para no dar tirones al arrancar.
        lobbyTask = Task.Run(() => HeistSounds.RenderLobbyMusic());
        bankTask = Task.Run(() => HeistSounds.RenderBankMusic());
    }

    private void Update()
    {
        UpdateMusic();
        SilenceSecurityCamera();

        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsClient)
        {
            lastScore = int.MinValue;
            wasUnlocked = wasReady = false;
            return;
        }

        WatchScore();
        WatchLobby(network);
        WatchNpcs();
        WatchAbilities();
        WatchPunch(network);
        WatchTask();
        GiveDetectorAnAlarm();
    }

    // ----- Música -----

    private void UpdateMusic()
    {
        if (lobbyClip == null && lobbyTask != null && lobbyTask.IsCompleted)
            lobbyClip = HeistSounds.MakeClip("music_lobby", lobbyTask.Result);
        if (bankClip == null && bankTask != null && bankTask.IsCompleted)
            bankClip = HeistSounds.MakeClip("music_bank", bankTask.Result);

        bool inGame = LobbyManager.Instance != null && LobbyManager.Instance.IsSpawned && LobbyManager.Instance.unlocked.Value;
        AudioClip wanted = inGame ? bankClip : lobbyClip;
        int slot = inGame ? 1 : 0;

        if (wanted != null && music[slot].clip != wanted)
        {
            music[slot].clip = wanted;
            music[slot].Play();
        }

        musicPlaying = wanted != null ? slot : -1;
        for (int i = 0; i < music.Length; i++)
        {
            float target = i == musicPlaying ? MusicLevel * Music : 0f;
            music[i].volume = Mathf.MoveTowards(music[i].volume, target, Time.unscaledDeltaTime * 0.4f);
            if (music[i].volume <= 0f && i != musicPlaying && music[i].isPlaying)
                music[i].Stop();
        }
    }

    // ----- Partida -----

    private void WatchScore()
    {
        ManagerPuntuacion score = ManagerPuntuacion.Instance;
        if (score == null || !score.IsSpawned)
            return;

        int value = score.puntuacion.Value;
        if (lastScore != int.MinValue && value != lastScore)
            PlayUi(value > lastScore ? HeistSounds.Coin : HeistSounds.Fail, 0.8f);
        lastScore = value;
    }

    private void WatchLobby(NetworkManager network)
    {
        LobbyManager lobby = LobbyManager.Instance;
        bool unlocked = lobby != null && lobby.IsSpawned && lobby.unlocked.Value;
        if (unlocked && !wasUnlocked)
            PlayUi(HeistSounds.Start, 0.9f);
        wasUnlocked = unlocked;

        RoleManager roles = RoleManager.Instance;
        bool ready = roles != null && roles.IsSpawned && roles.IsPlayerReady(network.LocalClientId);
        if (ready && !wasReady && !unlocked)
            PlayUi(HeistSounds.Ready, 0.8f);
        wasReady = ready;
    }

    private void WatchNpcs()
    {
        if (Time.unscaledTime >= nextNpcScan)
        {
            nextNpcScan = Time.unscaledTime + 0.25f;
            foreach (NPCBase npc in FindObjectsByType<NPCBase>(FindObjectsSortMode.None))
            {
                if (npcs.ContainsKey(npc) || !npc.IsSpawned)
                    continue;

                // Cada cliente que entra hace sonar la campanilla de la puerta.
                npcs[npc] = new NpcState { interactable = npc.GetComponent<NPCInteractable>(), lastPosition = npc.transform.position };
                if (wasUnlocked)
                    PlayAt(HeistSounds.DoorBell, npc.transform.position, 0.7f);
            }
        }

        List<NPCBase> gone = null;
        foreach (var pair in npcs)
        {
            NPCBase npc = pair.Key;
            NpcState state = pair.Value;
            if (npc == null || !npc.IsSpawned)
            {
                (gone ??= new List<NPCBase>()).Add(npc);
                continue;
            }

            Vector3 position = npc.transform.position;

            // Pide que le atiendan.
            bool wanted = state.interactable != null && state.interactable.canBeServed.Value;
            if (wanted && !state.wanted)
                PlayAt(HeistSounds.Request, position + Vector3.up * 1.6f, 0.8f);
            state.wanted = wanted;

            // Puñetazo: el NPC sale disparado a unos 7 m/s, el doble de lo que anda (la posición llega a todos los clientes).
            // Después se queda callado 2,5 s para no sonar otra vez cuando NPCBase lo recoloca al levantarse.
            Vector3 moved = position - state.lastPosition;
            moved.y = 0f;
            state.lastPosition = position;
            if (Time.deltaTime > 0f && moved.magnitude / Time.deltaTime > 5f && Time.time >= state.quietUntil)
            {
                PlayAt(HeistSounds.Bonk, position + Vector3.up, 1f);
                state.quietUntil = Time.time + 2.5f;
            }
        }

        if (gone != null)
            foreach (NPCBase npc in gone)
                npcs.Remove(npc);
    }

    // Las habilidades son de la escena y cada cliente maneja la suya: si su recarga se reinicia, la acaba de usar.
    private void WatchAbilities()
    {
        Ability<BlueRoleAbility>(HeistSounds.Calm);
        Ability<GreenRoleAbility>(HeistSounds.Sprint);
        Ability<YellowRoleAbility>(HeistSounds.Whistle);

        bool watching = securityCamera != null && securityCamera.activeInHierarchy;
        if (watching != wasWatching)
            PlayUi(HeistSounds.Shutter, 0.7f);
        wasWatching = watching;
    }

    // La cámara de seguridad del rojo lleva su propio AudioListener y estaba activa a la vez que la del jugador
    // (en el lobby y al mirar por ella, porque solo se apaga el componente Camera del jugador): Unity avisaba
    // de "2 audio listeners". Se apaga el suyo y se sigue oyendo desde el jugador.
    private void SilenceSecurityCamera()
    {
        if (securityCamera != null)
            return;

        var cams = FindAnyObjectByType<RedSecurityCameras>();
        Camera cam = cams != null ? ReadField(cams, "securityCamera") as Camera : null;
        if (cam == null)
            return;

        securityCamera = cam.gameObject;
        var listener = securityCamera.GetComponent<AudioListener>();
        if (listener != null)
            listener.enabled = false;
    }

    private void Ability<T>(AudioClip clip) where T : Object
    {
        if (!abilities.TryGetValue(typeof(T), out Object ability) || ability == null)
            abilities[typeof(T)] = ability = FindAnyObjectByType<T>();
        if (ability == null || !(ReadField(ability, "nextUseTime") is float next))
            return;

        if (lastUse.TryGetValue(ability, out float before) && next > before + 0.01f)
            PlayUi(clip, 0.8f);
        lastUse[ability] = next;
    }

    private void WatchPunch(NetworkManager network)
    {
        // Mismo clic que PlayerPunch; si el ratón está sobre un menú, es un clic de menú, no un puñetazo.
        if (!Input.GetMouseButtonDown(0) || network.LocalClient == null || network.LocalClient.PlayerObject == null)
            return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        PlayAt(HeistSounds.Swing, network.LocalClient.PlayerObject.transform.position + Vector3.up, 0.6f);
    }

    private void WatchTask()
    {
        InteractionUI prompt = InteractionUI.Instance;
        if (prompt == null)
            return;

        if (promptRoot == null)
        {
            promptRoot = ReadField(prompt, "root") as GameObject;
            skillRoot = ReadField(prompt, "skillCheckRoot") as GameObject;
            promptFill = ReadField(prompt, "fillImage") as UnityEngine.UI.Image;
        }

        // Un tic cada cuarto de la barra mientras haces la tarea.
        int quarter = promptRoot != null && promptRoot.activeInHierarchy && promptFill != null ? Mathf.FloorToInt(promptFill.fillAmount * 4f) : 0;
        if (quarter > lastQuarter && quarter < 4)
            PlayUi(HeistSounds.Tick, 0.8f);
        lastQuarter = quarter;

        bool skill = skillRoot != null && skillRoot.activeInHierarchy;
        if (skill && !wasSkill)
            PlayUi(HeistSounds.Alert, 0.8f);
        wasSkill = skill;
    }

    // El detector de metales ya tenía hueco para un AudioSource ("alarmSound") pero estaba vacío.
    private void GiveDetectorAnAlarm()
    {
        if (detector != null)
            return;

        detector = FindAnyObjectByType<MetalDetector>();
        if (detector == null || detector.alarmSound != null)
            return;

        Transform at = detector.center != null ? detector.center : detector.transform;
        var source = new GameObject("AlarmaDetector").AddComponent<AudioSource>();
        source.transform.SetParent(at, false);
        source.clip = HeistSounds.Alarm;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 4f;
        source.maxDistance = 35f;
        source.volume = 0.7f;
        detector.alarmSound = source;
    }

    private static object ReadField(object owner, string name)
    {
        FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return field != null ? field.GetValue(owner) : null;
    }
}
