using System.Reflection;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using static HeistUITheme;

// Pestaña MI ROL del menú de pausa (tecla I): qué hace tu rol, su habilidad y cuándo la tienes lista.
// Los números (recarga, radio, multiplicadores, teclas) se leen de los scripts de cada habilidad,
// así siguen bien aunque alguien los ajuste en el Inspector.
public class RoleInfoPage : MonoBehaviour
{
    private GameObject content;
    private TMP_Text noRole;
    private UnityEngine.UI.Image badge;
    private TMP_Text badgeText;
    private TMP_Text title;
    private TMP_Text summary;
    private TMP_Text abilityTitle;
    private TMP_Text abilityText;
    private TMP_Text abilityStatus;
    private GameObject passiveCard;
    private TMP_Text passiveText;
    private float nextRefresh;

    private void Awake()
    {
        var page = (RectTransform)transform;

        noRole = Label(page, "Aún no tienes rol.\nElige uno y aquí verás qué hace y cómo se usa su habilidad.", 30, false, TextMid);

        content = NewRect("Contenido", page).gameObject;
        Stretch((RectTransform)content.transform);
        Transform c = content.transform;

        // Cabecera: color del rol, nombre y resumen.
        RectTransform badgeRt = Top(NewRect("Insignia", c), 0f, 130f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.sizeDelta = new Vector2(200f, 130f);
        badge = SetImage(badgeRt.gameObject, null, Color.white);
        badge.raycastTarget = false;
        badgeText = Label(badgeRt, "", 40, true, TextHi, TextAlignmentOptions.Center, 0.28f);
        Stretch(badgeText.rectTransform, 8f, Lip + 4f, 8f, 4f);
        ShrinkToFit(badgeText);

        title = Label(c, "", 44, true, TextHi, TextAlignmentOptions.TopLeft, 0.25f);
        RectTransform titleRt = Top(title.rectTransform, 4f, 56f);
        titleRt.offsetMin = new Vector2(224f, titleRt.offsetMin.y);
        ShrinkToFit(title);

        summary = Label(c, "", 24, false, TextMid, TextAlignmentOptions.TopLeft);
        summary.textWrappingMode = TextWrappingModes.Normal;
        RectTransform summaryRt = Top(summary.rectTransform, 64f, 66f);
        summaryRt.offsetMin = new Vector2(224f, summaryRt.offsetMin.y);
        ShrinkToFit(summary, 0.75f);

        // Habilidad activa.
        RectTransform ability = Top(NewRect("Habilidad", c), 146f, 128f);
        Panel(ability.gameObject, DuskRaised, Ink, 14, 3).raycastTarget = false;
        abilityTitle = Label(ability, "", 30, true, Gold, TextAlignmentOptions.TopLeft, 0.22f);
        Stretch(abilityTitle.rectTransform, 22f, 74f, 220f, 16f);
        ShrinkToFit(abilityTitle);
        abilityText = Label(ability, "", 22, false, TextHi, TextAlignmentOptions.TopLeft);
        abilityText.textWrappingMode = TextWrappingModes.Normal;
        Stretch(abilityText.rectTransform, 22f, 12f, 220f, 52f);
        ShrinkToFit(abilityText, 0.75f);
        abilityStatus = Label(ability, "", 30, true, TextHi, TextAlignmentOptions.Center, 0.22f);
        RectTransform statusRt = abilityStatus.rectTransform;
        statusRt.anchorMin = new Vector2(1f, 0f);
        statusRt.anchorMax = new Vector2(1f, 1f);
        statusRt.pivot = new Vector2(1f, 0.5f);
        statusRt.sizeDelta = new Vector2(190f, -24f);
        statusRt.anchoredPosition = new Vector2(-16f, 0f);
        ShrinkToFit(abilityStatus);

        // Pasiva (solo azul y amarillo tienen).
        RectTransform passive = Top(NewRect("Pasiva", c), 288f, 82f);
        Panel(passive.gameObject, DuskRaised, Ink, 14, 3).raycastTarget = false;
        passiveCard = passive.gameObject;
        TMP_Text passiveTitle = Label(passive, "PASIVA", 28, true, Lagoon.Top, TextAlignmentOptions.Left, 0.22f);
        RectTransform passiveTitleRt = passiveTitle.rectTransform;
        passiveTitleRt.anchorMin = Vector2.zero;
        passiveTitleRt.anchorMax = new Vector2(0f, 1f);
        passiveTitleRt.pivot = new Vector2(0f, 0.5f);
        passiveTitleRt.anchoredPosition = new Vector2(22f, 0f);
        passiveTitleRt.sizeDelta = new Vector2(140f, 0f);
        passiveText = Label(passive, "", 24, false, TextHi, TextAlignmentOptions.Left);
        passiveText.textWrappingMode = TextWrappingModes.Normal;
        Stretch(passiveText.rectTransform, 170f, 6f, 22f, 6f);
        ShrinkToFit(passiveText, 0.75f);

        // Lo que vale para todos los roles.
        RectTransform common = Top(NewRect("ParaTodos", c), 384f, 84f);
        Panel(common.gameObject, DuskSunken, Ink, 14, 3).raycastTarget = false;
        TMP_Text commonText = Label(common,
            "<b>E</b>  hacer tus tareas (las de tu color)     <b>Q</b>  ver tus tareas y a los jugadores\n" +
            "<b>Clic</b>  puñetazo     <b>ESC</b>  pausa     <b>I</b>  cerrar esta pestaña",
            22, false, TextMid, TextAlignmentOptions.Left);
        Stretch(commonText.rectTransform, 22f, 6f, 22f, 6f);
        ShrinkToFit(commonText, 0.75f);
    }

    private void OnEnable()
    {
        nextRefresh = 0f;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh)
            return;

        nextRefresh = Time.unscaledTime + 0.2f;
        Refresh();
    }

    private void Refresh()
    {
        RoleManager.Role role = LocalRole();
        content.SetActive(role != RoleManager.Role.None);
        noRole.gameObject.SetActive(role == RoleManager.Role.None);
        if (role == RoleManager.Role.None)
            return;

        Slab slab = ForRole(role);
        badge.sprite = SlabSprite(slab);
        badgeText.text = RoleName(role);
        title.text = "TU ROL: " + RoleName(role);

        switch (role)
        {
            case RoleManager.Role.Red:
            {
                var cams = FindAnyObjectByType<RedSecurityCameras>();
                summary.text = "Vigilas el banco desde las cámaras de seguridad.";
                abilityTitle.text = "CÁMARAS DE SEGURIDAD  ·  " +
                    $"{Key(cams, "keyCamera1", KeyCode.F1)} {Key(cams, "keyCamera2", KeyCode.F2)} " +
                    $"{Key(cams, "keyCamera3", KeyCode.F3)} {Key(cams, "keyCamera4", KeyCode.F4)}";
                abilityText.text = "Mira por una de las cuatro cámaras del banco. Pulsa la misma tecla otra vez para volver a tu personaje.";
                SetStatus("SIEMPRE", Go.Top);
                SetPassive(null);
                break;
            }

            case RoleManager.Role.Blue:
            {
                var blue = FindAnyObjectByType<BlueRoleAbility>();
                summary.text = "Calmas a los clientes y haces las tareas más rápido que nadie.";
                abilityTitle.text = "CALMAR CLIENTES  ·  " + Key(blue, "abilityKey", KeyCode.F);
                abilityText.text = $"Los clientes y los visitantes del detector a menos de {Num(blue, "radius", 6f):0.#} m " +
                                   $"esperan {Num(blue, "extraPatienceSeconds", 10f):0.#} s más antes de irse. " +
                                   $"Recarga: {Num(blue, "cooldown", 15f):0.#} s.";
                Cooldown(blue, false);
                SetPassive($"Haces las tareas un {Percent(Num(blue, "interactionSpeedMultiplier", 1.4f))} más rápido.");
                break;
            }

            case RoleManager.Role.Green:
            {
                var green = FindAnyObjectByType<GreenRoleAbility>();
                summary.text = "Eres el más rápido del equipo: llegas antes que nadie a donde haga falta.";
                abilityTitle.text = "SPRINT TÁCTICO  ·  " + Key(green, "abilityKey", KeyCode.F);
                abilityText.text = $"Corres un {Percent(Num(green, "speedMultiplier", 1.65f))} más rápido durante " +
                                   $"{Num(green, "duration", 4f):0.#} s. Recarga: {Num(green, "cooldown", 12f):0.#} s.";
                Cooldown(green, Flag(green, "boostActive"));
                SetPassive(null);
                break;
            }

            case RoleManager.Role.Yellow:
            {
                var yellow = FindAnyObjectByType<YellowRoleAbility>();
                summary.text = "Controlas el detector de metales y pones orden entre los NPC.";
                abilityTitle.text = "ALTO DE SEGURIDAD  ·  " + Key(yellow, "abilityKey", KeyCode.F);
                abilityText.text = $"Cacheas al momento a los visitantes del detector a menos de {Num(yellow, "radius", 5f):0.#} m " +
                                   $"y empujas a los NPC que tengas cerca. Recarga: {Num(yellow, "cooldown", 14f):0.#} s.";
                Cooldown(yellow, false);
                SetPassive($"Tu puñetazo llega {Num(yellow, "punchRangeBonus", 1.2f):0.#} m más lejos.");
                break;
            }
        }
    }

    private void Cooldown(Object ability, bool active)
    {
        if (active)
        {
            SetStatus("ACTIVA", Gold);
            return;
        }

        float left = Num(ability, "nextUseTime", 0f) - Time.time;
        if (left > 0.05f)
            SetStatus($"RECARGA\n{Mathf.CeilToInt(left)} s", TextLow);
        else
            SetStatus("LISTA", Go.Top);
    }

    private void SetStatus(string text, Color color)
    {
        abilityStatus.text = text;
        abilityStatus.color = color;
    }

    private void SetPassive(string text)
    {
        passiveCard.SetActive(text != null);
        if (text != null)
            passiveText.text = text;
    }

    private static RoleManager.Role LocalRole()
    {
        NetworkManager network = NetworkManager.Singleton;
        RoleManager roles = RoleManager.Instance;
        if (network == null || !network.IsClient || roles == null || !roles.IsSpawned)
            return RoleManager.Role.None;

        return roles.GetRole(network.LocalClientId);
    }

    private static string RoleName(RoleManager.Role role)
    {
        switch (role)
        {
            case RoleManager.Role.Red: return "ROJO";
            case RoleManager.Role.Blue: return "AZUL";
            case RoleManager.Role.Green: return "VERDE";
            case RoleManager.Role.Yellow: return "AMARILLO";
            default: return "";
        }
    }

    private static string Percent(float multiplier)
    {
        return Mathf.RoundToInt((multiplier - 1f) * 100f) + "%";
    }

    // Campos privados de los scripts de habilidad (solo lectura). Si cambian de nombre, se usa el valor por defecto.
    private static object Value(object owner, string field)
    {
        if (owner == null || (owner is Object o && o == null))
            return null;

        FieldInfo info = owner.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        return info != null ? info.GetValue(owner) : null;
    }

    private static float Num(object owner, string field, float fallback) =>
        Value(owner, field) is float f ? f : fallback;

    private static bool Flag(object owner, string field) =>
        Value(owner, field) is bool b && b;

    private static string Key(object owner, string field, KeyCode fallback) =>
        (Value(owner, field) is KeyCode k ? k : fallback).ToString().Replace("Alpha", "");

    // Coloca un hijo pegado arriba a lo ancho de la página, a "top" del borde y con "height" de alto.
    private static RectTransform Top(RectTransform rt, float top, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -top);
        rt.sizeDelta = new Vector2(0f, height);
        return rt;
    }
}
