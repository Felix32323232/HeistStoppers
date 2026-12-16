using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

// Estilo de caramelo con los colores del banco: paneles azul marino con contorno de tinta y ribete de latón,
// botones de caramelo con labio inferior y una cabecera del color de cada menú. Todo lleva relieve
// (degradado, bisel, sombra debajo y títulos con sombra) para que parezca en 3D. Los sprites se generan en código.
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

    // Paleta, sacada de las capturas del banco: azul marino y acero de paredes y ventanas, latón de los postes,
    // terciopelo rojo de las alfombras, madera del suelo y el verde del mostrador y las plantas.
    public static readonly Color Ink = Hex("0B0F17");
    public static readonly Color Dusk = Hex("1E2735");
    public static readonly Color DuskRaised = Hex("2A3547");
    public static readonly Color DuskSunken = Hex("131A25");
    public static readonly Color Brass = Hex("D6A84A");
    public static readonly Color TextHi = Hex("FFF8EC");
    public static readonly Color TextMid = Hex("D3DBE6");
    public static readonly Color TextLow = Hex("A3B1C3");
    public static readonly Color Gold = Hex("FFCB4F");
    public static readonly Color Backdrop = new Color(0.03f, 0.04f, 0.07f, 0.6f);

    // Papeles de los botones.
    public static readonly Slab Go = new Slab("6CE29A", "2AA862", "146236");      // verde billete
    public static readonly Slab Neutral = new Slab("9DB0C8", "637C9C", "364A63"); // acero
    public static readonly Slab Premium = new Slab("FFE08A", "EBAA35", "8E5C0C"); // latón
    public static readonly Slab Danger = new Slab("F57A82", "C8323F", "70111C");  // alarma
    public static readonly Slab Info = new Slab("86C0F5", "3E82CF", "1E4A82");
    public static readonly Slab Locked = new Slab("4C5768", "38414F", "1D232D");

    // Colores de cabecera de cada menú.
    public static readonly Slab Velvet = new Slab("E5646E", "A8283A", "5A0F1C"); // alfombras de terciopelo
    public static readonly Slab Jade = new Slab("76D6B8", "2C9C7C", "145643");   // mostrador y plantas
    public static readonly Slab Steel = new Slab("93B6DC", "5079AA", "283F62");  // paredes y ventanas
    public static readonly Slab Copper = new Slab("F4A867", "C4652E", "6A3016"); // madera del suelo

    public const int Lip = 8;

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

    private static Material displayDepth;

    // Material de los títulos con sombra sólida debajo de las letras (relieve). Copia el de la fuente y usa el shader
    // y las palabras clave de "Bangers SDF - Drop Shadow", que está en Resources: así la variante entra también en las builds.
    public static Material DisplayDepth
    {
        get
        {
            if (displayDepth != null)
                return displayDepth;

            Material shadow = Resources.Load<Material>("Fonts & Materials/Bangers SDF - Drop Shadow");
            if (shadow == null || Display == null || Display.material == null)
                return Display != null ? Display.material : null;

            displayDepth = new Material(Display.material) { name = Display.name + " Relieve", hideFlags = HideFlags.DontSave };
            displayDepth.shader = shadow.shader;
            displayDepth.shaderKeywords = shadow.shaderKeywords;
            displayDepth.SetColor("_OutlineColor", Ink);
            // Valores moderados: cuanto más grande es la sombra, más margen reserva TMP y más encoge el auto-tamaño.
            displayDepth.SetFloat("_OutlineWidth", 0.25f);
            displayDepth.SetColor("_UnderlayColor", Ink);
            displayDepth.SetFloat("_UnderlayOffsetX", 0.1f);
            displayDepth.SetFloat("_UnderlayOffsetY", -0.7f);
            displayDepth.SetFloat("_UnderlayDilate", 0.3f);
            displayDepth.SetFloat("_UnderlaySoftness", 0f);
            ShaderUtilities.UpdateShaderRatios(displayDepth); // sin esto el shader recorta el contorno y la sombra
            return displayDepth;
        }
    }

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

        // Los títulos comparten un material que ya trae el contorno y el relieve. No se toca outlineWidth después:
        // crearía una instancia por texto y, en textos que aún no se han activado nunca, TMP falla al asignarla.
        if (useDisplay && DisplayDepth != null)
        {
            text.fontSharedMaterial = DisplayDepth;
        }
        else if (outline > 0f)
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

    // Panel redondeado con borde de tinta y, si se pide, un ribete (latón en las ventanas). La cara tiene relieve:
    // más clara arriba que abajo, con un bisel de luz por arriba y de sombra por abajo.
    public static Sprite PanelSprite(Color fill, Color border, int radius, int borderPx, Color? rim = null)
    {
        string key = $"panel{fill}{border}{radius}{borderPx}{rim}";
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        const int band = 48; // zona central alta para que el degradado se estire suave
        int width = radius * 2 + 8;
        int height = radius * 2 + 8 + band;
        float rimPx = rim.HasValue ? 3f : 0f;
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float outer = Coverage(RoundRect(x, y, 0, 0, width, height, radius));
            float inside = RoundRect(x, y, borderPx, borderPx, width - borderPx, height - borderPx, radius - borderPx);
            float face = Coverage(inside + rimPx);
            float bevel = face - Coverage(inside + rimPx + 3f);
            float t = (y + 0.5f) / height;

            Color faceColor = Color.Lerp(Shade(fill, 0.82f), Shade(fill, 1.12f), Mathf.SmoothStep(0f, 1f, t));
            faceColor = Color.Lerp(faceColor, Color.white, bevel * Mathf.Clamp01((t - 0.5f) * 2f) * 0.35f);
            faceColor = Color.Lerp(faceColor, Color.black, bevel * Mathf.Clamp01((0.5f - t) * 2f) * 0.45f);
            faceColor.a = fill.a;

            Color c = Color.Lerp(Color.Lerp(border, rim ?? border, Coverage(inside)), faceColor, face);
            c.a *= outer;
            pixels[y * width + x] = c;
        }

        int slice = radius + 2;
        return sprites[key] = MakeSprite(pixels, width, height, new Vector4(slice, slice, slice, slice));
    }

    private static Color Shade(Color color, float amount) =>
        new Color(Mathf.Clamp01(color.r * amount), Mathf.Clamp01(color.g * amount), Mathf.Clamp01(color.b * amount), color.a);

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

            // Brillo de caramelo en la mitad de arriba y un filo de luz pegado al borde superior.
            faceColor = Color.Lerp(faceColor, Color.white, 0.3f * Mathf.SmoothStep(0.55f, 1f, t));
            float edge = face - Coverage(RoundRect(x, y, borderPx + 2, faceBottom + 2, width - borderPx - 2, faceTop - 2, radius - borderPx - 2));
            faceColor = Color.Lerp(faceColor, Color.white, edge * 0.4f * t);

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

    // Los paneles en relieve proyectan una sombra corta; los hundidos (DuskSunken, como los campos de texto) no.
    public static UnityEngine.UI.Image Panel(GameObject go, Color fill, Color border, int radius = 22, int borderPx = 4, Color? rim = null)
    {
        UnityEngine.UI.Image image = SetImage(go, PanelSprite(fill, border, radius, borderPx, rim), Color.white);
        if (fill != DuskSunken)
            Drop(image, 4f, 0.3f);
        return image;
    }

    // Sombra dura desplazada hacia abajo: hace que paneles y botones parezcan despegados de la pantalla.
    public static void Drop(UnityEngine.UI.Graphic graphic, float distance, float alpha)
    {
        if (graphic == null)
            return;

        var shadow = graphic.GetComponent<UnityEngine.UI.Shadow>();
        if (shadow is UnityEngine.UI.Outline)
            return; // un contorno puesto por el equipo: no se toca

        if (shadow == null)
            shadow = graphic.gameObject.AddComponent<UnityEngine.UI.Shadow>();

        shadow.effectColor = new Color(0f, 0f, 0f, alpha);
        shadow.effectDistance = new Vector2(0f, -distance);
        shadow.useGraphicAlpha = true;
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
        Drop(Panel(window.gameObject, Dusk, Ink, 22, 4, Brass), 14f, 0.5f);

        RectTransform head = NewRect("Header", window);
        head.anchorMin = new Vector2(0f, 1f);
        head.anchorMax = new Vector2(1f, 1f);
        head.pivot = new Vector2(0.5f, 1f);
        head.anchoredPosition = new Vector2(0f, -8f);
        head.sizeDelta = new Vector2(-16f, 72f);
        UnityEngine.UI.Image headImage = SetImage(head.gameObject, SlabSprite(header), Color.white);
        headImage.raycastTarget = false;
        Drop(headImage, 5f, 0.35f);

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
        Drop(image, 6f, 0.4f);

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
