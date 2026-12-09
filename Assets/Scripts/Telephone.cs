// A telephone whose buttons can be pressed: it clicks, remembers what's been dialled for a puzzle to check, and announces each press.
// The highlighted button's key floats above it, enlarged, as the buttons themselves are small.

using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class Telephone : MonoBehaviour
{
    [Header("Key Label")]
    [Tooltip("How far above the highlighted button its enlarged key floats, in meters.")]
    [SerializeField] float labelAbove = 0.06f;

    [Tooltip("How much larger the key is than the hints' text.")]
    [SerializeField] float labelSize = 3f;

    [Tooltip("The key's colour: the blue of the highlight.")]
    [SerializeField] Color labelColor = new(0.35f, 0.7f, 1f, 0.95f);

    [Header("Sound")]
    [Tooltip("Where the buttons' clicks play from.")]
    [SerializeField] AudioSource click;

    [Tooltip("The click of a button going in, and the softer one as it comes back out.")]
    [SerializeField] AudioClip pressClip, releaseClip;

    [Tooltip("How many of the latest presses it remembers.")]
    [SerializeField] int remembers = 12;

    [Tooltip("Called with each button's key as it's pressed, such as 7, * or #.")]
    [SerializeField] UnityEvent<string> pressed;

    // Any phone's button pressed, with its key
    public static event System.Action<Telephone, string> AnyPressed;

    // This phone's button pressed, with its key
    public event System.Action<string> Pressed;

    // The latest keys pressed, oldest first
    public string Dialled { get; private set; } = "";

    PhoneButton[] buttons;
    TMP_Text label;

    void Awake() => buttons = GetComponentsInChildren<PhoneButton>(true);

    void OnDisable() => PlayerHints.Show(label, false, default);

    // The key of whichever button is highlighted, above it and turned to the eyes
    void LateUpdate()
    {
        PhoneButton lit = null;
        foreach (PhoneButton button in buttons)
            if (button.Highlighted) lit = button;
        if (lit != null && label == null)
        {
            label = PlayerHints.Tip("");
            if (label == null) return;
            label.fontSize *= labelSize;
            label.color = labelColor;
        }
        if (label == null) return;
        if (lit != null) label.text = lit.Key;
        PlayerHints.Show(label, lit != null, lit != null ? lit.transform.position + Vector3.up * labelAbove : default);
    }

    // Forgets what's been dialled, as when a puzzle resets
    public void Clear() => Dialled = "";

    // The button nearest a point, such as a fingertip
    public PhoneButton NearestTo(Vector3 point)
    {
        PhoneButton nearest = null;
        float best = float.MaxValue;
        foreach (PhoneButton button in buttons)
        {
            float away = (button.transform.position - point).sqrMagnitude;
            if (away < best)
            {
                best = away;
                nearest = button;
            }
        }
        return nearest;
    }

    // A button coming back out
    public void Release(PhoneButton button) => Sfx.PlayOneShot(click, releaseClip, 1f, 0.04f);

    public void Press(PhoneButton button)
    {
        Sfx.PlayOneShot(click, pressClip, 1f, 0.04f);
        Dialled += button.Key;
        if (Dialled.Length > remembers) Dialled = Dialled.Substring(Dialled.Length - remembers);
        pressed.Invoke(button.Key);
        Pressed?.Invoke(button.Key);
        AnyPressed?.Invoke(this, button.Key);
    }
}
