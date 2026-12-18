using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Game Over")]
    public GameObject gameOverText;
    public GameObject restartButton;

    [Header("Score")]
    public TextMeshProUGUI scoreText;
    public float scorePerSecond = 10f;

    [Header("HUD")]
    public TextMeshProUGUI bestText;
    public TextMeshProUGUI goalText;
    public TextMeshProUGUI controlsHintText;

    [Header("Hit Feedback")]
    public float shakeDuration = 0.35f;
    public float shakeStrength = 0.4f;
    public Image hitFlash; // Hidden red overlay under GameUI; its Image colour sets the flash.

    [Header("Orb Popup")]
    public ScorePopup scorePopupPrefab; // Assets/prefabs/ScorePopup

    [Header("Lane Barrier")]
    public GameObject barrierPrefab; // Assets/prefabs/LaneBarrier
    public float barrierUnlockScore = 100f;

    [Header("Main Thrower")]
    public Thrower mainThrower;

    [Header("Extra Throwers")]
    public GameObject redThrower;
    public GameObject purpleThrower;

    [Header("Boss")]
    public GameObject bossPrefab;
    public Transform bossSpawnPoint;

    [Header("Milestone UI")]
    public GameObject milestoneText;

    [Header("Collectibles")]
    public float collectibleInterval = 4f;
    public float collectibleValue = 25f;
    public GameObject collectiblePrefab; // Assets/prefabs/Collectible

    [Header("Levels")]
    [Tooltip("Every level in play order. The chosen level's values replace the progression fields below.")]
    public LevelData[] levels;
    public HazardSpawner hazards;
    public Light sun;
    [Tooltip("One look per world (LevelData.world picks one): lighting, fog and sky colours.")]
    public WorldLook[] worlds;

    [System.Serializable]
    public class WorldLook
    {
        public string name;
        public GameObject environment; // Floor, scenery and sky for this world
        public bool useFog = true;
        public Color sunColor = Color.white;
        public float sunIntensity = 1f;
        public Color ambient = Color.gray;
        public Color fog = Color.gray;
        public Color sky = Color.gray;

        public void Apply(Light sun)
        {
            if (sun != null)
            {
                sun.color = sunColor;
                sun.intensity = sunIntensity;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = useFog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 90f;
            RenderSettings.fogColor = fog;

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = sky;
            }
        }
    }

    [Header("Progression (score, -1 = never)")]
    public float purpleUnlockScore = 50f;
    public float redUnlockScore = 100f;
    public float blueUnlockScore = 75f;
    public float bouncerUnlockScore = 125f;
    public float explosiveUnlockScore = 150f;
    public float curverUnlockScore = -1f;
    public float homingUnlockScore = -1f;

    // Announced when the curving / homing shots join in, one name per world.
    private static readonly string[] curverNames = { "STOP SIGNS - THEY CURVE!", "BOOMERANG BLADES!", "ROTOR BLADES - THEY CURVE!", "FIRE HORNS - THEY CURVE!" };
    private static readonly string[] homingNames = { "DRONES - THEY FOLLOW YOU!", "SAND SPIRITS - THEY FOLLOW YOU!", "SEEKER DRONES!", "FIRE WISPS - THEY FOLLOW YOU!" };
    public float extraThrowersFrom = 100f;
    public float extraThrowersUntil = 200f;
    public float bossScore = 201f;
    public float bossPhaseTwoScore = 276f;
    public float winScore = 351f;
    public float throwIntervalStart = 2.6f;
    public float throwIntervalMin = 1.2f;

    [Header("Turrets")]
    // The two Turret objects in the Hierarchy. Their Turret component starts disabled
    // and is switched on at turretUnlockScore.
    public Turret[] turrets;
    public float turretUnlockScore = 50f;

    private float score;
    private bool turretsSpawned = false;
    private PlayerMovement playerMovement;
    private float collectibleTimer = 0f;
    private bool gameOver = false;

    private bool purpleUnlocked = false;
    private bool redUnlocked = false;

    private bool extraThrowersActive = false;
    private bool extraThrowersDone = false;

    private bool bossActive = false;
    private bool bossDone = false;
    private bool bossPhaseTwo = false;
    private LevelData level;
    private int levelIndex;
    static readonly string[] MapScenes = { "City", "Desert", "SkyBase", "LavaCore" };
    public bool DirectMap { get; private set; }
    private GameObject currentBoss;

    private MenuManager menu;
    private int orbsThisRun = 0;
    private bool barrierSpawned = false;
    private int bestScore;

    const string HighScoreKey = "HighScore";

    // Best score ever, saved in PlayerPrefs so it survives closing the app.
    public static int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);

    void Start()
    {
        score = 0f;
        bestScore = HighScore;

        // The previous run froze time on game over / win.
        Time.timeScale = 1f;

        playerMovement = FindFirstObjectByType<PlayerMovement>();

        ApplyLevel();

        // Turrets are hidden until the level calls them in (they rise out of the floor).
        foreach (Turret turret in turrets)
        {
            if (turret != null)
                turret.gameObject.SetActive(false);
        }

        if (goalText != null)
        {
            string prefix = level != null ? "Level " + level.levelName + ": " : "";
            goalText.text = prefix + (bossScore >= 0f ? "Survive the boss - reach " : "Survive - reach ")
                + Mathf.FloorToInt(winScore);
        }

        if (controlsHintText != null)
        {
            controlsHintText.text = PlatformControls.ShowMobileControls
                ? "Swipe to move   |   FLIP to backflip   |   Grab green orbs"
                : "A / D to move   |   Space to backflip   |   Grab green orbs";
        }

        UpdateScoreUI();

        // Extra throwers start disabled.
        if (redThrower != null)
            redThrower.SetActive(false);

        if (purpleThrower != null)
            purpleThrower.SetActive(false);

        // Boss starts disabled because we spawn it later.
        bossActive = false;
        currentBoss = null;

        // Hide Game Over UI. Its Canvas must be on, or the text can never appear.
        if (gameOverText != null)
        {
            gameOverText.transform.root.gameObject.SetActive(true);
            gameOverText.SetActive(false);
        }

        if (restartButton != null)
            restartButton.SetActive(false);

        if (milestoneText != null)
            milestoneText.SetActive(false);

        // The start menu holds the game frozen until Play. Without menus the run starts at once.
        menu = FindFirstObjectByType<MenuManager>();

        if (menu != null)
            menu.OnSceneStarted(this);
    }

    void Update()
    {
        if (gameOver)
            return;

        // Increase score.
        score += scorePerSecond * Time.deltaTime;

        UpdateScoreUI();

        // =========================================
        // COLLECTIBLES
        // =========================================

        collectibleTimer += Time.deltaTime;

        if (collectibleTimer >= collectibleInterval)
        {
            collectibleTimer = 0f;
            SpawnCollectible();
        }

        // =========================================
        // MAIN THROWER DIFFICULTY
        // =========================================

        if (mainThrower != null)
        {
            // Throws speed up smoothly over the level instead of jumping every 100 points.
            mainThrower.throwInterval =
                Mathf.Lerp(throwIntervalStart, throwIntervalMin, score / winScore);

            if (Reached(purpleUnlockScore) && !purpleUnlocked)
            {
                purpleUnlocked = true;
                mainThrower.UnlockPurple();
            }

            if (Reached(redUnlockScore) && !redUnlocked)
            {
                redUnlocked = true;
                mainThrower.UnlockRed();
            }

            if (Reached(blueUnlockScore) && !mainThrower.blueUnlocked)
            {
                mainThrower.UnlockBlue();
            }

            if (Reached(bouncerUnlockScore) && !mainThrower.bouncerUnlocked)
            {
                mainThrower.UnlockBouncer();
                ShowMilestone("BOUNCERS!");
            }

            if (Reached(explosiveUnlockScore) && !mainThrower.explosiveUnlocked)
            {
                mainThrower.UnlockYellow();
                mainThrower.UnlockExplosive();
                ShowMilestone("EXPLOSIVES! WATCH THE RED CIRCLES");
            }

            if (Reached(curverUnlockScore) && !mainThrower.curverUnlocked)
            {
                mainThrower.UnlockCurver();
                ShowMilestone(curverNames[Mathf.Clamp(WorldModels.CurrentWorld, 0, 3)]);
            }

            if (Reached(homingUnlockScore) && !mainThrower.homingUnlocked)
            {
                mainThrower.UnlockHoming();
                ShowMilestone(homingNames[Mathf.Clamp(WorldModels.CurrentWorld, 0, 3)]);
            }
        }

        // =========================================
        // TURRETS
        // =========================================

        if (Reached(turretUnlockScore) && !turretsSpawned && !bossActive)
        {
            StartTurrets();
        }

        if (Reached(barrierUnlockScore) && !barrierSpawned)
        {
            SpawnBarrier();
        }

        if (hazards != null)
            hazards.Tick(score, bossActive);

        // =========================================
        // BOSS (survive it until the win score)
        // =========================================

        if (Reached(bossScore) && !bossActive && !bossDone)
        {
            // The boss fight runs alone so its patterns stay readable.
            StopTurrets();
            SpawnBoss();
        }

        if (Reached(bossPhaseTwoScore) && bossActive && !bossPhaseTwo && currentBoss != null)
        {
            bossPhaseTwo = true;

            BossController boss =
                currentBoss.GetComponent<BossController>();

            if (boss != null)
                boss.EnterPhaseTwo();

            ShowMilestone("BOSS ENRAGED!");
        }

        // =========================================
        // BOSS: SCORE 200
        // =========================================

        if (score >= winScore)
        {
            if (bossActive)
                DestroyBoss();

            WinGame();
            return;
        }

        // =========================================
        // EXTRA THROWERS (a timed trial)
        // =========================================

        // extraThrowersDone stops this from re-enabling them every frame after the trial.
        if (Reached(extraThrowersFrom) && !extraThrowersActive && !extraThrowersDone)
        {
            extraThrowersActive = true;

            if (redThrower != null)
                redThrower.SetActive(true);

            if (purpleThrower != null)
                purpleThrower.SetActive(true);

            ShowMilestone(
                "DOUBLE THROWERS!"
            );

            Debug.Log(
                "EXTRA THROWERS ACTIVE!"
            );
        }

        // =========================================
        // EXTRA THROWERS: SCORE 1200
        // =========================================

        if (score >= extraThrowersUntil && extraThrowersActive)
        {
            extraThrowersActive = false;
            extraThrowersDone = true;

            if (redThrower != null)
                redThrower.SetActive(false);

            if (purpleThrower != null)
                purpleThrower.SetActive(false);

            ShowMilestone(
                "TRIAL COMPLETE!"
            );

            Debug.Log(
                "EXTRA THROWERS REMOVED!"
            );
        }
    }

    // A negative unlock score means "never in this level".
    bool Reached(float unlockScore)
    {
        return unlockScore >= 0f && score >= unlockScore;
    }

    // Copies the chosen level's settings over the Inspector defaults and sets the world's look.
    void ApplyLevel()
    {
        if (levels == null || levels.Length == 0)
            return;

        levelIndex = Mathf.Clamp(Progress.CurrentLevel, 0, levels.Length - 1);
        // Opening a map directly in the editor starts its first level without changing unlocks.
        int world = System.Array.IndexOf(MapScenes, gameObject.scene.name);
        DirectMap = world >= 0 && !Progress.InCampaign;
        if (DirectMap)
            levelIndex = System.Array.FindIndex(levels, item => item != null && item.world == world);
        level = levels[levelIndex];

        winScore = level.winScore;
        scorePerSecond = level.scorePerSecond;
        throwIntervalStart = level.throwIntervalStart;
        throwIntervalMin = level.throwIntervalMin;
        purpleUnlockScore = level.purpleAt;
        redUnlockScore = level.redAt;
        blueUnlockScore = level.blueAt;
        bouncerUnlockScore = level.bouncerAt;
        explosiveUnlockScore = level.explosiveAt;
        curverUnlockScore = level.curverAt;
        homingUnlockScore = level.homingAt;
        turretUnlockScore = level.turretsAt;
        barrierUnlockScore = level.barrierAt;
        extraThrowersFrom = level.extraThrowersFrom;
        extraThrowersUntil = level.extraThrowersUntil;
        bossScore = level.bossAt;
        bossPhaseTwoScore = level.bossEnragedAt;

        if (level.bossPrefab != null)
            bossPrefab = level.bossPrefab;

        if (hazards != null)
            hazards.Begin(level, playerMovement);

        // Throwers, turrets and everything spawned later wear this world's models.
        WorldModels.ShowAll(level.world);

        // Only the chosen world's environment is shown.
        for (int i = 0; i < worlds.Length; i++)
        {
            if (worlds[i].environment != null)
                worlds[i].environment.SetActive(i == level.world);
        }

        if (level.world < worlds.Length)
            worlds[level.world].Apply(sun);

        if (!string.IsNullOrEmpty(level.intro))
            ShowMilestone(level.intro);
    }

    // =============================================
    // BOSS SPAWN
    // =============================================

    void SpawnBoss()
    {
        bossActive = true;

        if (bossPrefab == null)
        {
            Debug.LogError(
                "BOSS PREFAB IS NOT ASSIGNED!"
            );

            return;
        }

        Vector3 spawnPosition;

        if (bossSpawnPoint != null)
        {
            spawnPosition =
                bossSpawnPoint.position;
        }
        else
        {
            // Default Boss position.
            spawnPosition =
                new Vector3(
                    0f,
                    2f,
                    8f
                );
        }

        currentBoss =
            Instantiate(
                bossPrefab,
                spawnPosition,
                Quaternion.identity
            );

        Debug.Log(
            "BOSS HAS SPAWNED!"
        );

        ShowMilestone(
            level != null && level.bossName != "" ? level.bossName + " - SURVIVE!" : "BOSS BATTLE!"
        );

        GameAudio.Play(GameAudio.Sound.Boss);
    }

    // =============================================
    // LANE BARRIER
    // =============================================

    void SpawnBarrier()
    {
        barrierSpawned = true;

        if (barrierPrefab == null || playerMovement == null)
            return;

        Transform player = playerMovement.transform;

        // Starts at the far end of the lane from the player so it never appears on top of them.
        float x = player.position.x > 0f ? -playerMovement.arenaLimit : playerMovement.arenaLimit;

        GameObject barrier =
            Instantiate(
                barrierPrefab,
                new Vector3(x, barrierPrefab.transform.position.y, player.position.z),
                Quaternion.identity
            );

        LaneBarrier laneBarrier = barrier.GetComponent<LaneBarrier>();

        if (laneBarrier != null)
            laneBarrier.limit = playerMovement.arenaLimit;
    }

    // =============================================
    // BOSS DESTROY
    // =============================================

    void DestroyBoss()
    {
        bossActive = false;
        bossDone = true;

        if (currentBoss != null)
        {
            BossController boss =
                currentBoss.GetComponent<BossController>();

            if (boss != null)
            {
                boss.StopAttacking();
            }

            Destroy(currentBoss);

            currentBoss = null;
        }

        Debug.Log(
            "BOSS HAS BEEN DEFEATED!"
        );

        ShowMilestone(
            "BOSS DEFEATED!"
        );
    }

    // =============================================
    // SCORE UI
    // =============================================

    public void AddScore(float amount)
    {
        if (gameOver)
            return;

        score += amount;

        UpdateScoreUI();
    }

    // Each orb is also shop currency, saved between sessions.
    public void CollectOrb(Vector3 position, float value)
    {
        if (gameOver)
            return;

        orbsThisRun++;
        ShopData.AddOrbs(1);

        if (scoreText != null)
            ScorePopup.Show(scorePopupPrefab, scoreText.canvas, position, "+" + Mathf.RoundToInt(value));

        GameAudio.Play(GameAudio.Sound.Collect);
    }

    // =============================================
    // TURRETS
    // =============================================

    void StartTurrets()
    {
        turretsSpawned = true;

        foreach (Turret turret in turrets)
        {
            if (turret != null)
            {
                turret.gameObject.SetActive(true);
                turret.enabled = true;
            }
        }

        ShowMilestone("TURRETS ONLINE!");
    }

    void StopTurrets()
    {
        foreach (Turret turret in turrets)
        {
            if (turret != null)
                turret.StopFiring();
        }
    }

    // =============================================
    // COLLECTIBLE SPAWN
    // =============================================

    void SpawnCollectible()
    {
        if (playerMovement == null || collectiblePrefab == null)
            return;

        Transform player = playerMovement.transform;

        // Spawn on the player's movement line so every orb is reachable.
        Vector3 spawnPosition =
            new Vector3(
                Random.Range(
                    -playerMovement.arenaLimit,
                    playerMovement.arenaLimit
                ),
                player.position.y,
                player.position.z
            );

        GameObject orb =
            Instantiate(collectiblePrefab, spawnPosition, Quaternion.identity);

        Collectible collectible = orb.GetComponent<Collectible>();

        if (collectible != null)
            collectible.value = collectibleValue;
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text =
                "Score: " + Mathf.FloorToInt(score);
        }

        if (bestText != null)
        {
            bestText.text =
                "Best: " + Mathf.Max(bestScore, Mathf.FloorToInt(score));
        }
    }

    // =============================================
    // PLAYER DEATH
    // =============================================

    public void PlayerDied()
    {
        if (gameOver)
            return;

        Debug.Log(
            "GAME OVER! Score: " +
            Mathf.FloorToInt(score)
        );

        GameAudio.Play(GameAudio.Sound.Hit);
        PlayHitFeedback();

        EndGame("GAME OVER", false);
    }

    // =============================================
    // HIT FEEDBACK
    // =============================================

    // Camera shake, red flash and a phone buzz. Public so a future shield hit can reuse it.
    public void PlayHitFeedback()
    {
        StartCoroutine(HitFeedbackRoutine());

#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

    // Unscaled time: a hit freezes the game straight after.
    IEnumerator HitFeedbackRoutine()
    {
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 camStart = cam != null ? cam.localPosition : Vector3.zero;
        Color red = hitFlash != null ? hitFlash.color : Color.clear;

        if (hitFlash != null)
            hitFlash.gameObject.SetActive(true);

        for (float t = 0f; t < shakeDuration; t += Time.unscaledDeltaTime)
        {
            float fade = 1f - t / shakeDuration;

            if (cam != null)
                cam.localPosition = camStart + Random.insideUnitSphere * shakeStrength * fade;

            if (hitFlash != null)
                hitFlash.color = new Color(red.r, red.g, red.b, red.a * fade);

            yield return null;
        }

        if (cam != null)
            cam.localPosition = camStart;

        if (hitFlash != null)
        {
            hitFlash.color = red;
            hitFlash.gameObject.SetActive(false);
        }
    }

    // =============================================
    // WIN: SURVIVE THE BOSS
    // =============================================

    void WinGame()
    {
        if (gameOver)
            return;

        Debug.Log(
            "YOU WIN! Score: " +
            Mathf.FloorToInt(score)
        );

        EndGame("YOU WIN!", true);
    }

    void EndGame(string message, bool won)
    {
        gameOver = true;

        // Stop ALL throwers.
        Thrower[] throwers =
            FindObjectsByType<Thrower>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (Thrower thrower in throwers)
        {
            thrower.StopThrowing();
        }

        // Stop Boss.
        if (currentBoss != null)
        {
            BossController boss =
                currentBoss.GetComponent<BossController>();

            if (boss != null)
            {
                boss.StopAttacking();
            }
        }

        StopTurrets();

        if (hazards != null)
            hazards.Stop();

        CancelInvoke(nameof(HideMilestone));
        HideMilestone();

        if (Mathf.FloorToInt(score) > HighScore)
            PlayerPrefs.SetInt(HighScoreKey, Mathf.FloorToInt(score));

        // Clearing a level opens the next one and pays out orbs.
        int levelReward = 0;

        if (won && level != null && !DirectMap)
            levelReward = Progress.CompleteLevel(levelIndex, level.reward);

        // Also writes the high score to disk.
        ShopData.Save();

        GameAudio.StopMusic();
        GameAudio.Play(won ? GameAudio.Sound.Win : GameAudio.Sound.Lose);

        // The menus' Game Over / Win screen replaces the old GameOverText and RestartButton.
        if (menu != null)
        {
            menu.ShowEndScreen(won, Mathf.FloorToInt(score), orbsThisRun, levelReward,
                won && !DirectMap && level != null && levelIndex + 1 < levels.Length);
        }
        else if (gameOverText != null)
        {
            TextMeshProUGUI text =
                gameOverText.GetComponentInChildren<TextMeshProUGUI>(true);

            if (text != null)
            {
                text.text =
                    message + "\nScore: " +
                    Mathf.FloorToInt(score) +
                    "\nBest: " + HighScore;
            }

            gameOverText.SetActive(true);
        }

        // Show Restart button.
        if (menu == null && restartButton != null)
        {
            restartButton.SetActive(true);
        }

        // Freezes projectiles, splits, collectibles and the player until restart.
        Time.timeScale = 0f;
    }

    // =============================================
    // RESTART
    // =============================================

    public void LoadLevel(int index)
    {
        Progress.CurrentLevel = index;
        Progress.InCampaign = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(MapScenes[levels[index].world]);
    }

    public void LoadMainMenu()
    {
        Progress.InCampaign = false;
        Progress.CurrentLevel = 0;
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    // =============================================
    // MILESTONE POPUP
    // =============================================

    public void ShowMilestone(string message)
    {
        if (milestoneText == null)
            return;

        TextMeshProUGUI text =
            milestoneText.GetComponent<TextMeshProUGUI>();

        if (text != null)
        {
            text.text = message;

            milestoneText.SetActive(true);

            CancelInvoke(
                nameof(HideMilestone)
            );

            Invoke(
                nameof(HideMilestone),
                2f
            );
        }
    }

    void HideMilestone()
    {
        if (milestoneText != null)
        {
            milestoneText.SetActive(false);
        }
    }
}