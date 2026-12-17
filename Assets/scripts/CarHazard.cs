using UnityEngine;

// A car that speeds along the player's lane after a flashing warning stripe. Backflip over it.
public class CarHazard : MonoBehaviour
{
    public float warningTime = 1.4f;
    public float speed = 11f;
    public float halfLength = 1.4f;
    [Tooltip("The player is safe above this height (player centre), i.e. mid-flip.")]
    public float safeHeight = 2.2f;
    public Renderer warningStripe; // Child; detached at start so it stays on the lane.
    public Transform body;         // The car model, turned to face its direction.

    [HideInInspector] public float direction = 1f; // +1 drives right, -1 drives left

    private Transform player;
    private GameManager gameManager;
    private float age;

    void Start()
    {
        player = FindFirstObjectByType<PlayerMovement>().transform;
        gameManager = FindFirstObjectByType<GameManager>();

        warningStripe.transform.SetParent(null, true);
        warningStripe.transform.position = new Vector3(0f, 0.03f, transform.position.z);
        body.rotation = Quaternion.LookRotation(Vector3.right * direction);

        Destroy(warningStripe.gameObject, warningTime);
        Destroy(gameObject, warningTime + 40f / speed);
    }

    void Update()
    {
        age += Time.deltaTime;

        if (age < warningTime)
        {
            if (warningStripe != null)
                warningStripe.enabled =Mathf.PingPong(age * 6f, 1f) > 0.4f;
            return;
        }

        transform.position += Vector3.right * direction * speed * Time.deltaTime;

        if (Mathf.Abs(player.position.x - transform.position.x) < halfLength + 0.4f &&
            Mathf.Abs(player.position.z - transform.position.z) < 1.5f &&
            player.position.y < safeHeight)
        {
            gameManager.PlayerDied();
        }
    }
}
