using UnityEngine;

// Shows the model that matches the current world and hides the others. Put the world versions
// of a model under one object (thrower, turret, barrier, hazard) and list them here in world
// order: City, Desert, Sky Base, Lava Core. An empty slot shows nothing in that world.
public class WorldModels : MonoBehaviour
{
    public GameObject[] models;

    // Set by GameManager when the level loads, so hazards spawned later pick the right look.
    public static int CurrentWorld;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        CurrentWorld = 0;
    }

    void Awake()
    {
        Show(CurrentWorld);
    }

    public void Show(int world)
    {
        for (int i = 0; i < models.Length; i++)
        {
            if (models[i] != null)
                models[i].SetActive(i == world);
        }
    }

    // Called by GameManager after a level picks its world, for the objects already in the scene.
    public static void ShowAll(int world)
    {
        CurrentWorld = world;

        foreach (WorldModels w in FindObjectsByType<WorldModels>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            w.Show(world);
    }
}
