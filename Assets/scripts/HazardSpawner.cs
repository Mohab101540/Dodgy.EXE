using System.Collections.Generic;
using UnityEngine;

// World events. Sits on the GameManager object; GameManager calls Tick every frame. One event at a
// time with a gap between them, so they never stack up unfairly. The same four kinds of event look
// and are named differently in each world (WorldModels / LaserHazard looks pick the models):
//   sweep  - something races along your lane: backflip over it
//   drop   - things fall on red circles: stand somewhere else
//   column - a column charges then erupts: step out of it
//   wind   - a gust shoves you sideways for a few seconds: walk against it
public class HazardSpawner : MonoBehaviour
{
    public CarHazard carPrefab;     // Assets/prefabs/Hazards/Car
    public BombPlane planePrefab;   // Assets/prefabs/Hazards/BombPlane
    public LaserHazard laserPrefab; // Assets/prefabs/Hazards/Laser
    public ParticleSystem windPrefab; // Assets/prefabs/Hazards/Wind

    [Header("Wind")]
    public float windWarning = 1.2f;
    public float windDuration = 3f;
    public float windStrength = 3.5f; // Player walks at 7, so a gust can always be walked against

    [Header("Event names per world (City, Desert, Sky Base, Lava Core)")]
    public string[] sweepNames = { "RUSH HOUR!", "DUNE BUGGY!", "HOVER CART!", "LAVA BOULDER!" };
    public string[] dropNames = { "FALLING PIANOS!", "AIR RAID!", "MISSILE STRIKE!", "METEOR SHOWER!" };
    public string[] columnNames = { "MANHOLE BLAST!", "SANDWORM!", "ORBITAL LASER!", "FIRE GEYSER!" };
    public string[] windNames = { "WIND GUST", "SANDSTORM", "JET STREAM", "HEAT WAVE" };

    private LevelData level;
    private PlayerMovement player;
    private GameManager gameManager;
    private float timer;
    private bool stopped;

    public void Begin(LevelData levelData, PlayerMovement playerMovement)
    {
        level = levelData;
        player = playerMovement;
        gameManager = GetComponent<GameManager>();
        timer = 3f;
    }

    public void Stop()
    {
        stopped = true;
        CancelInvoke();

        if (player != null)
            player.externalPush = 0f;
    }

    public void Tick(float score, bool bossActive)
    {
        if (stopped || level == null || player == null)
            return;

        timer -= Time.deltaTime;

        if (timer > 0f)
            return;

        List<int> options = new List<int>();

        if (Reached(level.carsAt, score)) options.Add(0);
        if (Reached(level.bombsAt, score)) options.Add(1);
        if (Reached(level.lasersAt, score)) options.Add(2);
        if (Reached(level.windAt, score)) options.Add(3);

        if (options.Count == 0)
            return;

        // Bosses call their world's events a little more often.
        timer = level.hazardEvery * Random.Range(0.85f, 1.15f) * (bossActive ? 0.8f : 1f);

        int world = Mathf.Clamp(level.world, 0, 3);
        float lane = player.arenaLimit;
        Vector3 playerPos = player.transform.position;

        switch (options[Random.Range(0, options.Count)])
        {
            case 0:
                float side = Random.value < 0.5f ? -1f : 1f;
                CarHazard car = Instantiate(carPrefab, new Vector3(side * (lane + 7f), 0f, playerPos.z), Quaternion.identity);
                car.direction = -side;
                Announce(sweepNames[world] + (side > 0f ? "  <<" : "  >>"));
                break;

            case 1:
                BombPlane plane = Instantiate(planePrefab);
                plane.Setup(lane, playerPos);
                Announce(dropNames[world]);
                break;

            case 2:
                // Aimed near the player; later in a level two columns with a safe gap between.
                int count = score > level.winScore * 0.6f ? 2 : 1;
                float first = Mathf.Clamp(playerPos.x + Random.Range(-1.5f, 1.5f), -lane, lane);

                for (int i = 0; i < count; i++)
                {
                    float x = i == 0 ? first : Mathf.Clamp(first + (first > 0f ? -5f : 5f), -lane, lane);
                    Instantiate(laserPrefab, new Vector3(x, 0f, playerPos.z), Quaternion.identity);
                }

                Announce(columnNames[world]);
                break;

            case 3:
                windSide = Random.value < 0.5f ? -1f : 1f;
                Announce(windNames[world] + (windSide > 0f ? "  >>>" : "  <<<"));
                Invoke(nameof(StartWind), windWarning);
                timer += windWarning + windDuration;
                break;
        }
    }

    private float windSide;

    void StartWind()
    {
        if (stopped)
            return;

        player.externalPush = windSide * windStrength;

        if (windPrefab != null)
        {
            ParticleSystem streaks = Instantiate(windPrefab, new Vector3(-windSide * 14f, 1.5f, player.transform.position.z),
                Quaternion.LookRotation(Vector3.right * windSide));
            Destroy(streaks.gameObject, windDuration + 2f);
        }

        Invoke(nameof(StopWind), windDuration);
    }

    void StopWind()
    {
        player.externalPush = 0f;
    }

    void Announce(string text)
    {
        if (gameManager != null)
            gameManager.ShowMilestone(text);
    }

    static bool Reached(float at, float score) => at >= 0f && score >= at;
}
