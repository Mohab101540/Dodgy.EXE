using UnityEngine;

// Dropped by BombPlane: falls straight onto its warning disc, then leaves an explosion fire patch.
public class FallingBomb : MonoBehaviour
{
    private Vector3 start, target;
    private float duration, age;
    private GameObject warning;
    private ExplosionHazard explosion;

    public void Setup(Vector3 landAt, float fall, GameObject warningDisc, ExplosionHazard explosionPrefab)
    {
        start = transform.position;
        target = landAt;
        duration = fall;
        warning = warningDisc;
        explosion = explosionPrefab;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position = Vector3.Lerp(start, target, age / duration);

        if (age < duration)
            return;

        Destroy(warning);
        Instantiate(explosion, target, Quaternion.identity);
        Destroy(gameObject);
    }
}
