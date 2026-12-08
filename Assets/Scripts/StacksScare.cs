// Entering the stacks: once the player is past its door, the door slams shut behind them, and a moment later books are shoved off a shelf ahead.
// Goes on a box trigger zone just inside the door. Happens once.

using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class StacksScare : MonoBehaviour
{
    [Tooltip("The door that slams behind the player, if it's open.")]
    [SerializeField] Door door;

    [Tooltip("The books shoved off the shelf, resting still until then.")]
    [SerializeField] Rigidbody[] books;

    [Tooltip("Which way, and how hard, the books are shoved.")]
    [SerializeField] Vector3 shove = new(1.5f, 0.3f, 0f);

    [Tooltip("Seconds after the slam before the books go.")]
    [SerializeField] float booksDelay = 1.4f;

    BoxCollider zone;
    bool done;

    void Awake()
    {
        zone = GetComponent<BoxCollider>();
        zone.isTrigger = true;
        foreach (Rigidbody book in books)
            if (book != null) book.isKinematic = true;
    }

    void Update()
    {
        if (done) return;
        Camera view = Camera.main;
        if (view == null) return;
        // Inside the box's footprint, at any height
        Vector3 local = transform.InverseTransformPoint(view.transform.position) - zone.center;
        Vector3 half = zone.size * 0.5f;
        if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.z) > half.z) return;
        done = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // Still holding the door on the way through, it slams as soon as it's let go
        for (float waited = 0f; door != null && door.Held && waited < 6f; waited += Time.deltaTime) yield return null;
        if (door != null) door.Slam();
        yield return new WaitForSeconds(booksDelay);
        foreach (Rigidbody book in books)
        {
            if (book == null) continue;
            book.isKinematic = false;
            book.AddForce(shove * Random.Range(0.8f, 1.2f) + Random.insideUnitSphere * 0.3f, ForceMode.VelocityChange);
            book.AddTorque(Random.insideUnitSphere * 4f, ForceMode.VelocityChange);
            yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
        }
    }
}
