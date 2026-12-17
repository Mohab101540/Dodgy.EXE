using UnityEngine;

// Sits on a projectile's model. Either tumbles it, or points it along the flight path
// (rockets, daggers, drones), so the Blender models look like they are really flying.
public class ProjectileSpin : MonoBehaviour
{
    public bool faceVelocity = false;
    public Vector3 spin = new Vector3(240f, 170f, 0f);

    private Rigidbody body;
    private Vector3 angle;

    void Awake()
    {
        body = GetComponentInParent<Rigidbody>();

        // Start each tumbling projectile at a random angle so they don't all look the same.
        if (!faceVelocity)
            angle = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), 0f);
    }

    void LateUpdate()
    {
        angle += spin * Time.deltaTime;

        Quaternion facing = Quaternion.identity;

        if (faceVelocity && body != null && body.linearVelocity.sqrMagnitude > 0.1f)
            facing = Quaternion.LookRotation(body.linearVelocity);

        transform.rotation = facing * Quaternion.Euler(angle);
    }
}
