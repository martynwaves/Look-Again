// Keeps turning to stare at the player's eyes, slowly, wherever they go: such as the skulls in the lobby's chairs.

using UnityEngine;

public class StareAtPlayer : MonoBehaviour
{
    [Tooltip("How the model is turned so its face points along the forward axis, in degrees.")]
    [SerializeField] Vector3 faceTurn;

    [Tooltip("How quickly it turns to follow the player.")]
    [SerializeField] float follow = 2.5f;

    [Tooltip("How far it may tip up or down to look, in degrees.")]
    [SerializeField] float maxTilt = 35f;

    void LateUpdate()
    {
        Camera view = Camera.main;
        if (view == null) return;
        Vector3 toEyes = view.transform.position - transform.position;
        if (toEyes.sqrMagnitude < 1e-4f) return;
        Quaternion look = Quaternion.LookRotation(toEyes);
        Vector3 angles = look.eulerAngles;
        float tilt = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -maxTilt, maxTilt);
        Quaternion target = Quaternion.Euler(tilt, angles.y, 0f) * Quaternion.Euler(faceTurn);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
    }
}
