// Something that changes while the player isn't looking: once they've had a good look at it and turned away, it's quietly turned to face them,
// or moved somewhere else, as if it had always been so. Happens once, and only while the player is near.

using UnityEngine;

public class LookAwaySwap : MonoBehaviour
{
    [Tooltip("Turns to face the player.")]
    [SerializeField] bool facePlayer = true;

    [Tooltip("Extra turn on top of facing the player, in degrees, for things whose front isn't their forward axis.")]
    [SerializeField] float faceOffset;

    [Tooltip("Instead moves to this spot, if set.")]
    [SerializeField] Transform moveTo;

    [Tooltip("How near the player must be, in meters.")]
    [SerializeField] float near = 6f;

    [Tooltip("Seconds it must be looked at, and then looked away from, before it changes.")]
    [SerializeField] float lookedAt = 1f, lookedAway = 1.5f;

    [Tooltip("Only once this painting has fallen. Optional.")]
    [SerializeField] FallingPainting afterPainting;

    [Tooltip("Only once this lever book has been pulled. Optional.")]
    [SerializeField] LeverBook afterLeverBook;

    Renderer[] parts;
    float seenFor, awayFor;
    bool noticed, done;

    void Awake() => parts = GetComponentsInChildren<Renderer>();

    void Update()
    {
        if (done || (afterPainting != null && !afterPainting.Fallen) || (afterLeverBook != null && !afterLeverBook.Pulled)) return;
        Camera view = Camera.main;
        if (view == null) return;
        Vector3 middle = Middle();
        Vector3 toIt = middle - view.transform.position;
        if (toIt.magnitude > near)
        {
            seenFor = awayFor = 0f;
            return;
        }

        float angle = Vector3.Angle(view.transform.forward, toIt);
        if (angle < 35f)
        {
            seenFor += Time.deltaTime;
            awayFor = 0f;
            if (seenFor >= lookedAt) noticed = true;
        }
        else if (angle > 80f)
        {
            seenFor = 0f;
            if (!noticed) return;
            awayFor += Time.deltaTime;
            if (awayFor >= lookedAway) Swap(view.transform);
        }
    }

    void Swap(Transform head)
    {
        done = true;
        if (moveTo != null) transform.SetPositionAndRotation(moveTo.position, moveTo.rotation);
        if (facePlayer)
        {
            Vector3 facing = Vector3.ProjectOnPlane(head.position - transform.position, Vector3.up);
            if (facing.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, faceOffset, 0f);
        }
        // Anything physical stays put where it's been left
        foreach (Rigidbody body in GetComponentsInChildren<Rigidbody>())
            if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
    }

    Vector3 Middle()
    {
        if (parts == null || parts.Length == 0) return transform.position;
        Bounds b = parts[0].bounds;
        foreach (Renderer part in parts) b.Encapsulate(part.bounds);
        return b.center;
    }
}
