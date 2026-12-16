using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Estilo "Ink and Candy" de la guía de interfaz de LihFolk, adaptado a uGUI:
// paneles violeta oscuro, contorno de tinta, botones de caramelo con labio inferior
// y una cabecera del color de cada menú. Los sprites se generan en código.
public static class HeistUITheme
{
    public sealed class Slab
    {
        public readonly Color Top, Bottom, Lip;

        public Slab(string top, string bottom, string lip)
        {
            Top = Hex(top);
            Bottom = Hex(bottom);
            Lip = Hex(lip);
        }
    }

    // Paleta.
    public static readonly Color Ink = Hex("160F2B");
    public static readonly Color Dusk = Hex("2D2852");
    public static readonly Color DuskRaised = Hex("3B3566");
    public static readonly Color DuskSunken = Hex("1F1B3D");
    public static readonly Color TextHi = Color.white;
    public static readonly Color TextMid = Hex("D6D0F5");
    public static readonly Color TextLow = Hex("B0A9DD");
    public static readonly Color Gold = Hex("FFD24A");
    public static readonly Color Backdrop = new Color(0.043f, 0.027f, 0.094f, 0.55f);

    // Papeles de los botones.
    public static readonly Slab Go = new Slab("7BF5A6", "25C773", "12804A");
    public static readonly Slab Neutral = new Slab("9C94DB", "6E66B3", "40397A");
    public static readonly Slab Premium = new Slab("FFE27A", "FFB224", "B06B00");
    public static readonly Slab Danger = new Slab("FF7A98", "EE3D66", "9A1838");
    public static readonly Slab Info = new Slab("7CC8FF", "3D93F0", "1D58A8");
    public static readonly Slab Locked = new Slab("4F4980", "3A3466", "221D42");

    // Colores de cabecera de cada menú.
    public static readonly Slab Tangerine = new Slab("FFB54D", "FF7B22", "B9480A");
    public static readonly Slab Lagoon = new Slab("5DEBDB", "18B5C6", "0C6F80");
    public static readonly Slab Orchid = new Slab("CF9BFF", "9257F2", "5A2AAE");
    public static readonly Slab Denim = new Slab("86AEFF", "4F7BEA", "2B4CA3");
    public static readonly Slab Bubblegum = new Slab("FF9ACD", "F25AA2", "A82568");

    public const int Lip = 6;

    public static Slab ForRole(RoleManager.Role role)
    {
        switch (role)
        {
            case RoleManager.Role.Red: return Danger;
            case RoleManager.Role.Blue: return Info;
            case RoleManager.Role.Green: return Go;
            case RoleManager.Role.Yellow: return Premium;
            default: return Neutral;
        }
    }

    // ----- Fuentes -----

    private static TMP_FontAsset display;
    private static TMP_FontAsset body;

    public static TMP_FontAsset Display => display ??= LoadFont("Fonts & Materials/Bangers SDF");
    public static TMP_FontAsset Body => body ??= LoadFont("Fonts & Materials/Roboto-Bold SDF");

    private static TMP_FontAsset LoadFont(string path)
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(path);
        return font != null ? font : TMP_Settings.defaultFontAsset;
    }

    public static void StyleText(TMP_Text text, float size, bool useDisplay, Color color, float outline = 0.2f)
    {
        if (text == null)
            return;

        // La fuente va antes que el contorno: cambiar de fuente cambia el material.
        text.font = useDisplay ? Display : Body;
        text.enableAutoSizing = false;
        text.fontSize = size;
        text.fontStyle = FontStyles.Normal;
        text.color = color;
        text.raycastTarget = false;

        if (outline > 0f)
        {
            text.outlineColor = Ink;
            text.outlineWidth = outline;
        }
    }

    // Para textos que cambia el juego dentro de cuadros fijos: si no cabe, la letra encoge en vez de salirse.
    public static void ShrinkToFit(TMP_Text text, float minScale = 0.55f)
    {
        if (text == null)
            return;

        float size = text.fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Max(10f, size * minScale);
    }

    // ----- Sprites generados -----

    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    // Panel redondeado con borde de tinta, en sus colores reales.
    public static Sprite PanelSprite(Color fill, Color border, int radius, int borderPx)
    {
        string key = $"panel{fill}{border}{radius}{borderPx}";
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        int size = radius * 2 + 8;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float outer = Coverage(RoundRect(x, y, 0, 0, size, size, radius));
            float inner = Coverage(RoundRect(x, y, borderPx, borderPx, size - borderPx, size - borderPx, radius - borderPx));
            Color c = Color.Lerp(border, fill, inner);
            c.a *= outer;
            pixels[y * size + x] = c;
        }

        int slice = radius + 2;
        return sprites[key] = MakeSprite(pixels, size, size, new Vector4(slice, slice, slice, slice));
    }

    // Botón de caramelo: cara con degradado y brillo, labio más oscuro abajo y contorno de tinta.
    public static Sprite SlabSprite(Slab slab, int radius = 14, int borderPx = 3)
    {
        string key = $"slab{slab.Top}{slab.Bottom}{radius}";
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        const int band = 64; // zona central alta para que el degradado se estire suave
        int width = radius * 2 + 8;
        int height = radius * 2 + Lip + 8 + band;
        float faceBottom = borderPx + Lip;
        float faceTop = height - borderPx;
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float outer = Coverage(RoundRect(x, y, 0, 0, width, height, radius));
            float inner = Coverage(RoundRect(x, y, borderPx, borderPx, width - borderPx, height - borderPx, radius - borderPx));
            float face = Coverage(RoundRect(x, y, borderPx, faceBottom, width - borderPx, faceTop, radius - borderPx));

            float t = Mathf.Clamp01((y + 0.5f - faceBottom) / (faceTop - faceBottom));
            Color faceColor = Color.Lerp(slab.Bottom, slab.Top, Mathf.SmoothStep(0f, 1f, t));
            if (t > 0.78f)
                faceColor = Color.Lerp(faceColor, Color.white, 0.22f);

            Color c = Color.Lerp(Color.Lerp(Ink, slab.Lip, inner), faceColor, face);
            c.a = outer;
            pixels[y * width + x] = c;
        }

        int side = radius + 2;
        return sprites[key] = MakeSprite(pixels, width, height, new Vector4(side, Lip + side, side, side));
    }

    // Círculo con borde de tinta (blanco por dentro si se va a teñir).
    public static Sprite CircleSprite(Color fill, Color border, int borderPx)
    {
        string key = $"circle{fill}{border}{borderPx}";
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        const int size = 128;
        const float r = size / 2f - 1f;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
            Color c = Color.Lerp(border, fill, Coverage(d - (r - borderPx)));
            c.a *= Coverage(d - r);
            pixels[y * size + x] = c;
        }

        return sprites[key] = MakeSprite(pixels, size, size, Vector4.zero);
    }

    // Anillo blanco con bordes de tinta, para el minijuego de precisión.
    public static Sprite RingSprite()
    {
        const string key = "ring";
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        const int size = 256;
        const float outerR = size / 2f - 1f;
        const float innerR = outerR - 30f;
        const float edge = 4f;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
            float shape = Coverage(d - outerR) * Coverage(innerR - d);
            float core = Coverage(d - (outerR - edge)) * Coverage(innerR + edge - d);
            Color c = Color.Lerp(Ink, Color.white, core);
            c.a = shape;
            pixels[y * size + x] = c;
        }

        return sprites[key] = MakeSprite(pixels, size, size, Vector4.zero);
    }

    private static float RoundRect(float x, float y, float x0, float y0, float x1, float y1, float r)
    {
        float px = x + 0.5f - (x0 + x1) * 0.5f;
        float py = y + 0.5f - (y0 + y1) * 0.5f;
        float qx = Mathf.Abs(px) - ((x1 - x0) * 0.5f - r);
        float qy = Mathf.Abs(py) - ((y1 - y0) * 0.5f - r);
        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    private static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

    private static Sprite MakeSprite(Color[] pixels, int width, int height, Vector4 border)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
        tex.SetPixels(pixels);
        tex.Apply(false, true);

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // ----- Piezas -----

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Place(RectTransform rt, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        rt.localScale = Vector3.one;
    }

    public static UnityEngine.UI.Image SetImage(GameObject go, Sprite sprite, Color color)
    {
        var image = go.GetComponent<UnityEngine.UI.Image>();
        if (image == null)
            image = go.AddComponent<UnityEngine.UI.Image>();

        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero
            ? UnityEngine.UI.Image.Type.Sliced
            : UnityEngine.UI.Image.Type.Simple;
        image.pixelsPerUnitMultiplier = 1f;
        image.color = color;
        image.enabled = true;
        return image;
    }

    public static UnityEngine.UI.Image Panel(GameObject go, Color fill, Color border, int radius = 22, int borderPx = 4)
    {
        return SetImage(go, PanelSprite(fill, border, radius, borderPx), Color.white);
    }

    public static TMP_Text Label(Transform parent, string text, float size, bool useDisplay, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center, float outline = 0.2f)
    {
        RectTransform rt = NewRect("Label", parent);
        Stretch(rt);
        var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        StyleText(label, size, useDisplay, color, useDisplay ? outline : 0f);
        label.alignment = alignment;
        label.text = text;
        return label;
    }

    // Ventana: panel oscuro y cabecera de color con el título. Devuelve la ventana y su cuerpo.
    public static RectTransform Window(Transform parent, Vector2 size, string title, Slab header, out RectTransform body)
    {
        RectTransform window = NewRect("Window", parent);
        Place(window, Vector2.zero, size);
        Panel(window.gameObject, Dusk, Ink);

        RectTransform head = NewRect("Header", window);
        head.anchorMin = new Vector2(0f, 1f);
        head.anchorMax = new Vector2(1f, 1f);
        head.pivot = new Vector2(0.5f, 1f);
        head.anchoredPosition = new Vector2(0f, -8f);
        head.sizeDelta = new Vector2(-16f, 72f);
        SetImage(head.gameObject, SlabSprite(header), Color.white).raycastTarget = false;

        TMP_Text titleText = Label(head, title, 44, true, TextHi, TextAlignmentOptions.Center, 0.25f);
        Stretch(titleText.rectTransform, 16f, Lip, 16f, 0f);
        ShrinkToFit(titleText);

        body = NewRect("Body", window);
        Stretch(body, 16f, 16f, 16f, 92f);
        return window;
    }

    public static UnityEngine.UI.Button Button(Transform parent, string text, Slab slab, Vector2 position, Vector2 size,
        float fontSize, UnityAction onClick)
    {
        RectTransform rt = NewRect(text, parent);
        Place(rt, position, size);
        SetImage(rt.gameObject, null, Color.white);
        var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        Label(rt, text, fontSize, true, TextHi);
        StyleButton(button, slab, fontSize);

        if (onClick != null)
            button.onClick.AddListener(onClick);

        return button;
    }

    // Da el aspecto de caramelo a un botón que ya existe, sin tocar sus eventos.
    public static void StyleButton(UnityEngine.UI.Button button, Slab slab, float fontSize)
    {
        if (button == null)
            return;

        UnityEngine.UI.Image image = SetImage(button.gameObject, SlabSprite(slab), Color.white);
        image.raycastTarget = true;
        button.targetGraphic = image;
        button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;

        UnityEngine.UI.ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.65f, 1f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            StyleText(label, fontSize, true, TextHi, 0.25f);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            Stretch(label.rectTransform, 10f, Lip + 2f, 10f, 2f);
            ShrinkToFit(label);
        }

        if (button.GetComponent<CandyButtonFx>() == null)
            button.gameObject.AddComponent<CandyButtonFx>();
    }

    public static void SetSlab(UnityEngine.UI.Button button, Slab slab)
    {
        if (button != null && button.image != null)
            button.image.sprite = SlabSprite(slab);
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
