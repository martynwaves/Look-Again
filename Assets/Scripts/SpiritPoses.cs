// The evil spirit's creature, which is never caught moving: each time it goes unseen through the camera for a moment, it's standing in a new pose when looked at again,
// now and then turned a little aside, or turned away. Goes on the spirit's body, beside its mesh filter.

using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class SpiritPoses : MonoBehaviour
{
    [Tooltip("The creature's poses, one mesh each.")]
    [SerializeField] Mesh[] poses;

    [Tooltip("Seconds it must go unseen through the camera before it can change pose.")]
    [SerializeField] float unseenTime = 0.3f;

    [Tooltip("How far it may turn aside when it changes pose, in degrees.")]
    [SerializeField] float turnAside = 25f;

    [Tooltip("How likely it is to be found turned away, from 0 to 1.")]
    [SerializeField] float turnedAwayChance = 0.1f;

    [Tooltip("How far off it can be seen through the camera, in meters.")]
    [SerializeField] float seenDistance = 30f;

    MeshFilter filter;
    Renderer look;
    Quaternion rest;
    float unseen;
    bool changed;
    int current;

    void Awake()
    {
        filter = GetComponent<MeshFilter>();
        look = GetComponent<Renderer>();
        rest = transform.localRotation;
    }

    void Update()
    {
        if (poses == null || poses.Length == 0) return;
        Vector3 middle = look != null ? look.bounds.center : transform.position;
        if (SpectralCamera.Sees(middle, seenDistance))
        {
            unseen = 0f;
            changed = false;
            return;
        }
        unseen += Time.deltaTime;
        if (!changed && unseen >= unseenTime)
        {
            changed = true;
            Pick();
        }
    }

    // A different pose from the last, and which way it stands
    void Pick()
    {
        if (poses.Length > 1)
        {
            int next = Random.Range(0, poses.Length - 1);
            current = next >= current ? next + 1 : next;
        }
        if (poses[current] != null) filter.sharedMesh = poses[current];
        float turn = Random.value < turnedAwayChance ? 180f : Random.Range(-turnAside, turnAside);
        transform.localRotation = rest * Quaternion.Euler(0f, turn, 0f);
    }
}
