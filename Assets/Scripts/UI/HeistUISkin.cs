using System.Reflection;
using TMPro;
using UnityEngine;
using static HeistUITheme;

// Pasa la interfaz que ya está en la escena al estilo del juego sin tocar la escena
// ni los scripts del equipo: lee las referencias que ya usan LobbyUI, RoleSelectionUI,
// InteractionUI, ManagerPuntuacion y LobbyManager, y cambia solo su aspecto y su colocación.
public static class HeistUISkin
{
    public static void Apply()
    {
        // El Canvas principal estaba en Constant Pixel Size: en ventanas más pequeñas que 1920x1080
        // (la Game view del editor, por ejemplo) todo salía a tamaño completo y se montaba.
        foreach (var scaler in Object.FindObjectsByType<UnityEngine.UI.CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (scaler.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize)
                continue;

            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        LobbyUI lobby = Find<LobbyUI>();
        if (lobby != null)
            SkinLobby(lobby);

        RoleSelectionUI roles = Find<RoleSelectionUI>();
        if (roles != null)
            SkinRoleSelection(roles);

        InteractionUI interaction = Find<InteractionUI>();
        if (interaction != null)
            SkinInteraction(interaction);

        ManagerPuntuacion score = Find<ManagerPuntuacion>();
        if (score != null)
            Chip(Field<TMP_Text>(score, "textoPuntuacion"), new Vector2(0.5f, 1f), new Vector2(0f, -20f), 40, true, null, Gold);

        LobbyManager lobbyRoom = Find<LobbyManager>();
        if (lobbyRoom != null)
            Chip(Field<TMP_Text>(lobbyRoom, "counterText"), new Vector2(0f, 1f), new Vector2(24f, -24f), 34, true, "JUGADORES", Ink);
    }

    private static void SkinLobby(LobbyUI lobby)
    {
        GameObject init = Field<GameObject>(lobby, "initButtons");
        if (init != null)
        {
            WindowOnPanel(init, new Vector2(660f, 430f), "HEIST STOPPERS", Orchid);
            PlaceButton(Field<UnityEngine.UI.Button>(lobby, "hostButton"), "CREAR PARTIDA", Go, new Vector2(0f, 10f), new Vector2(460f, 88f), 36);
            PlaceButton(Field<UnityEngine.UI.Button>(lobby, "clientButton"), "UNIRSE CON CÓDIGO", Info, new Vector2(0f, -100f), new Vector2(460f, 88f), 36);
        }

        GameObject join = Field<GameObject>(lobby, "joinButtons");
        if (join != null)
        {
            WindowOnPanel(join, new Vector2(660f, 430f), "UNIRSE A PARTIDA", Lagoon);
            SkinInput(Field<TMP_InputField>(lobby, "codigoIntroducido"), new Vector2(0f, 30f), new Vector2(480f, 84f));
            PlaceButton(Field<UnityEngine.UI.Button>(lobby, "backButton"), "VOLVER", Neutral, new Vector2(-125f, -105f), new Vector2(230f, 80f), 32);
            PlaceButton(Field<UnityEngine.UI.Button>(lobby, "joinPartyButton"), "ENTRAR", Go, new Vector2(125f, -105f), new Vector2(230f, 80f), 32);
        }

        // Arriba a la izquierda, bajo JUGADORES: abajo lo tapaba la barra de privacidad.
        Chip(Field<TMP_Text>(lobby, "codigoGenerado"), new Vector2(0f, 1f), new Vector2(24f, -96f), 30, false, null, Ink);
    }

    private static void SkinRoleSelection(RoleSelectionUI roles)
    {
        GameObject selection = Field<GameObject>(roles, "panelSeleccionRol");
        if (selection != null)
        {
            WindowOnPanel(selection, new Vector2(940f, 560f), "ELIGE TU ROL", Denim);
            RoleButton(Field<UnityEngine.UI.Button>(roles, "botonRojo"), RoleManager.Role.Red, new Vector2(-215f, 75f));
            RoleButton(Field<UnityEngine.UI.Button>(roles, "botonAzul"), RoleManager.Role.Blue, new Vector2(215f, 75f));
            RoleButton(Field<UnityEngine.UI.Button>(roles, "botonVerde"), RoleManager.Role.Green, new Vector2(-215f, -75f));
            RoleButton(Field<UnityEngine.UI.Button>(roles, "botonAmarillo"), RoleManager.Role.Yellow, new Vector2(215f, -75f));

            TMP_Text hint = Label(selection.transform, "Haz clic en un rol o pulsa 1, 2, 3 o 4", 26, false, TextLow);
            Place(hint.rectTransform, new Vector2(0f, -205f), new Vector2(860f, 40f));

            if (Debug.isDebugBuild)
                DebugCard(selection.transform);
        }

        // panelListo solo tiene un botón sin acción que muestra "PULSA ESPACIO...": se pinta como tarjeta, no como botón.
        GameObject ready = Field<GameObject>(roles, "panelListo");
        TMP_Text readyText = Field<TMP_Text>(roles, "textoListo");
        if (ready != null)
        {
            WindowOnPanel(ready, new Vector2(780f, 330f), "¿PREPARADO?", Tangerine);

            var card = readyText != null ? readyText.GetComponentInParent<UnityEngine.UI.Button>(true) : null;
            if (card != null)
            {
                Place((RectTransform)card.transform, new Vector2(0f, -40f), new Vector2(660f, 160f));
                Panel(card.gameObject, DuskRaised, Gold, 14, 4);
                card.transition = UnityEngine.UI.Selectable.Transition.None;
            }

            StyleText(readyText, 36, true, TextHi, 0.25f);
            if (readyText != null)
            {
                readyText.alignment = TextAlignmentOptions.Center;
                Stretch(readyText.rectTransform, 16f, 12f, 16f, 12f);
            }
        }

        // textoEstado y estadoSala son el mismo texto: arriba a la derecha.
        TMP_Text status = Field<TMP_Text>(roles, "textoEstado");
        Chip(status, Vector2.one, new Vector2(-24f, -24f), 28, false, null, Ink);
        if (status != null)
            status.alignment = TextAlignmentOptions.Left;
    }

    private static void SkinInteraction(InteractionUI interaction)
    {
        var fill = Field<UnityEngine.UI.Image>(interaction, "fillImage");
        if (fill != null)
        {
            var circle = fill.transform.parent != null ? fill.transform.parent.GetComponent<UnityEngine.UI.Image>() : null;
            if (circle != null)
                SetImage(circle.gameObject, CircleSprite(Dusk, Ink, 5), Color.white).raycastTarget = false;

            // Solo cambia el dibujo: el tipo Filled y el fillAmount siguen siendo los del juego.
            fill.sprite = CircleSprite(Color.white, Color.white, 0);
            fill.color = Go.Bottom;
            fill.rectTransform.offsetMin = new Vector2(7f, 7f);
            fill.rectTransform.offsetMax = new Vector2(-7f, -7f);
        }

        GameObject root = Field<GameObject>(interaction, "root");
        if (root != null)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                StyleText(text, text.fontSize, true, TextHi, 0.3f);

            // La tecla iba pequeña y entre comillas en el borde del círculo: ahora es una E grande en el centro.
            Transform key = root.transform.Find("KeyLabel");
            var circleRt = fill != null ? fill.transform.parent as RectTransform : null;
            TMP_Text keyText = key != null ? key.GetComponent<TMP_Text>() : null;
            if (keyText != null && circleRt != null)
            {
                RectTransform rt = keyText.rectTransform;
                rt.anchorMin = circleRt.anchorMin;
                rt.anchorMax = circleRt.anchorMax;
                rt.pivot = circleRt.pivot;
                rt.anchoredPosition = circleRt.anchoredPosition;
                rt.sizeDelta = circleRt.sizeDelta;
                rt.SetAsLastSibling();

                keyText.text = keyText.text.Trim('"', ' ');
                StyleText(keyText, 38, true, TextHi, 0.35f);
                keyText.alignment = TextAlignmentOptions.Center;
                keyText.margin = Vector4.zero;
            }
        }

        var zone = Field<UnityEngine.UI.Image>(interaction, "skillZoneImage");
        GameObject skillRoot = Field<GameObject>(interaction, "skillCheckRoot");
        if (zone != null && skillRoot != null)
        {
            zone.sprite = RingSprite();
            zone.color = Gold;

            RectTransform needle = Field<RectTransform>(interaction, "needle");
            foreach (var image in skillRoot.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (image == zone || (needle != null && image.transform == needle))
                    continue;

                // El fondo iba por encima de la zona y la tapaba: ahora es un anillo oscuro detrás.
                image.sprite = RingSprite();
                image.type = UnityEngine.UI.Image.Type.Simple;
                image.color = new Color(Dusk.r, Dusk.g, Dusk.b, 0.92f);
                image.transform.SetAsFirstSibling();
            }
        }
    }

    // ----- Ayudas -----

    // Un panel de pantalla completa pasa a ser un fondo oscurecido con una ventana centrada detrás de sus hijos.
    // A la derecha de "Elige tu rol", para probar el juego sin más jugadores.
    private static void DebugCard(Transform parent)
    {
        RectTransform card = NewRect("DebugEmpezarSolo", parent);
        Place(card, new Vector2(650f, 0f), new Vector2(290f, 320f));
        Panel(card.gameObject, DuskSunken, Gold, 18, 3);
        var debug = card.gameObject.AddComponent<DebugStartCard>();

        TMP_Text title = Label(card, "DEBUG", 36, true, Gold);
        Place(title.rectTransform, new Vector2(0f, 112f), new Vector2(260f, 50f));

        TMP_Text text = Label(card, "Empieza la partida aunque estés solo. Solo lo ve el host, en el editor o en builds de desarrollo.", 21, false, TextMid);
        Place(text.rectTransform, new Vector2(0f, 22f), new Vector2(250f, 130f));
        text.textWrappingMode = TextWrappingModes.Normal;

        Button(card, "EMPEZAR SOLO", Premium, new Vector2(0f, -100f), new Vector2(250f, 84f), 32, debug.EmpezarSolo);
    }

    public static RectTransform WindowOnPanel(GameObject panel, Vector2 size, string title, Slab header)
    {
        var image = panel.GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            image.sprite = null;
            image.color = Backdrop;
            image.raycastTarget = true;
        }

        RectTransform window = Window(panel.transform, size, title, header, out _);
        window.SetAsFirstSibling();
        return window;
    }

    public static void PlaceButton(UnityEngine.UI.Button button, string text, Slab slab, Vector2 position, Vector2 size, float fontSize)
    {
        if (button == null)
            return;

        Place((RectTransform)button.transform, position, size);
        StyleButton(button, slab, fontSize);

        if (text != null)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.text = text;
        }
    }

    public static void RoleButton(UnityEngine.UI.Button button, RoleManager.Role role, Vector2 position)
    {
        // El texto ("ROJO (LIBRE)"...) lo sigue escribiendo el script del equipo.
        PlaceButton(button, null, ForRole(role), position, new Vector2(400f, 130f), 36);
    }

    private static void SkinInput(TMP_InputField input, Vector2 position, Vector2 size)
    {
        if (input == null)
            return;

        Place((RectTransform)input.transform, position, size);
        Panel(input.gameObject, DuskSunken, Ink, 12, 3);
        input.fontAsset = Body;
        input.pointSize = 34;
        input.customCaretColor = true;
        input.caretColor = TextHi;
        input.caretWidth = 3;
        input.selectionColor = new Color(0.49f, 0.78f, 1f, 0.45f);

        if (input.textViewport != null)
            Stretch(input.textViewport, 18f, 8f, 18f, 8f);

        if (input.textComponent != null)
        {
            input.textComponent.color = TextHi;
            input.textComponent.alignment = TextAlignmentOptions.Center;
        }

        if (input.placeholder is TMP_Text placeholder)
        {
            placeholder.text = "CÓDIGO RELAY";
            placeholder.color = TextLow;
            placeholder.fontStyle = FontStyles.Normal;
            placeholder.alignment = TextAlignmentOptions.Center;
        }
    }

    // Mete un texto del HUD en una placa oscura que se ajusta a su contenido.
    public static void Chip(TMP_Text text, Vector2 anchor, Vector2 offset, float size, bool useDisplay, string caption, Color border)
    {
        if (text == null)
            return;

        if (text.text == "New Text")
            text.text = "";

        RectTransform chip = NewRect(text.name + "Placa", text.transform.parent);
        chip.SetSiblingIndex(text.transform.GetSiblingIndex());
        chip.anchorMin = chip.anchorMax = chip.pivot = anchor;
        chip.anchoredPosition = offset;
        Panel(chip.gameObject, Dusk, border, 16, 3).raycastTarget = false;

        var layout = chip.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        // Bangers pone las tildes muy arriba: con la fuente de títulos hace falta más margen por arriba.
        layout.padding = new RectOffset(22, 22, useDisplay ? 16 : 10, 12);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var fitter = chip.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
        fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

        if (caption != null)
        {
            TMP_Text label = Label(chip, caption, size * 0.6f, false, TextLow);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        text.transform.SetParent(chip, false);
        StyleText(text, size, useDisplay, TextHi, useDisplay ? 0.22f : 0f);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.alignment = TextAlignmentOptions.Center;
        text.margin = Vector4.zero; // algunos textos de la escena traían márgenes que los sacaban de la placa

        chip.gameObject.AddComponent<HudChip>().text = text;
    }

    private static T Find<T>() where T : Object
    {
        return Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
    }

    // Lee una referencia [SerializeField] privada de un script del equipo sin tener que modificarlo.
    public static T Field<T>(object owner, string name) where T : class
    {
        FieldInfo field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        object value = field != null ? field.GetValue(owner) : null;

        if (value is Object unityObject && unityObject == null)
            value = null;

        if (value == null)
            Debug.LogWarning($"[UI] No encuentro {owner.GetType().Name}.{name}; esa parte se queda con su aspecto original.");

        return value as T;
    }
}
