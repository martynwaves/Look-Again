// In a headset, shows a steady flat view on the monitor for recording: it follows the head smoothly, level with the horizon, instead of one eye's shaky image.
// It renders into its own texture laid over the monitor window, so the headset's view is left alone, and leaves out the comfort vignette meant for the player's eyes. Turn the object off to get the plain eye mirror back.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

[RequireComponent(typeof(Camera))]
public class SpectatorView : MonoBehaviour
{
    [Tooltip("The headset camera to follow.")]
    [SerializeField] Camera head;

    [Tooltip("The view's vertical field of view, in degrees.")]
    [SerializeField] float fieldOfView = 65f;

    [Tooltip("How quickly the view catches up with the head's position and turning. Lower is smoother but lags more.")]
    [SerializeField] float followPosition = 12f, followTurning = 5f;

    [Tooltip("The view's height in pixels; its width follows the window.")]
    [SerializeField] int height = 720;

    [Tooltip("Renders every this many frames, to keep the headset's frame rate up.")]
    [SerializeField] int renderEvery = 2;

    Camera view;
    RenderTexture image;
    Canvas overlay;
    RawImage shown;
    bool placed;
    readonly List<Renderer> eyesOnly = new(), hidden = new();

    void Awake()
    {
        view = GetComponent<Camera>();
        if (head != null)
            foreach (TunnelingVignetteController vignette in head.GetComponentsInChildren<TunnelingVignetteController>(true))
                eyesOnly.AddRange(vignette.GetComponentsInChildren<Renderer>(true));
        view.enabled = false;
        view.fieldOfView = fieldOfView;
        if (TryGetComponent(out UniversalAdditionalCameraData data)) data.allowXRRendering = false;

        var canvasObject = new GameObject("Spectator Overlay", typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        overlay = canvasObject.GetComponent<Canvas>();
        overlay.renderMode = RenderMode.ScreenSpaceOverlay;
        overlay.sortingOrder = short.MaxValue;
        // Black behind the view, so the eye mirror never shows through it
        var backdrop = new GameObject("Backdrop", typeof(Image));
        backdrop.transform.SetParent(canvasObject.transform, false);
        var black = backdrop.GetComponent<Image>();
        black.color = Color.black;
        black.raycastTarget = false;
        Stretch(black.rectTransform);
        var imageObject = new GameObject("View", typeof(RawImage));
        imageObject.transform.SetParent(canvasObject.transform, false);
        shown = imageObject.GetComponent<RawImage>();
        shown.raycastTarget = false;
        Stretch(shown.rectTransform);
        overlay.enabled = false;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += HideEyesOnly;
        RenderPipelineManager.endCameraRendering += ShowEyesOnly;
    }

    // Only for this view: what's drawn just for the player's eyes is switched off while it renders, and back on after
    void HideEyesOnly(ScriptableRenderContext context, Camera rendering)
    {
        if (rendering != view) return;
        foreach (Renderer part in eyesOnly)
            if (part != null && part.enabled)
            {
                part.enabled = false;
                hidden.Add(part);
            }
    }

    void ShowEyesOnly(ScriptableRenderContext context, Camera rendering)
    {
        if (rendering != view) return;
        foreach (Renderer part in hidden)
            if (part != null) part.enabled = true;
        hidden.Clear();
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= HideEyesOnly;
        RenderPipelineManager.endCameraRendering -= ShowEyesOnly;
        ShowEyesOnly(default, view);
        view.enabled = false;
        if (overlay != null) overlay.enabled = false;
        placed = false;
    }

    void OnDestroy()
    {
        if (image != null) image.Release();
    }

    void LateUpdate()
    {
        bool headset = UnityEngine.XR.XRSettings.isDeviceActive && head != null;
        overlay.enabled = headset;
        view.enabled = headset && Time.frameCount % Mathf.Max(1, renderEvery) == 0;
        if (!headset)
        {
            placed = false;
            return;
        }
        FitImage();
        view.cullingMask = head.cullingMask;

        Transform eye = head.transform;
        Quaternion level = Quaternion.LookRotation(eye.forward, Vector3.up);
        if (!placed)
        {
            transform.SetPositionAndRotation(eye.position, level);
            placed = true;
            return;
        }
        float dt = Time.unscaledDeltaTime;
        transform.SetPositionAndRotation(
            Vector3.Lerp(transform.position, eye.position, 1f - Mathf.Exp(-followPosition * dt)),
            Quaternion.Slerp(transform.rotation, level, 1f - Mathf.Exp(-followTurning * dt)));
    }

    // Keeps the texture shaped like the window
    void FitImage()
    {
        int h = Mathf.Max(64, height), w = Mathf.Max(64, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
        if (image != null && image.width == w && image.height == h) return;
        if (image != null) image.Release();
        // A format without alpha, so see-through effects can't leave holes in the view
        RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGB32;
        image = new RenderTexture(w, h, 24, format) { name = "Spectator View" };
        view.targetTexture = image;
        view.aspect = (float)w / h;
        shown.texture = image;
    }
}
