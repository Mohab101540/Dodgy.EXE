using UnityEngine;

// A column event across the lane: it charges up, then erupts for a moment. Move sideways out of
// it; jumping does not help. Each world has its own look (manhole steam, sandworm, orbital laser,
// fire geyser), picked from looks[] by the current world.
public class LaserHazard : MonoBehaviour
{
    [System.Serializable]
    public class Look
    {
        public GameObject root;        // Everything for this world, hidden in the other worlds
        public Transform beam;         // Optional tall column: thin while charging, full width when firing
        public Renderer beamRenderer;
        public Color chargeColor = new Color(1f, 0.2f, 0.2f);
        public Color fireColor = new Color(1f, 0.9f, 0.9f);
        public Transform popUp;        // Optional model that shoots up out of the ground when it fires
    }

    public float chargeTime = 1.5f;
    public float fireTime = 0.6f;
    public float width = 1.2f;
    public Look[] looks;

    private Look look;
    private Transform player;
    private GameManager gameManager;
    private float age;

    void Start()
    {
        player = FindFirstObjectByType<PlayerMovement>().transform;
        gameManager = FindFirstObjectByType<GameManager>();

        int world = Mathf.Clamp(WorldModels.CurrentWorld, 0, looks.Length - 1);

        for (int i = 0; i < looks.Length; i++)
            looks[i].root.SetActive(i == world);

        look = looks[world];
        SetPopUp(0f);
        Destroy(gameObject, chargeTime + fireTime);
    }

    void Update()
    {
        age += Time.deltaTime;
        bool firing = age >= chargeTime;

        if (look.beam != null)
        {
            Vector3 scale = look.beam.localScale;
            scale.x = scale.z = firing ? width : 0.15f + 0.1f * Mathf.PingPong(age * 4f, 1f);
            look.beam.localScale = scale;
            look.beamRenderer.material.color = firing ? look.fireColor : look.chargeColor;
        }

        if (!firing)
            return;

        // Shoots up fast, sinks back at the end.
        float t = age - chargeTime;
        SetPopUp(Mathf.Min(Mathf.Clamp01(t / 0.12f), Mathf.Clamp01((fireTime - t) / 0.15f)));

        if (Mathf.Abs(player.position.x - transform.position.x) < width * 0.5f + 0.3f)
            gameManager.PlayerDied();
    }

    void SetPopUp(float amount)
    {
        if (look.popUp != null)
            look.popUp.localScale = new Vector3(1f, Mathf.Max(0.01f, amount), 1f);
    }
}
