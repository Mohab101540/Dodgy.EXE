using System.Collections.Generic;
using UnityEngine;

// A plane that flies over the lane and drops bombs. Red warning discs show every landing spot as
// soon as the plane appears; each bomb leaves a short fire patch (the existing Explosion prefab).
public class BombPlane : MonoBehaviour
{
    public float speed = 9f;
    public float height = 9f;
    public int bombs = 3;
    public float fallTime = 0.9f;
    [Tooltip("Width of the red landing disc; a bit bigger than the fire patch it warns about.")]
    public float warningSize = 2.6f;
    public GameObject bombPrefab;          // Assets/prefabs/Hazards/Bomb (has FallingBomb)
    public GameObject warningPrefab;       // Assets/prefabs/ExplosiveWarning
    public ExplosionHazard explosionPrefab; // Assets/prefabs/Explosion

    private readonly List<float> dropX = new List<float>();
    private readonly List<GameObject> warnings = new List<GameObject>();
    private float laneZ;
    private float direction;
    private float endX;

    public void Setup(float lane, Vector3 playerPos)
    {
        laneZ = playerPos.z;
        direction = Random.value < 0.5f ? 1f : -1f;
        endX = direction * (lane + 8f);
        transform.position = new Vector3(-endX, height, laneZ);
        transform.rotation = Quaternion.LookRotation(Vector3.right * direction);

        // One bomb near the player, the rest spread out, always leaving room to stand.
        float spacing = lane * 2f / bombs;
        float near = Mathf.Clamp(playerPos.x, -lane + 1f, lane - 1f);

        for (int i = 0; i < bombs; i++)
        {
            float x = i == 0 ? near : -lane + spacing * (i + Random.Range(0.2f, 0.8f));

            if (i > 0 && Mathf.Abs(x - near) < 2.5f)
                continue;

            GameObject warning = Instantiate(warningPrefab, new Vector3(x, 0.02f, laneZ), Quaternion.identity);
            warning.transform.localScale = new Vector3(warningSize, 0.01f, warningSize);
            dropX.Add(x);
            warnings.Add(warning);
        }
    }

    void Update()
    {
        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        // Drop each bomb when the plane passes over its spot.
        for (int i = dropX.Count - 1; i >= 0; i--)
        {
            if ((transform.position.x - dropX[i]) * direction >= 0f)
            {
                FallingBomb bomb = Instantiate(bombPrefab, transform.position, Quaternion.identity).GetComponent<FallingBomb>();
                bomb.Setup(new Vector3(dropX[i], 0f, laneZ), fallTime, warnings[i], explosionPrefab);
                dropX.RemoveAt(i);
                warnings.RemoveAt(i);
            }
        }

        if ((transform.position.x - endX) * direction > 0f)
            Destroy(gameObject);
    }
}
