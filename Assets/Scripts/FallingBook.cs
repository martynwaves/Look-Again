// A book that thuds when it hits something hard enough, as when shoved off a shelf.

using UnityEngine;

public class FallingBook : MonoBehaviour
{
    [Tooltip("Plays the thud.")]
    [SerializeField] AudioSource sound;

    [Tooltip("How fast it must hit, in meters per second, to thud.")]
    [SerializeField] float hardHit = 1f;

    float lastThud;

    void OnCollisionEnter(Collision hit)
    {
        if (hit.relativeVelocity.magnitude < hardHit || Time.time - lastThud < 0.15f) return;
        lastThud = Time.time;
        float volume = Mathf.Clamp01(hit.relativeVelocity.magnitude / 6f);
        if (sound != null) sound.pitch = Random.Range(1.3f, 1.7f);
        Sfx.PlayOneShot(sound, sound != null ? sound.clip : null, volume, 0f);
    }
}
