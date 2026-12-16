using TMPro;
using UnityEngine;

// Placa del HUD alrededor de un texto del juego: se oculta cuando el texto está vacío o apagado.
public class HudChip : MonoBehaviour
{
    public TMP_Text text;

    private UnityEngine.UI.Image image;
    private bool shown = true;

    private void Awake()
    {
        image = GetComponent<UnityEngine.UI.Image>();
    }

    private void LateUpdate()
    {
        if (text == null)
            return;

        bool show = text.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text.text);
        if (show == shown)
            return;

        shown = show;
        image.enabled = show;

        foreach (Transform child in transform)
        {
            if (child != text.transform)
                child.gameObject.SetActive(show);
        }
    }
}
