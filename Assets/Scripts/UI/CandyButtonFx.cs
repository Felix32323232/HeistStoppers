using UnityEngine;
using UnityEngine.EventSystems;

// Pequeño "pop" de los botones de caramelo: crece al pasar el ratón y se hunde al pulsar, con su sonidito.
public class CandyButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private UnityEngine.UI.Selectable selectable;
    private bool over;
    private bool down;

    private void Awake()
    {
        selectable = GetComponent<UnityEngine.UI.Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        over = true;
        if (Active)
            GameAudio.PlayUi(HeistSounds.Hover, 0.6f);
    }

    public void OnPointerExit(PointerEventData eventData) => over = down = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        down = true;
        if (Active)
            GameAudio.PlayUi(HeistSounds.Click);
    }

    private bool Active => selectable == null || selectable.IsInteractable();

    public void OnPointerUp(PointerEventData eventData) => down = false;

    private void Update()
    {
        float target = !Active ? 1f : down ? 0.96f : over ? 1.04f : 1f;
        float scale = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.2f);
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void OnDisable()
    {
        over = down = false;
        transform.localScale = Vector3.one;
    }
}
