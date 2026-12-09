// The spectral camera can't be held up forever: after a while at the eye its view fogs over with static, until it's no use at all,
// and anything that stays still only while seen through it (the evil spirit, the watcher) is free to move. Lowering the camera lets it clear again; it clears at once when the player is caught, and hides while the lights are out.

using UnityEngine;

public class LensStrain : MonoBehaviour
{
    static LensStrain instance;
    static readonly int StrengthId = Shader.PropertyToID("_Strength");

    // How fogged the lens is, from 0 (clear) to 1 (no use)
    public static float Strain => instance != null ? instance.strain : 0f;

    // Whether the lens is too fogged to see anything through
    public static bool Blinded => Strain >= 0.85f;

    // Clears the lens at once, as when the spirit catches the player, so nothing hides its face and they start afresh
    public static void Clear()
    {
        if (instance != null) instance.held = instance.strain = 0f;
    }

    [Tooltip("Seconds the camera can stay up before the lens starts to fog.")]
    [SerializeField] float holdTime = 7f;

    [Tooltip("Seconds it takes from the first fog to no use at all.")]
    [SerializeField] float fogTime = 3f;

    [Tooltip("How much faster it clears while lowered than it fogged.")]
    [SerializeField] float clearRate = 2f;

    [Tooltip("The material for the fog and static over the view.")]
    [SerializeField] Material fog;

    [Tooltip("A loop of static, louder as the lens fogs. Optional.")]
    [SerializeField] AudioSource hiss;

    Renderer overlay;
    Material look;
    float held, strain;

    void OnEnable() => instance = this;

    void OnDisable()
    {
        if (instance == this) instance = null;
    }

    void Start()
    {
        Camera view = Camera.main;
        if (view != null && fog != null) overlay = CreateOverlay(view.transform);
    }

    void OnDestroy()
    {
        if (look != null) Destroy(look);
    }

    void Update()
    {
        float up = SpectralCamera.Reveal;
        if (!TestSwitches.LensFogs) held = 0f;
        else if (up > 0.5f) held += Time.deltaTime;
        else held = Mathf.Max(Mathf.Min(held, holdTime + fogTime) - Time.deltaTime * clearRate, 0f);
        strain = Mathf.Clamp01((held - holdTime) / Mathf.Max(fogTime, 0.001f));

        // Nothing to see in the dark, so the fog keeps out of the way while the lights are fully out
        float shown = Blackout.Level < 0.05f ? 0f : strain * up;
        if (look != null)
        {
            look.SetFloat(StrengthId, shown);
            overlay.enabled = shown > 0.001f;
        }
        Sfx.Loop(hiss, shown, Mathf.Lerp(0.9f, 1.2f, shown), 8f);
    }

    // A quad in front of the eyes, like the spirit's dread, drawn over it and the camera's frame
    Renderer CreateOverlay(Transform head)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Lens Strain";
        Destroy(quad.GetComponent<Collider>());
        quad.layer = LayerMask.NameToLayer("Viewfinder");
        quad.transform.SetParent(head, false);
        quad.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.055f), Quaternion.identity);
        quad.transform.localScale = Vector3.one * 0.5f;
        MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
        look = new Material(fog) { renderQueue = 4450 };
        renderer.sharedMaterial = look;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.enabled = false;
        return renderer;
    }
}
