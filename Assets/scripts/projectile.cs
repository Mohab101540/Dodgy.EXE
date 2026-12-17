using UnityEngine;

public class Projectile : MonoBehaviour
{
    public enum ProjectileType
    {
        Normal,
        Purple,
        Red,
        Yellow,
        Blue,
        Bouncer,
        Explosive,
        Curver,
        Homing
    }

    public ProjectileType projectileType = ProjectileType.Normal;

    [Header("Red Projectile")]
    public GameObject normalProjectilePrefab;
    public float splitDelay = 0.6f;
    public float splitSpeed = 12f;

    [Header("Yellow Projectile")]
    public float yellowSplitDelay = 0.8f;
    public float yellowSplitSpeed = 10f;
    public float yellowSpreadAngle = 25f;

    [Header("Bouncer Settings")]
    public float bouncerDirectionChange = 25f;
    public float bouncerMinSpeed = 7f;
    public float bouncerMaxSpeed = 12f;
    public int bouncerMaxBounces = 8;

    [Header("Explosive")]
    public float explosionRadius = 1.8f;
    public GameObject warningPrefab;
    public ExplosionHazard explosionPrefab;
    public Color explosiveColor = new Color(1f, 0.45f, 0f);

    // Set by the thrower before Start: where the lob lands.
    [HideInInspector] public Vector3 explosiveTarget;

    [Header("Looks")]
    [Tooltip("The normal model holder; swapped for explosiveLook when this shot becomes an explosive lob.")]
    public GameObject normalLook;
    public GameObject explosiveLook;

    [Header("Curver - swings out wide, then arcs back into the player")]
    public float curveAngle = 32f;

    [Header("Homing - follows the player for a moment, then flies straight")]
    public float homingTime = 1.4f;
    public float homingTurnRate = 75f;
    public float homingStopDistance = 6f;

    private Vector3 curveAcceleration;
    private float homingTimer;
    private Transform target;

    [Header("Cleanup")]
    public float maxLifetime = 10f;

    private bool hasSplit = false;
    private int bounceCount = 0;
    private bool exploded = false;
    private GameObject warningRing;

    void Start()
    {
        // Safety net for projectiles that escape the arena without hitting anything.
        Destroy(gameObject, maxLifetime);

        // Fast projectiles (purple ~28 m/s) can skip past the player with discrete collision.
        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        if (projectileType == ProjectileType.Red)
        {
            Invoke(nameof(SplitRed), splitDelay);
        }

        if (projectileType == ProjectileType.Yellow)
        {
            Invoke(nameof(SplitYellow), yellowSplitDelay);
        }

        if (projectileType == ProjectileType.Explosive)
        {
            SetUpExplosive();
        }

        if (projectileType == ProjectileType.Curver)
        {
            SetUpCurver();
        }

        if (projectileType == ProjectileType.Homing)
        {
            GameObject player = GameObject.FindWithTag("Player");

            if (player != null)
                target = player.transform;
        }
    }

    void FixedUpdate()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb == null)
            return;

        if (projectileType == ProjectileType.Curver)
        {
            rb.AddForce(curveAcceleration, ForceMode.Acceleration);
        }

        if (projectileType == ProjectileType.Homing && target != null && homingTimer < homingTime)
        {
            homingTimer += Time.fixedDeltaTime;

            Vector3 toPlayer = target.position - transform.position;
            Vector3 velocity = rb.linearVelocity;

            // It stops chasing when it gets close (so a late dodge always works)
            // or once it has flown past the player (so it can't U-turn).
            if (toPlayer.magnitude < homingStopDistance || Vector3.Dot(toPlayer, velocity) <= 0f)
            {
                homingTimer = homingTime;
                return;
            }

            Vector3 newDirection =
                Vector3.RotateTowards(
                    velocity.normalized,
                    toPlayer.normalized,
                    homingTurnRate * Mathf.Deg2Rad * Time.fixedDeltaTime,
                    0f
                );

            rb.linearVelocity = newDirection * velocity.magnitude;
        }
    }

    // =========================
    // CURVER - ARC SHOT
    // =========================

    void SetUpCurver()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        GameObject player = GameObject.FindWithTag("Player");

        if (rb == null || player == null)
            return;

        Vector3 aim = rb.linearVelocity;
        float speed = aim.magnitude;

        if (speed < 0.1f)
            return;

        // Swing out to a random side...
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 outward = Quaternion.Euler(0f, curveAngle * side, 0f) * aim;
        rb.linearVelocity = outward;

        // ...then a steady sideways pull brings it back onto the aim line right at the player.
        float distance = Vector3.Distance(transform.position, player.transform.position);
        float time = distance / (speed * Mathf.Cos(curveAngle * Mathf.Deg2Rad));
        Vector3 sideways = outward - Vector3.Project(outward, aim.normalized);

        curveAcceleration = -sideways * 2f / time;
    }

    private void OnDestroy()
    {
        if (warningRing != null)
            Destroy(warningRing);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // =========================
        // PLAYER HIT
        // =========================

        if (collision.gameObject.CompareTag("Player"))
        {
            GameManager gameManager =
                FindFirstObjectByType<GameManager>();

            if (gameManager != null)
            {
                gameManager.PlayerDied();
            }

            Destroy(gameObject);
            return;
        }

        // =========================
        // EXPLOSIVE
        // =========================

        if (projectileType == ProjectileType.Explosive)
        {
            Explode();
            return;
        }

        // =========================
        // BOUNCER
        // =========================

        if (projectileType == ProjectileType.Bouncer)
        {
            HandleBouncerBounce(collision);
            return;
        }

        // =========================
        // OTHER PROJECTILES
        // =========================

        Destroy(gameObject);
    }

    // =========================
    // EXPLOSIVE - WARNING + BLAST
    // =========================

    void SetUpExplosive()
    {
        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb != null)
            rb.useGravity = true;

        transform.localScale *= 1.4f;

        if (explosiveLook != null)
        {
            if (normalLook != null)
                normalLook.SetActive(false);

            explosiveLook.SetActive(true);
        }

        Renderer projectileRenderer = GetComponent<Renderer>();

        if (projectileRenderer != null)
            projectileRenderer.material.color = explosiveColor;

        // Flat red disc on the floor where the lob will land.
        warningRing =
            Instantiate(
                warningPrefab,
                new Vector3(explosiveTarget.x, 0.02f, explosiveTarget.z),
                Quaternion.identity
            );

        warningRing.transform.localScale =
            new Vector3(explosionRadius * 2f, 0.01f, explosionRadius * 2f);
    }

    void Explode()
    {
        if (exploded)
            return;

        exploded = true;

        Vector3 center = transform.position;

        foreach (Collider hit in Physics.OverlapSphere(center, explosionRadius))
        {
            if (hit.CompareTag("Player"))
            {
                GameManager gameManager =
                    FindFirstObjectByType<GameManager>();

                if (gameManager != null)
                    gameManager.PlayerDied();

                break;
            }
        }

        ExplosionHazard explosion =
            Instantiate(
                explosionPrefab,
                new Vector3(center.x, 0.03f, center.z),
                Quaternion.identity
            );

        explosion.blastRadius = explosionRadius;

        Destroy(gameObject);
    }

    // =========================
    // BOUNCER MOVEMENT
    // =========================

    void HandleBouncerBounce(Collision collision)
    {
        bounceCount++;

        if (bounceCount >= bouncerMaxBounces)
        {
            Destroy(gameObject);
            return;
        }

        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb == null)
            return;

        // Get the direction the projectile was already moving.
        Vector3 currentDirection = rb.linearVelocity.normalized;

        // Add a random horizontal direction change.
        float randomAngle =
            Random.Range(
                -bouncerDirectionChange,
                bouncerDirectionChange
            );

        Vector3 newDirection =
            Quaternion.Euler(
                0f,
                randomAngle,
                0f
            ) * currentDirection;

        // Add a small random speed change.
        float newSpeed =
            Random.Range(
                bouncerMinSpeed,
                bouncerMaxSpeed
            );

        // Keep the physics bounce's vertical direction,
        // but make the horizontal movement more unpredictable.
        Vector3 velocity = rb.linearVelocity;

        Vector3 horizontalDirection =
            new Vector3(
                newDirection.x,
                0f,
                newDirection.z
            ).normalized;

        float verticalSpeed = velocity.y;

        rb.linearVelocity =
            horizontalDirection * newSpeed;

        // Preserve some of the bounce's vertical movement.
        rb.linearVelocity = new Vector3(
            rb.linearVelocity.x,
            verticalSpeed,
            rb.linearVelocity.z
        );
    }

    // =========================
    // RED - SPLITS INTO 3
    // =========================

    void SplitRed()
    {
        if (hasSplit)
            return;

        hasSplit = true;

        if (normalProjectilePrefab == null)
        {
            Debug.LogError(
                "RED PROJECTILE: Normal Projectile Prefab is NOT assigned!"
            );

            return;
        }

        Rigidbody originalRb = GetComponent<Rigidbody>();

        Vector3 forwardDirection = Vector3.forward;

        if (originalRb != null &&
            originalRb.linearVelocity.sqrMagnitude > 0.01f)
        {
            forwardDirection =
                originalRb.linearVelocity.normalized;
        }

        GameObject[] spawnedProjectiles =
            new GameObject[3];

        for (int i = 0; i < 3; i++)
        {
            float angle =
                -30f + (i * 30f);

            Vector3 direction =
                Quaternion.Euler(
                    0f,
                    angle,
                    0f
                ) * forwardDirection;

            Vector3 spawnPosition =
                transform.position +
                direction * 0.5f;

            GameObject splitProjectile =
                Instantiate(
                    normalProjectilePrefab,
                    spawnPosition,
                    Quaternion.identity
                );

            spawnedProjectiles[i] =
                splitProjectile;

            Rigidbody rb =
                splitProjectile.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity =
                    direction.normalized *
                    splitSpeed;
            }
        }

        IgnoreProjectileCollisions(
            spawnedProjectiles
        );

        Destroy(gameObject);
    }

    // =========================
    // YELLOW - SPLITS INTO 5
    // =========================

    void SplitYellow()
    {
        if (hasSplit)
            return;

        hasSplit = true;

        if (normalProjectilePrefab == null)
        {
            Debug.LogError(
                "YELLOW PROJECTILE: Normal Projectile Prefab is NOT assigned!"
            );

            return;
        }

        Rigidbody originalRb =
            GetComponent<Rigidbody>();

        Vector3 forwardDirection =
            Vector3.forward;

        if (originalRb != null &&
            originalRb.linearVelocity.sqrMagnitude > 0.01f)
        {
            forwardDirection =
                originalRb.linearVelocity.normalized;
        }

        GameObject[] spawnedProjectiles =
            new GameObject[5];

        for (int i = 0; i < 5; i++)
        {
            float angle =
                -yellowSpreadAngle * 2f +
                (i * yellowSpreadAngle);

            Vector3 direction =
                Quaternion.Euler(
                    0f,
                    angle,
                    0f
                ) * forwardDirection;

            Vector3 spawnPosition =
                transform.position +
                direction * 0.5f;

            GameObject splitProjectile =
                Instantiate(
                    normalProjectilePrefab,
                    spawnPosition,
                    Quaternion.identity
                );

            spawnedProjectiles[i] =
                splitProjectile;

            Rigidbody rb =
                splitProjectile.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity =
                    direction.normalized *
                    yellowSplitSpeed;
            }
        }

        IgnoreProjectileCollisions(
            spawnedProjectiles
        );

        Destroy(gameObject);
    }

    // =========================
    // IGNORE SPLIT COLLISIONS
    // =========================

    void IgnoreProjectileCollisions(
        GameObject[] projectiles
    )
    {
        for (int i = 0;
             i < projectiles.Length;
             i++)
        {
            Collider colliderA =
                projectiles[i]
                .GetComponent<Collider>();

            for (int j = i + 1;
                 j < projectiles.Length;
                 j++)
            {
                Collider colliderB =
                    projectiles[j]
                    .GetComponent<Collider>();

                if (colliderA != null &&
                    colliderB != null)
                {
                    Physics.IgnoreCollision(
                        colliderA,
                        colliderB
                    );
                }
            }
        }
    }
}