using UnityEngine;

// One level's settings (Assets/Levels). GameManager reads the chosen level when the scene starts.
// Every "...At" value is a score; -1 means that thing never appears in this level.
[CreateAssetMenu(menuName = "Dodge Game/Level")]
public class LevelData : ScriptableObject
{
    [Header("Level")]
    public string levelName = "1-1";
    public string title = "First Steps";
    [Tooltip("0 City, 1 Desert, 2 Sky Base, 3 Lava Core. Picks the environment and colours.")]
    public int world;
    [Tooltip("Shown at the start of the level.")]
    public string intro = "DODGE THE THROWS!";
    public float winScore = 200f;
    public float scorePerSecond = 10f;
    [Tooltip("Orbs for clearing the level (doubled the first time).")]
    public int reward = 5;

    [Header("Thrower pace (seconds between throws)")]
    public float throwIntervalStart = 2.6f;
    public float throwIntervalMin = 1.4f;

    [Header("Projectile unlocks")]
    public float purpleAt = -1f;
    public float redAt = -1f;
    public float blueAt = -1f;
    public float bouncerAt = -1f;
    public float explosiveAt = -1f;
    public float curverAt = -1f;
    public float homingAt = -1f;

    [Header("Arena unlocks")]
    public float turretsAt = -1f;
    public float barrierAt = -1f;
    public float extraThrowersFrom = -1f;
    public float extraThrowersUntil = -1f;

    [Header("World hazards")]
    public float carsAt = -1f;
    public float bombsAt = -1f;
    public float lasersAt = -1f;
    public float windAt = -1f;
    [Tooltip("Seconds between hazard events once one is unlocked.")]
    public float hazardEvery = 8f;

    [Header("Boss (you survive it, it leaves at the win score)")]
    public GameObject bossPrefab;
    public string bossName = "";
    public float bossAt = -1f;
    public float bossEnragedAt = -1f;
}
