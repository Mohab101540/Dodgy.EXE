using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Every screen outside the arena: start menu, controls, shop, pause, game over / win.
// Lives on the "Menus" canvas in the main scene. Every button calls these public methods
// from its OnClick() list in the Inspector.
// Restart reloads straight into a run, Main Menu reloads to the menu.
public class MenuManager : MonoBehaviour
{
    [System.Serializable]
    public class ShopColour
    {
        public string id;
        public string displayName;
        public int price;
        public Color color;
        [Tooltip("Skins only: the model under the player that replaces the default one. Empty = a suit colour.")]
        public GameObject model;
        [Tooltip("Skins only: picture shown on the shop card.")]
        public Sprite preview;
    }

    enum State { MainMenu, Playing, Paused, Ended }

    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject controlsPanel;
    public GameObject shopPanel;
    public GameObject pausePanel;
    public GameObject endPanel;
    public GameObject levelSelectPanel;
    public Button pauseButton;

    [Header("Levels")]
    [Tooltip("Holds one button per level, in play order.")]
    public RectTransform levelGrid;
    public GameObject nextLevelButton; // On the end screen

    [Header("Main Menu")]
    public TextMeshProUGUI menuOrbsText;

    [Header("Game Over / Win")]
    public TextMeshProUGUI resultText;
    public TextMeshProUGUI finalScoreText;
    public TextMeshProUGUI orbsEarnedText;

    [Header("Shop")]
    public TextMeshProUGUI shopOrbsText;
    public RectTransform colourGrid;
    public RectTransform skinGrid;
    public ShopCard cardPrefab; // Assets/prefabs/ShopCard
    [Tooltip("Colours and skins for sale. The first is the default: free, and leaves the model's own colours untouched.")]
    public ShopColour[] colours;
    [Tooltip("Material on the player model that the shop colour replaces.")]
    public string suitMaterialName = "Player_Suit";
    [Tooltip("The player's normal model, hidden while a skin is equipped.")]
    public GameObject defaultModel;

    // Survives the scene reload so Restart skips the start menu.
    static bool skipMenuOnLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // Domain reload is off in the editor, so statics must be cleared for each Play.
        skipMenuOnLoad = false;
    }

    private State state;
    private GameManager gameManager;
    private PlayerMovement player;

    // Called by GameManager.Start once the scene is set up.
    public void OnSceneStarted(GameManager manager)
    {
        gameManager = manager;
        player = FindFirstObjectByType<PlayerMovement>();

        if (skipMenuOnLoad || manager.DirectMap)
        {
            skipMenuOnLoad = false;
            StartRun();
        }
        else
        {
            ShowMainMenu();
        }
    }

    void Update()
    {
        // Esc on PC, the Back button on Android.
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (state == State.Playing)
            Pause();
        else if (state == State.Paused)
            Resume();
        else if (state == State.MainMenu && !mainMenuPanel.activeSelf)
            ShowMainMenu();
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused)
            return;

        ShopData.Save();

        // Switching away from the app on a phone pauses the run.
        if (state == State.Playing)
            Pause();
    }

    // =============================================
    // SCREENS
    // =============================================

    void ShowOnly(GameObject panel)
    {
        mainMenuPanel.SetActive(panel == mainMenuPanel);
        controlsPanel.SetActive(panel == controlsPanel);
        shopPanel.SetActive(panel == shopPanel);
        pausePanel.SetActive(panel == pausePanel);
        endPanel.SetActive(panel == endPanel);
        levelSelectPanel.SetActive(panel == levelSelectPanel);

        // Touch buttons only on an Android build, and only while a run is being played.
        // Every screen change comes through here, so nothing else can turn them back on.
        bool showTouchButtons = PlatformControls.ShowMobileControls && state == State.Playing;

        if (pauseButton != null)
            pauseButton.gameObject.SetActive(showTouchButtons);

        if (player != null && player.jumpButton != null)
            player.jumpButton.gameObject.SetActive(showTouchButtons);
    }

    public void ShowMainMenu()
    {
        state = State.MainMenu;
        Freeze(true);
        menuOrbsText.text = "Orbs: " + ShopData.Orbs;
        ShowOnly(mainMenuPanel);
    }

    public void ShowControls()
    {
        ShowOnly(controlsPanel);
    }

    public void StartRun()
    {
        state = State.Playing;
        ApplyEquippedColour();
        Freeze(false);
        ShowOnly(null);
    }

    public void Pause()
    {
        if (state != State.Playing)
            return;

        state = State.Paused;
        Freeze(true);
        ShowOnly(pausePanel);
    }

    public void Resume()
    {
        if (state != State.Paused)
            return;

        state = State.Playing;
        Freeze(false);
        ShowOnly(null);
    }

    // Called by GameManager when the player dies or wins. GameManager freezes time itself.
    public void ShowEndScreen(bool won, int score, int orbsThisRun, int levelReward, bool hasNextLevel)
    {
        state = State.Ended;

        if (player != null)
            player.enabled = false;

        resultText.text = won ? "LEVEL COMPLETE!" : "GAME OVER";
        resultText.color = won ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.25f);
        finalScoreText.text = "Score: " + score + "     Best: " + GameManager.HighScore;
        orbsEarnedText.text = "Orbs collected: " + orbsThisRun
            + (levelReward > 0 ? "   +" + levelReward + " level reward" : "")
            + "   (total " + ShopData.Orbs + ")";

        if (nextLevelButton != null)
            nextLevelButton.SetActive(hasNextLevel);

        ShowOnly(endPanel);
    }

    public void Restart()
    {
        skipMenuOnLoad = true;
        gameManager.RestartGame();
    }

    public void NextLevel()
    {
        PlayLevel(Progress.CurrentLevel + 1);
    }

    // Level select buttons call this with their level number (0 = 1-1).
    public void PlayLevel(int index)
    {
        if (index >= Progress.Unlocked)
            return;

        skipMenuOnLoad = true;
        gameManager.LoadLevel(index);
    }

    public void ShowLevelSelect()
    {
        ShowOnly(levelSelectPanel);

        // Buttons are in play order; locked ones can't be pressed, cleared ones get a tick.
        Button[] buttons = levelGrid.GetComponentsInChildren<Button>(true);

        for (int i = 0; i < buttons.Length; i++)
        {
            bool open = i < Progress.Unlocked;
            buttons[i].interactable = open;

            TextMeshProUGUI label = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);
            string name = gameManager.levels != null && i < gameManager.levels.Length ? gameManager.levels[i].levelName : (i + 1).ToString();
            label.text = open ? name + (Progress.IsCleared(i) ? "  ✓" : "") : "LOCKED";
        }
    }

    public void MainMenu()
    {
        skipMenuOnLoad = false;
        gameManager.LoadMainMenu();
    }

    public void Quit()
    {
        ShopData.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Stops everything (time, physics, player input) while a menu is open.
    void Freeze(bool frozen)
    {
        Time.timeScale = frozen ? 0f : 1f;

        // Also stops a keyboard flip being queued while paused and firing on Resume.
        if (player != null)
            player.enabled = !frozen;
    }

    // =============================================
    // SHOP
    // =============================================

    public void OpenShop()
    {
        RefreshShop();
        ShowOnly(shopPanel);
    }

    ShopColour EquippedColour()
    {
        if (colours.Length == 0)
            return null;

        string id = ShopData.GetEquipped(colours[0].id);

        foreach (ShopColour colour in colours)
        {
            if (colour.id == id && ShopData.IsOwned(colour.id, colour.price))
                return colour;
        }

        return colours[0];
    }

    void RefreshShop()
    {
        shopOrbsText.text = "Orbs: " + ShopData.Orbs;
        ShopColour equippedColour = EquippedColour();

        // Hidden first so the grid lays out the new cards this frame, not next to the old ones.
        foreach (RectTransform grid in new[] { colourGrid, skinGrid })
        {
            foreach (Transform child in grid)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        for (int i = 0; i < colours.Length; i++)
            AddColourCard(i, colours[i] == equippedColour);
    }

    void AddColourCard(int index, bool equipped)
    {
        ShopColour colour = colours[index];
        // Every item is a skin now (Classic = the normal model), so they all share one grid.
        ShopCard card = Instantiate(cardPrefab, skinGrid);
        card.name = colour.displayName;
        card.menu = this;
        card.colourIndex = index;
        card.swatch.color = colour.color;

        if (colour.preview != null)
        {
            card.swatch.sprite = colour.preview;
            card.swatch.color = Color.white;
            card.swatch.preserveAspect = true;
        }
        card.nameText.text = colour.displayName;

        bool owned = ShopData.IsOwned(colour.id, colour.price);
        string label;
        Color buttonColour;

        if (equipped)
        {
            label = "EQUIPPED";
            buttonColour = new Color(0.2f, 0.6f, 0.3f);
        }
        else if (owned)
        {
            label = "EQUIP";
            buttonColour = new Color(0.15f, 0.4f, 0.9f);
        }
        else
        {
            label = "BUY  " + colour.price;
            buttonColour = ShopData.Orbs >= colour.price ? new Color(1f, 0.55f, 0.05f) : new Color(0.35f, 0.35f, 0.4f);
        }

        card.buttonLabel.text = label;
        card.button.image.color = buttonColour;
        card.button.interactable = !equipped;
    }

    // Called by ShopCard when its button is pressed.
    public void BuyOrEquip(int index)
    {
        ShopColour colour = colours[index];

        if (ShopData.IsOwned(colour.id, colour.price))
            ShopData.Equip(colour.id);
        else if (ShopData.TryBuy(colour.id, colour.price))
            ShopData.Equip(colour.id);

        RefreshShop();
    }

    // A skin swaps the whole model. A colour tints only the suit material so skin, visor and
    // shoes keep their colours.
    void ApplyEquippedColour()
    {
        ShopColour colour = EquippedColour();

        if (player == null || colour == null)
            return;

        foreach (ShopColour item in colours)
        {
            if (item.model != null)
                item.model.SetActive(item == colour);
        }

        if (defaultModel != null)
            defaultModel.SetActive(colour.model == null);

        if (colour.model != null)
            return;

        bool isDefault = colour == colours[0];
        MaterialPropertyBlock block = new MaterialPropertyBlock();

        foreach (Renderer renderer in player.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !materials[i].name.StartsWith(suitMaterialName))
                    continue;

                renderer.GetPropertyBlock(block, i);

                if (isDefault)
                {
                    block.Clear();
                }
                else
                {
                    block.SetColor("_BaseColor", colour.color);
                    block.SetColor("_Color", colour.color);
                }

                renderer.SetPropertyBlock(block, i);
            }
        }
    }
}
