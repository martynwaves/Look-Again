// Keeps its renderers hidden until a moment in the game, then shows them: such as the skulls of those who came before, only the camera shows,
// waiting in the lobby's chairs once the way out is open.

using UnityEngine;

public class RevealWhen : MonoBehaviour
{
    [Tooltip("Shown once this lever book has been pulled. Optional.")]
    [SerializeField] LeverBook afterLeverBook;

    [Tooltip("Shown once this painting has fallen. Optional.")]
    [SerializeField] FallingPainting afterPainting;

    [Tooltip("Seconds after that before they show.")]
    [SerializeField] float delay = 2f;

    Renderer[] parts;
    float readyAt = -1f;

    void Awake()
    {
        parts = GetComponentsInChildren<Renderer>(true);
        Show(false);
    }

    void Update()
    {
        bool ready = (afterLeverBook == null || afterLeverBook.Pulled) && (afterPainting == null || afterPainting.Fallen);
        if (!ready) return;
        if (readyAt < 0f) readyAt = Time.time + delay;
        if (Time.time < readyAt) return;
        Show(true);
        enabled = false;
    }

    void Show(bool shown)
    {
        foreach (Renderer part in parts)
            if (part != null) part.enabled = shown;
    }
}
