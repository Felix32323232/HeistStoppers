using TMPro;
using Unity.Netcode;
using UnityEngine;
using static HeistUITheme;

// Menú de pausa (Escape) con pestañas:
//   MI ROL        qué hace tu rol y su habilidad (también con la I);
//   CAMBIAR ROL   el menú de cambio de rol del equipo (RoleSwapUI), metido aquí dentro;
//   ESTADÍSTICAS  las estadísticas del jugador guardadas en Cloud Save (también con TAB);
//   AJUSTES       la privacidad de Analytics y los controles.
// Es multijugador, así que la partida no se congela: mientras está abierto solo se libera
// el ratón y se ignoran la cámara y el puñetazo de tu jugador, para poder hacer clic.
public class PauseMenuUI : MonoBehaviour
{
    private enum Tab { MiRol, Rol, Estadisticas, Ajustes }

    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private KeyCode statsKey = KeyCode.Tab;
    [SerializeField] private KeyCode roleInfoKey = KeyCode.I;
    [SerializeField] private KeyCode waveKey = KeyCode.F9;
    [SerializeField] private KeyCode syncKey = KeyCode.F5;

    private GameObject pauseRoot;
    private RectTransform[] pages;
    private UnityEngine.UI.Button[] tabButtons;
    private TMP_Text rolHint;
    private TMP_Text[] statValues;
    private TMP_Text[] roleValues;
    private TMP_Text statsStatus;
    private UnityEngine.UI.Button consentButton;
    private GameObject debugRow;
    private TMP_Text generalValue;
    private TMP_Text musicValue;
    private TMP_Text debugStatus;
    private GameObject privacyPrompt;
    private AnalyticsConsentManager consent;

    private RoleSwapUI roleSwap;
    private GameObject escPanel;
    private GameObject changePanel;
    private bool escWasOpen;
    private bool changeWasOpen;

    private bool open;
    private Tab tab;
    private float nextRefresh;

    // Lo que se cambia al abrir y se devuelve al cerrar.
    private CursorLockMode savedLock;
    private bool savedVisible;
    private StarterAssets.StarterAssetsInputs pausedInput;
    private bool savedCursorLocked;
    private bool savedLookInput;
    private PlayerPunch pausedPunch;

    private void Start()
    {
        consent = AnalyticsConsentManager.Instance;

        var canvasGo = new GameObject("[HeistUI Canvas]", typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvasGo.layer = 5;

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildPause(canvasGo.transform);
        BuildPrivacyPrompt(canvasGo.transform);
        AdoptRoleSwapMenu();

        pauseRoot.SetActive(false);
    }

    private void LateUpdate()
    {
        // Va en LateUpdate para ver lo que RoleSwapUI ha hecho este mismo frame con Escape.
        bool escOpen = escPanel != null && escPanel.activeSelf;
        bool changeOpen = changePanel != null && changePanel.activeSelf;
        bool pausePressed = Input.GetKeyDown(pauseKey);

        if (changeOpen && !changeWasOpen)
            GameAudio.PlayUi(HeistSounds.Notify);

        if (escOpen && !escWasOpen)
        {
            // RoleSwapUI ha abierto su menú: con Escape, o solo por una solicitud de cambio.
            if (open && pausePressed && !changeOpen)
                Close(true);
            else
                Open(Tab.Rol);
        }
        else if (!escOpen && escWasOpen)
        {
            // RoleSwapUI lo ha cerrado (Escape, cambio de rol hecho o fin de la partida).
            if (open)
                Close(false);
        }
        else if (changeOpen && !changeWasOpen)
        {
            Open(Tab.Rol);
        }
        else if (pausePressed)
        {
            if (open)
                Close(true);
            else
                Open(Tab.Estadisticas);
        }
        else if (Input.GetKeyDown(statsKey) && !Typing())
        {
            if (open && tab == Tab.Estadisticas)
                Close(true);
            else
                Open(Tab.Estadisticas);
        }
        else if (Input.GetKeyDown(roleInfoKey) && !Typing())
        {
            if (open && tab == Tab.MiRol)
                Close(true);
            else
                Open(Tab.MiRol);
        }

        escWasOpen = escPanel != null && escPanel.activeSelf;
        changeWasOpen = changePanel != null && changePanel.activeSelf;

        if (Input.GetKeyDown(syncKey))
            Sync();

        if (Input.GetKeyDown(waveKey) && !Typing())
            SpawnWave();

        if (privacyPrompt != null)
            privacyPrompt.SetActive(!open && consent != null && !consent.HasAnswered);

        if (open && Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }
    }

    // ----- Abrir y cerrar -----

    private void Open(Tab newTab)
    {
        if (!open)
        {
            open = true;
            pauseRoot.SetActive(true);
            SuspendPlayerInput();
            GameAudio.PlayUi(HeistSounds.Open, 0.7f);
        }

        SetTab(newTab);
        Refresh();
    }

    private void Close(bool closeRoleMenu)
    {
        if (open)
            GameAudio.PlayUi(HeistSounds.Close, 0.6f);

        open = false;
        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (closeRoleMenu && escPanel != null && escPanel.activeSelf && roleSwap != null)
        {
            // CerrarMenu es privado en RoleSwapUI; SendMessage lo llama sin tener que modificar ese script.
            roleSwap.SendMessage("CerrarMenu", SendMessageOptions.DontRequireReceiver);
            if (escPanel.activeSelf)
                escPanel.SetActive(false);
        }

        escWasOpen = escPanel != null && escPanel.activeSelf;
        ResumePlayerInput();
    }

    private void SuspendPlayerInput()
    {
        savedLock = Cursor.lockState;
        savedVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        NetworkObject player = NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null
            ? NetworkManager.Singleton.LocalClient.PlayerObject
            : null;

        if (player == null)
            return;

        pausedInput = player.GetComponentInChildren<StarterAssets.StarterAssetsInputs>();
        if (pausedInput != null)
        {
            savedCursorLocked = pausedInput.cursorLocked;
            savedLookInput = pausedInput.cursorInputForLook;
            pausedInput.cursorLocked = false;
            pausedInput.cursorInputForLook = false;
            pausedInput.LookInput(Vector2.zero);
        }

        // Si no, cada clic en el menú sería también un puñetazo.
        pausedPunch = player.GetComponent<PlayerPunch>();
        if (pausedPunch != null && pausedPunch.enabled)
            pausedPunch.enabled = false;
        else
            pausedPunch = null;
    }

    private void ResumePlayerInput()
    {
        if (pausedInput != null)
        {
            pausedInput.cursorLocked = savedCursorLocked;
            pausedInput.cursorInputForLook = savedLookInput;
        }

        if (pausedPunch != null)
            pausedPunch.enabled = true;

        pausedInput = null;
        pausedPunch = null;
        Cursor.lockState = savedLock;
        Cursor.visible = savedVisible;
    }

    private void OnDisable()
    {
        if (open)
            Close(false);
    }

    // ----- Construcción -----

    private void BuildPause(Transform canvas)
    {
        RectTransform root = NewRect("Pausa", canvas);
        Stretch(root);
        SetImage(root.gameObject, null, Backdrop);
        pauseRoot = root.gameObject;

        Window(root, new Vector2(1060f, 760f), "PAUSA", Velvet, out RectTransform body);

        // Pestañas.
        RectTransform tabsRow = NewRect("Pestañas", body);
        tabsRow.anchorMin = new Vector2(0f, 1f);
        tabsRow.anchorMax = new Vector2(1f, 1f);
        tabsRow.pivot = new Vector2(0.5f, 1f);
        tabsRow.anchoredPosition = Vector2.zero;
        tabsRow.sizeDelta = new Vector2(0f, 72f);
        var row = tabsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.spacing = 12f;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = true;

        string[] names = { "MI ROL", "CAMBIAR ROL", "ESTADÍSTICAS", "AJUSTES" };
        tabButtons = new UnityEngine.UI.Button[names.Length];
        pages = new RectTransform[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            Tab target = (Tab)i;
            tabButtons[i] = Button(tabsRow, names[i], Neutral, Vector2.zero, new Vector2(300f, 72f), 32, () => SetTab(target));

            pages[i] = NewRect(names[i], body);
            Stretch(pages[i], 0f, 92f, 0f, 88f);
        }

        UnityEngine.UI.Button resume = Button(body, "CONTINUAR", Go, Vector2.zero, new Vector2(340f, 80f), 36, () => Close(true));
        var continueRt = (RectTransform)resume.transform;
        continueRt.anchorMin = continueRt.anchorMax = continueRt.pivot = new Vector2(0.5f, 0f);
        continueRt.anchoredPosition = Vector2.zero;

        pages[(int)Tab.MiRol].gameObject.AddComponent<RoleInfoPage>();
        BuildRolPage(pages[(int)Tab.Rol]);
        BuildStatsPage(pages[(int)Tab.Estadisticas]);
        BuildSettingsPage(pages[(int)Tab.Ajustes]);
    }

    private void BuildRolPage(RectTransform page)
    {
        rolHint = Label(page, "Podrás cambiar de rol cuando empiece la partida y estés listo.", 30, false, TextMid);
    }

    private static readonly string[] StatNames =
    {
        "PARTIDAS JUGADAS", "RÉCORD DE PUNTOS", "PUNTOS HISTÓRICOS", "TIEMPO JUGADO",
        "NPCS ATENDIDOS", "MISIONES", "NPCS PATEADOS", "JUGADORES PATEADOS"
    };

    private void BuildStatsPage(RectTransform page)
    {
        RectTransform grid = NewRect("Tarjetas", page);
        grid.anchorMin = new Vector2(0f, 1f);
        grid.anchorMax = new Vector2(1f, 1f);
        grid.pivot = new Vector2(0.5f, 1f);
        grid.anchoredPosition = Vector2.zero;
        grid.sizeDelta = new Vector2(0f, 222f);
        var layout = grid.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
        layout.cellSize = new Vector2(243f, 105f);
        layout.spacing = new Vector2(12f, 12f);
        layout.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
        layout.childAlignment = TextAnchor.UpperCenter;

        statValues = new TMP_Text[StatNames.Length];
        for (int i = 0; i < StatNames.Length; i++)
            statValues[i] = Card(grid, StatNames[i], Ink);

        TMP_Text byRole = Label(page, "POR ROL", 30, true, TextHi, TextAlignmentOptions.Left);
        byRole.rectTransform.anchorMin = new Vector2(0f, 1f);
        byRole.rectTransform.anchorMax = new Vector2(1f, 1f);
        byRole.rectTransform.pivot = new Vector2(0.5f, 1f);
        byRole.rectTransform.anchoredPosition = new Vector2(0f, -236f);
        byRole.rectTransform.sizeDelta = new Vector2(-8f, 36f);

        RectTransform roleRow = NewRect("Roles", page);
        roleRow.anchorMin = new Vector2(0f, 1f);
        roleRow.anchorMax = new Vector2(1f, 1f);
        roleRow.pivot = new Vector2(0.5f, 1f);
        roleRow.anchoredPosition = new Vector2(0f, -278f);
        roleRow.sizeDelta = new Vector2(0f, 105f);
        var roleLayout = roleRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        roleLayout.spacing = 12f;
        roleLayout.childControlWidth = roleLayout.childControlHeight = true;
        roleLayout.childForceExpandWidth = roleLayout.childForceExpandHeight = true;

        RoleManager.Role[] roles = { RoleManager.Role.Red, RoleManager.Role.Blue, RoleManager.Role.Green, RoleManager.Role.Yellow };
        string[] roleNames = { "ROJO", "AZUL", "VERDE", "AMARILLO" };
        roleValues = new TMP_Text[roles.Length];
        for (int i = 0; i < roles.Length; i++)
            roleValues[i] = Card(roleRow, roleNames[i], ForRole(roles[i]).Bottom);

        statsStatus = Label(page, "", 22, false, TextLow, TextAlignmentOptions.Left);
        statsStatus.rectTransform.anchorMin = Vector2.zero;
        statsStatus.rectTransform.anchorMax = new Vector2(1f, 0f);
        statsStatus.rectTransform.pivot = Vector2.zero;
        statsStatus.rectTransform.anchoredPosition = Vector2.zero;
        statsStatus.rectTransform.sizeDelta = new Vector2(-320f, 64f);

        UnityEngine.UI.Button sync = Button(page, "SINCRONIZAR", Info, Vector2.zero, new Vector2(290f, 68f), 30, Sync);
        var syncRt = (RectTransform)sync.transform;
        syncRt.anchorMin = syncRt.anchorMax = syncRt.pivot = new Vector2(1f, 0f);
        syncRt.anchoredPosition = Vector2.zero;
    }

    // Tarjeta con un título pequeño arriba y el valor grande debajo. Devuelve el texto del valor.
    private static TMP_Text Card(Transform parent, string title, Color border)
    {
        RectTransform card = NewRect(title, parent);
        Panel(card.gameObject, DuskRaised, border, 14, 4).raycastTarget = false;

        TMP_Text caption = Label(card, title, 20, false, TextMid);
        Stretch(caption.rectTransform, 10f, 58f, 10f, 8f);

        TMP_Text value = Label(card, "—", 40, true, TextHi);
        Stretch(value.rectTransform, 10f, 8f, 10f, 38f);
        ShrinkToFit(value);
        return value;
    }

    private void BuildSettingsPage(RectTransform page)
    {
        RectTransform row = NewRect("Privacidad", page);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = Vector2.zero;
        row.sizeDelta = new Vector2(0f, 130f);
        Panel(row.gameObject, DuskRaised, Ink, 14, 3).raycastTarget = false;

        TMP_Text title = Label(row, "Compartir datos de juego", 34, true, TextHi, TextAlignmentOptions.TopLeft);
        Stretch(title.rectTransform, 24f, 76f, 230f, 14f);
        TMP_Text desc = Label(row,
            "Datos anónimos con Unity Analytics (rol, misiones, tiempo de partida) para mejorar el juego. " +
            "Sin tu permiso no se envía nada.",
            21, false, TextMid, TextAlignmentOptions.TopLeft);
        Stretch(desc.rectTransform, 24f, 10f, 230f, 60f);
        ShrinkToFit(desc, 0.8f);

        consentButton = Button(row, "NO", Locked, Vector2.zero, new Vector2(180f, 80f), 36, ToggleConsent);
        var consentRt = (RectTransform)consentButton.transform;
        consentRt.anchorMin = consentRt.anchorMax = consentRt.pivot = new Vector2(1f, 0.5f);
        consentRt.anchoredPosition = new Vector2(-24f, 0f);

        BuildSoundRow(page);

        RectTransform keys = NewRect("Controles", page);
        keys.anchorMin = new Vector2(0f, 1f);
        keys.anchorMax = new Vector2(1f, 1f);
        keys.pivot = new Vector2(0.5f, 1f);
        keys.anchoredPosition = new Vector2(0f, -234f);
        keys.sizeDelta = new Vector2(0f, 162f);
        Panel(keys.gameObject, DuskRaised, Ink, 14, 3).raycastTarget = false;

        TMP_Text keysTitle = Label(keys, "CONTROLES", 30, true, TextHi, TextAlignmentOptions.TopLeft);
        Stretch(keysTitle.rectTransform, 24f, 112f, 24f, 12f);
        TMP_Text keysText = Label(keys,
            "<b>ESC</b>  Pausa          <b>I</b>  Tu rol          <b>TAB</b>  Estadísticas\n" +
            "<b>F5</b>  Sincronizar con la nube          <b>F6</b>  Privacidad\n" +
            "<b>1-4</b>  Cambiar de rol (pestaña CAMBIAR ROL)          <b>Y / N</b>  Responder a un cambio",
            24, false, TextMid, TextAlignmentOptions.TopLeft);
        keysText.lineSpacing = 6f;
        Stretch(keysText.rectTransform, 24f, 8f, 24f, 52f);
        ShrinkToFit(keysText, 0.8f);

        if (Debug.isDebugBuild)
            BuildDebugRow(page);
    }

    // Volumen general (todo el juego, pasos incluidos) y de la música, de 10 en 10.
    private void BuildSoundRow(RectTransform page)
    {
        RectTransform row = NewRect("Sonido", page);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -142f);
        row.sizeDelta = new Vector2(0f, 80f);
        Panel(row.gameObject, DuskRaised, Ink, 14, 3).raycastTarget = false;

        TMP_Text title = Label(row, "SONIDO", 30, true, TextHi, TextAlignmentOptions.Left);
        title.rectTransform.anchorMin = Vector2.zero;
        title.rectTransform.anchorMax = new Vector2(0f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 0.5f);
        title.rectTransform.anchoredPosition = new Vector2(24f, 0f);
        title.rectTransform.sizeDelta = new Vector2(150f, 0f);

        generalValue = Stepper(row, "GENERAL", new Vector2(-170f, 0f), step => GameAudio.General += step);
        musicValue = Stepper(row, "MÚSICA", new Vector2(250f, 0f), step => GameAudio.Music += step);
    }

    private TMP_Text Stepper(RectTransform row, string name, Vector2 position, System.Action<float> change)
    {
        RectTransform group = NewRect(name, row);
        Place(group, position, new Vector2(380f, 60f));

        TMP_Text label = Label(group, name, 24, false, TextMid, TextAlignmentOptions.Right);
        Place(label.rectTransform, new Vector2(-120f, 0f), new Vector2(140f, 50f));

        Button(group, "-", Neutral, new Vector2(-15f, 2f), new Vector2(56f, 50f), 40, () => { change(-0.1f); Refresh(); });
        TMP_Text value = Label(group, "", 28, true, TextHi);
        Place(value.rectTransform, new Vector2(62f, 0f), new Vector2(90f, 50f));
        Button(group, "+", Neutral, new Vector2(140f, 2f), new Vector2(56f, 50f), 40, () => { change(0.1f); Refresh(); });
        return value;
    }

    // Solo en el editor y en builds de desarrollo, y solo lo ve el host.
    private void BuildDebugRow(RectTransform page)
    {
        RectTransform row = NewRect("Debug", page);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, -408f);
        row.sizeDelta = new Vector2(0f, 64f);
        Panel(row.gameObject, DuskSunken, Gold, 14, 3).raycastTarget = false;
        debugRow = row.gameObject;

        TMP_Text title = Label(row, "DEBUG", 28, true, Gold, TextAlignmentOptions.Left, 0.22f);
        Stretch(title.rectTransform, 24f, 0f, 0f, 0f);
        title.rectTransform.anchorMax = new Vector2(0f, 1f);
        title.rectTransform.pivot = new Vector2(0f, 0.5f);
        title.rectTransform.anchoredPosition = new Vector2(24f, 0f);
        title.rectTransform.sizeDelta = new Vector2(110f, 0f);

        debugStatus = Label(row, "Oleada de NPCs ahora mismo (F9)", 22, false, TextMid, TextAlignmentOptions.Left);
        Stretch(debugStatus.rectTransform, 140f, 0f, 300f, 0f);
        ShrinkToFit(debugStatus, 0.7f);

        var button = Button(row, "SACAR OLEADA", Premium, Vector2.zero, new Vector2(260f, 52f), 26, SpawnWave);
        var rt = (RectTransform)button.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-12f, 2f);
    }

    private void SpawnWave()
    {
        NetworkManager network = NetworkManager.Singleton;
        NPCSpawner spawner = FindAnyObjectByType<NPCSpawner>();
        if (!Debug.isDebugBuild || network == null || !network.IsServer || spawner == null)
            return;

        bool started = LobbyManager.Instance != null && LobbyManager.Instance.unlocked.Value;
        if (started)
            spawner.SacarOleadaDebug();

        if (debugStatus != null)
            debugStatus.text = started ? "¡Oleada en camino! Salen por la puerta del banco." : "Empieza la partida primero.";
    }

    // Barra baja para no tapar las ventanas del menú mientras el jugador no ha respondido.
    private void BuildPrivacyPrompt(Transform canvas)
    {
        RectTransform bar = NewRect("Privacidad", canvas);
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0f, 24f);
        bar.sizeDelta = new Vector2(1180f, 150f);
        Panel(bar.gameObject, Dusk, Jade.Bottom, 18, 4);
        privacyPrompt = bar.gameObject;

        TMP_Text title = Label(bar, "PRIVACIDAD", 32, true, TextHi, TextAlignmentOptions.TopLeft);
        Stretch(title.rectTransform, 24f, 100f, 460f, 12f);

        TMP_Text text = Label(bar,
            "HeistStoppers usa Unity Analytics para recoger datos anónimos de juego (rol, misiones, tiempo de partida). " +
            "Puedes cambiarlo cuando quieras en Pausa > Ajustes o con F6.",
            20, false, TextMid, TextAlignmentOptions.TopLeft);
        Stretch(text.rectTransform, 24f, 12f, 460f, 52f);

        UnityEngine.UI.Button accept = Button(bar, "ACEPTAR", Go, Vector2.zero, new Vector2(200f, 72f), 30, () => AnswerConsent(true));
        UnityEngine.UI.Button decline = Button(bar, "RECHAZAR", Neutral, Vector2.zero, new Vector2(200f, 72f), 30, () => AnswerConsent(false));
        PinRight((RectTransform)accept.transform, -236f);
        PinRight((RectTransform)decline.transform, -24f);
    }

    private static void PinRight(RectTransform rt, float x)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
    }

    // Mete el menú de cambio de rol del equipo (panelMenuESC y panelSolicitud) en la pestaña ROL.
    // RoleSwapUI lo sigue abriendo, cerrando y rellenando igual que antes.
    private void AdoptRoleSwapMenu()
    {
        roleSwap = FindAnyObjectByType<RoleSwapUI>(FindObjectsInactive.Include);
        if (roleSwap == null)
            return;

        RectTransform page = pages[(int)Tab.Rol];

        escPanel = HeistUISkin.Field<GameObject>(roleSwap, "panelMenuESC");
        if (escPanel != null)
        {
            var rt = (RectTransform)escPanel.transform;
            rt.SetParent(page, false);
            Stretch(rt);

            var background = escPanel.GetComponent<UnityEngine.UI.Image>();
            if (background != null)
                background.enabled = false;

            TMP_Text current = HeistUISkin.Field<TMP_Text>(roleSwap, "textoRolActual");
            if (current != null)
            {
                Place(current.rectTransform, new Vector2(0f, 150f), new Vector2(900f, 60f));
                StyleText(current, 44, true, TextHi, 0.25f);
                current.alignment = TextAlignmentOptions.Center;
            }

            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonRojo"), null, Danger, new Vector2(-205f, 48f), new Vector2(390f, 104f), 32);
            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonAzul"), null, Info, new Vector2(205f, 48f), new Vector2(390f, 104f), 32);
            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonVerde"), null, Go, new Vector2(-205f, -70f), new Vector2(390f, 104f), 32);
            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonAmarillo"), null, Premium, new Vector2(205f, -70f), new Vector2(390f, 104f), 32);

            TMP_Text status = HeistUISkin.Field<TMP_Text>(roleSwap, "textoEstado");
            if (status != null)
            {
                Place(status.rectTransform, new Vector2(0f, -160f), new Vector2(900f, 50f));
                StyleText(status, 26, false, TextMid, 0f);
                status.alignment = TextAlignmentOptions.Center;
                if (status.text == "New Text")
                    status.text = "Pulsa 1, 2, 3 o 4 o haz clic. Si el rol está ocupado, se le pide el cambio.";
            }
        }

        changePanel = HeistUISkin.Field<GameObject>(roleSwap, "panelSolicitud");
        if (changePanel != null)
        {
            var rt = (RectTransform)changePanel.transform;
            rt.SetParent(page, false);
            Stretch(rt, 40f, 10f, 40f, 10f);
            Panel(changePanel, DuskRaised, Premium.Bottom, 18, 5).raycastTarget = true;

            TMP_Text request = HeistUISkin.Field<TMP_Text>(roleSwap, "textoSolicitud");
            if (request != null)
            {
                Place(request.rectTransform, new Vector2(0f, 60f), new Vector2(820f, 200f));
                StyleText(request, 32, false, TextHi, 0f);
                request.alignment = TextAlignmentOptions.Center;
            }

            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonAceptar"), "ACEPTAR (Y)", Go, new Vector2(-170f, -120f), new Vector2(310f, 84f), 32);
            HeistUISkin.PlaceButton(HeistUISkin.Field<UnityEngine.UI.Button>(roleSwap, "botonRechazar"), "RECHAZAR (N)", Danger, new Vector2(170f, -120f), new Vector2(310f, 84f), 32);
        }

        escWasOpen = escPanel != null && escPanel.activeSelf;
        changeWasOpen = changePanel != null && changePanel.activeSelf;
    }

    // ----- Estado -----

    private void SetTab(Tab newTab)
    {
        tab = newTab;

        // Si la pausa se abrió con I o TAB, el menú de cambio de rol del equipo sigue cerrado: se abre aquí,
        // solo cuando RoleSwapUI lo permite (partida empezada, listo y con rol), o lo cerraría él mismo.
        if (tab == Tab.Rol && escPanel != null && !escPanel.activeSelf && roleSwap != null && CanSwapRole())
        {
            roleSwap.SendMessage("AbrirMenu", SendMessageOptions.DontRequireReceiver);
            escWasOpen = escPanel.activeSelf;
        }

        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].gameObject.SetActive(i == (int)tab);
            SetSlab(tabButtons[i], i == (int)tab ? Premium : Neutral);
        }
    }

    private void Refresh()
    {
        if (rolHint != null)
            rolHint.gameObject.SetActive(escPanel == null || !escPanel.activeSelf);

        if (debugRow != null)
            debugRow.SetActive(NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer);

        if (generalValue != null)
            generalValue.text = Mathf.RoundToInt(GameAudio.General * 100f) + "%";
        if (musicValue != null)
            musicValue.text = Mathf.RoundToInt(GameAudio.Music * 100f) + "%";

        bool consentOn = consent != null && consent.HasConsent;
        SetSlab(consentButton, consentOn ? Go : Locked);
        consentButton.GetComponentInChildren<TMP_Text>().text = consentOn ? "SÍ" : "NO";

        if (tab != Tab.Estadisticas)
            return;

        PlayerStatsTracker tracker = PlayerStatsTracker.Local;
        string playerId = UnityServicesInitializer.PlayerId ?? "sin sesión";

        if (tracker == null)
        {
            foreach (TMP_Text value in statValues)
                value.text = "—";
            foreach (TMP_Text value in roleValues)
                value.text = "—";

            statsStatus.text = "Entra en una partida para cargar tus estadísticas de la nube.\nPlayerId: " + playerId;
            return;
        }

        PlayerStats s = tracker.Current;
        statValues[0].text = s.matchesPlayed.ToString();
        statValues[1].text = s.bestScore.ToString();
        statValues[2].text = s.totalScore.ToString();
        statValues[3].text = FormatTime(s.secondsPlayed);
        statValues[4].text = s.npcsInteracted.ToString();
        statValues[5].text = s.missionsCompleted.ToString();
        statValues[6].text = s.npcsKicked.ToString();
        statValues[7].text = s.playersKicked.ToString();

        roleValues[0].text = RoleLine(s.matchesRed, s.secondsRed);
        roleValues[1].text = RoleLine(s.matchesBlue, s.secondsBlue);
        roleValues[2].text = RoleLine(s.matchesGreen, s.secondsGreen);
        roleValues[3].text = RoleLine(s.matchesYellow, s.secondsYellow);

        statsStatus.text = "Cloud Save: " + tracker.Status + (tracker.InMatch ? " (en partida)" : "") +
                           "\nPlayerId: " + playerId;
    }

    private static string RoleLine(int matches, float seconds)
    {
        return $"{matches} · {FormatTime(seconds)}";
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return total >= 3600
            ? $"{total / 3600}h {total / 60 % 60:00}m"
            : $"{total / 60}:{total % 60:00}";
    }

    private static bool CanSwapRole()
    {
        RoleManager roles = RoleManager.Instance;
        NetworkManager network = NetworkManager.Singleton;
        if (roles == null || !roles.IsSpawned || network == null || !network.IsConnectedClient)
            return false;

        ulong me = network.LocalClientId;
        return roles.gameStarted.Value && roles.IsPlayerReady(me) && roles.GetRole(me) != RoleManager.Role.None;
    }

    // Escribiendo el código de Relay, la I y el TAB son letras, no atajos.
    private static bool Typing()
    {
        var events = UnityEngine.EventSystems.EventSystem.current;
        GameObject selected = events != null ? events.currentSelectedGameObject : null;
        var input = selected != null ? selected.GetComponent<TMP_InputField>() : null;
        return input != null && input.isFocused;
    }

    private static void Sync()
    {
        if (PlayerStatsTracker.Local != null)
            PlayerStatsTracker.Local.Sync();
    }

    private void ToggleConsent()
    {
        if (consent != null)
        {
            if (consent.HasConsent)
                consent.RevokeConsent();
            else
                consent.OnAcceptConsent();
        }

        Refresh();
    }

    private void AnswerConsent(bool granted)
    {
        if (consent == null)
            return;

        if (granted)
            consent.OnAcceptConsent();
        else
            consent.OnDeclineConsent();
    }
}
