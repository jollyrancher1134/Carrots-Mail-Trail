using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class TitleMenu : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // The gameplay scene to load when a shift is picked (must be added to Build Settings)
    [SerializeField] private string gameplaySceneName = "Village";
    // The New Game button, wired to PlayGame (always starts Shift 1)
    [SerializeField] private Button playButton;
    // Picks up from the furthest shift reached (hidden until Shift 2 has been reached)
    [SerializeField] private Button continueButton;
    // Opens the shift select, where only the shifts reached so far can be picked
    [SerializeField] private Button shiftSelectButton;
    // The Quit button, wired to QuitGame
    [SerializeField] private Button quitButton;
    // Opens the settings menu, if one is set up in this scene
    [SerializeField] private SettingsMenu settingsMenu;
    [SerializeField] private Button settingsButton;

    [Header("Shift Select")]
    // A locked shift's button is greyed out with this color
    [SerializeField] private Color lockedColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Credits")]
    // The words on the credits page (can be changed here in the inspector)
    // The <color=#...> tags color the words between them: each team member in their team color, each kind of credit its own color
    [TextArea(8, 20)]
    [SerializeField] private string creditsWords =
        "Made by Team Snail Mail\n" +
        "<color=#D9A6FF>Mary Clara Simoglou</color>, Project Lead\n" +
        "<color=#8CC8FF>Riley Brown</color>, Front End Lead\n" +
        "<color=#B6FF9C>Richard Moore</color>, Back End Lead\n" +
        "<color=#FFE066>Kenny Prosper</color>, QA Lead\n\n" +
        "<color=#FFB088>Art</color>\n" +
        "Little Dreamyland asset pack by Starmixu and utaskuas (itch.io)\n\n" +
        "<color=#9FF0E4>UI</color>\n" +
        "UI art, speech bubbles, phone icon and report card drawn by <color=#D9A6FF>Mary Clara Simoglou</color>\n" +
        "\"Rainy Hearts\" font by Camellina (dafont.com)\n\n" +
        "<color=#FF9ECF>Audio</color>\n" +
        "Music: \"Bossa Lounge Sunny Cafe\" by alexmorgan\n" +
        "Sound effects: soundshelfstudio, freesound_community, FreeEverythingxx,\n" +
        "justsomesounds, u_8g40a9z0la, u_lao9czi52e\n" +
        "All audio from Pixabay under the Pixabay Content License\n\n" +
        "Made for CGDD 4003, Kennesaw State University, Fall 2026";
    // Where the Credits button sits in from the top right corner, and how big it is next to the main buttons
    [SerializeField] private Vector2 creditsCornerOffset = new Vector2(-30f, -30f);
    [SerializeField] private float creditsButtonScale = 0.75f;

    [Header("Pages")]
    // The see through tint behind the shift select and credits pages, so their words stay readable over the scenery
    [SerializeField] private Color pageTint = new Color(0f, 0f, 0f, 0.45f);

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // The shift select panel and its buttons, made in code from copies of the title's own buttons
    private GameObject shiftSelectPanel;
    private Button shift1Button;
    private Button shift2Button;
    private Button shift3Button;
    private Button shiftBackButton;
    // True when Continue should show (a later shift has been reached), so it comes back after the shift select closes
    private bool continueAvailable;
    // The Credits button in the corner, and the credits page with its Back button, made in code like the shift select
    private Button creditsButton;
    private GameObject creditsPanel;
    private Button creditsBackButton;
    // The game's title text, hidden while the credits page is open so the credits have room
    private Transform titleText;

    /* Void Awake Method:
     * ~ Runs once when the title scene loads
     * ~ Wires the buttons here instead of through the inspector's persistent calls,
     *   so re-wiring a button later is just dragging a different reference, nothing to re-click
     * ~ Shows Continue only once there's a later shift to continue to, and builds the shift select and credits
     */
    private void Awake()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(PlayGame);
        }
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(ContinueGame);
        }
        if (shiftSelectButton != null)
        {
            shiftSelectButton.onClick.AddListener(OpenShiftSelect);
        }
        if (quitButton != null)
        {
            quitButton.onClick.AddListener(QuitGame);
        }
        if (settingsButton != null && settingsMenu != null)
        {
            settingsButton.onClick.AddListener(settingsMenu.Open);
        }

        SetUpContinue();
        BuildShiftSelect();
        BuildCredits();
    }

    /* Void SetUpContinue Method:
     * ~ Continue only shows once Shift 2 or 3 has been reached, and says which shift it picks up from
     * ~ When it shows, Start makes it the highlighted button for gamepad players
     */
    private void SetUpContinue()
    {
        if (continueButton == null)
        {
            return;
        }

        int highest = ShiftProgress.HighestShiftReached;

        // Nothing past Shift 1 yet: New Game is the only way in
        if (highest <= 1)
        {
            continueAvailable = false;
            continueButton.gameObject.SetActive(false);
        }
        // A later shift was reached: Continue picks up from there
        else
        {
            continueAvailable = true;
            continueButton.gameObject.SetActive(true);
            SetLabel(continueButton, "Continue (Shift " + highest + ")");
        }
    }

    /* Void Start Method:
     * ~ Runs once before the first frame, after the EventSystem is ready
     * ~ Highlights Continue for gamepad players when it's showing (otherwise New Game stays highlighted)
     */
    private void Start()
    {
        if (continueButton != null && continueButton.gameObject.activeSelf)
        {
            SelectButton(continueButton);
        }
    }

    /* Public PlayGame Method:
     * ~ Called by New Game
     * ~ Wipes the saved progress (Continue and unlocked shifts), then loads the gameplay scene, starting Shift 1
     */
    public void PlayGame()
    {
        ShiftProgress.ResetProgress();
        PlayShift(1);
    }

    /* Public ContinueGame Method:
     * ~ Called by Continue
     * ~ Starts the furthest shift reached
     */
    public void ContinueGame()
    {
        PlayShift(ShiftProgress.HighestShiftReached);
    }

    /* Public PlayShift Methods:
     * ~ One for each shift select button, each one starts its shift
     */
    public void PlayShift1()
    {
        PlayShift(1);
    }

    public void PlayShift2()
    {
        PlayShift(2);
    }

    public void PlayShift3()
    {
        PlayShift(3);
    }

    /* Public PlayShift Method:
     * ~ Remembers which shift was picked, then loads the gameplay scene
     */
    public void PlayShift(int shiftNumber)
    {
        // A new run from the title: clears last run's report card history and bonus patience
        ShiftProgress.ResetRun();
        ShiftProgress.CurrentShift = shiftNumber;
        SceneManager.LoadScene(gameplaySceneName);
    }

    /* Void BuildShiftSelect Method:
     * ~ Makes the shift select panel in code: a dark backdrop with a title, a button for each shift and a Back button
     * ~ The buttons are copies of the title's own buttons, so they look the same
     */
    private void BuildShiftSelect()
    {
        if (playButton == null || quitButton == null)
        {
            return;
        }

        // The canvas itself (the title's buttons sit inside a row now, so their parent is the row, not the canvas)
        Transform canvas = playButton.GetComponentInParent<Canvas>().transform;

        // A see through tint that fills the screen (the title's own buttons are hidden while it's open, so nothing shows through)
        shiftSelectPanel = new GameObject("ShiftSelectPanel", typeof(RectTransform), typeof(Image));
        RectTransform panelRect = shiftSelectPanel.GetComponent<RectTransform>();
        panelRect.SetParent(canvas, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        shiftSelectPanel.GetComponent<Image>().color = pageTint;

        // The heading, a copy of the game's title text, smaller
        Transform titleText = canvas.Find("TitleText");
        if (titleText != null)
        {
            RectTransform heading = Instantiate(titleText.gameObject, panelRect).GetComponent<RectTransform>();
            heading.name = "ShiftSelectTitle";
            // Under the game's title, so the two don't overlap
            heading.anchorMin = new Vector2(0.5f, 0.6f);
            heading.anchorMax = new Vector2(0.5f, 0.6f);
            heading.anchoredPosition = Vector2.zero;
            TMP_Text headingText = heading.GetComponent<TMP_Text>();
            headingText.text = "Choose a Shift";
            headingText.fontSize = headingText.fontSize * 0.6f;
        }

        shift1Button = MakeShiftButton(playButton, panelRect, "Shift1Button", 0.48f);
        shift2Button = MakeShiftButton(playButton, panelRect, "Shift2Button", 0.38f);
        shift3Button = MakeShiftButton(playButton, panelRect, "Shift3Button", 0.28f);
        shiftBackButton = MakeShiftButton(quitButton, panelRect, "ShiftBackButton", 0.15f);

        shift1Button.onClick.AddListener(PlayShift1);
        shift2Button.onClick.AddListener(PlayShift2);
        shift3Button.onClick.AddListener(PlayShift3);
        shiftBackButton.onClick.AddListener(CloseShiftSelect);

        SetLabel(shift1Button, "Shift 1");
        SetLabel(shiftBackButton, "Back");
        LockIfNotReached(shift2Button, 2);
        LockIfNotReached(shift3Button, 3);

        shiftSelectPanel.SetActive(false);
    }

    /* Button MakeShiftButton Method:
     * ~ Copies one of the title's buttons into the shift select panel at a height on the screen (0 = bottom, 1 = top)
     */
    private Button MakeShiftButton(Button template, RectTransform panelRect, string buttonName, float height)
    {
        Button copy = Instantiate(template.gameObject, panelRect).GetComponent<Button>();
        copy.name = buttonName;

        // Clears any click the copied button came with, so it only does what it's told below
        copy.onClick = new Button.ButtonClickedEvent();

        RectTransform copyRect = copy.GetComponent<RectTransform>();
        copyRect.anchorMin = new Vector2(0.5f, height);
        copyRect.anchorMax = new Vector2(0.5f, height);
        copyRect.anchoredPosition = Vector2.zero;
        return copy;
    }

    /* Void LockIfNotReached Method:
     * ~ A shift that hasn't been reached yet is greyed out, can't be pressed, and says Locked
     */
    private void LockIfNotReached(Button button, int shiftNumber)
    {
        // Reached: it can be picked
        if (shiftNumber <= ShiftProgress.HighestShiftReached)
        {
            SetLabel(button, "Shift " + shiftNumber);
        }
        // Not reached yet: locked
        else
        {
            SetLabel(button, "Shift " + shiftNumber + " (Locked)");
            button.interactable = false;
            button.GetComponent<Image>().color = lockedColor;
        }
    }

    /* Void BuildCredits Method:
     * ~ Makes the Credits button in the top right corner, a smaller copy of the Quit button
     * ~ Makes the credits page in code: a clear backdrop with a heading, the credits words and a Back button
     * ~ Points the gamepad from Quit up to Credits and back down again, since Credits sits up in the corner
     */
    private void BuildCredits()
    {
        if (quitButton == null)
        {
            return;
        }

        // The canvas itself (the title's buttons sit inside a row now, so their parent is the row, not the canvas)
        Transform canvas = quitButton.GetComponentInParent<Canvas>().transform;
        titleText = canvas.Find("TitleText");

        // The Credits button, tucked in the top right corner
        creditsButton = Instantiate(quitButton.gameObject, canvas).GetComponent<Button>();
        creditsButton.name = "CreditsButton";
        creditsButton.onClick = new Button.ButtonClickedEvent();
        creditsButton.onClick.AddListener(OpenCredits);
        RectTransform creditsRect = creditsButton.GetComponent<RectTransform>();
        creditsRect.anchorMin = new Vector2(1f, 1f);
        creditsRect.anchorMax = new Vector2(1f, 1f);
        creditsRect.pivot = new Vector2(1f, 1f);
        creditsRect.anchoredPosition = creditsCornerOffset;
        creditsRect.localScale = Vector3.one * creditsButtonScale;
        SetLabel(creditsButton, "Credits");

        // Gamepad: up (or right) from Quit goes to Credits, down (or left) from Credits goes back to Quit
        Navigation quitNavigation = quitButton.navigation;
        quitNavigation.mode = Navigation.Mode.Explicit;
        quitNavigation.selectOnLeft = settingsButton;
        quitNavigation.selectOnUp = creditsButton;
        quitNavigation.selectOnRight = creditsButton;
        quitButton.navigation = quitNavigation;

        Navigation creditsNavigation = creditsButton.navigation;
        creditsNavigation.mode = Navigation.Mode.Explicit;
        creditsNavigation.selectOnDown = quitButton;
        creditsNavigation.selectOnLeft = quitButton;
        creditsButton.navigation = creditsNavigation;

        // A see through tint that fills the screen (the title and its buttons are hidden while it's open)
        creditsPanel = new GameObject("CreditsPanel", typeof(RectTransform), typeof(Image));
        RectTransform panelRect = creditsPanel.GetComponent<RectTransform>();
        panelRect.SetParent(canvas, false);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        creditsPanel.GetComponent<Image>().color = pageTint;

        if (titleText != null)
        {
            // The heading, a copy of the game's title text near the top
            RectTransform heading = Instantiate(titleText.gameObject, panelRect).GetComponent<RectTransform>();
            heading.name = "CreditsTitle";
            heading.anchorMin = new Vector2(0.5f, 0.88f);
            heading.anchorMax = new Vector2(0.5f, 0.88f);
            heading.anchoredPosition = Vector2.zero;
            TMP_Text headingText = heading.GetComponent<TMP_Text>();
            headingText.text = "Credits";
            headingText.fontSize = headingText.fontSize * 0.6f;

            // The credits words, another copy of the title text, smaller and filling the middle of the screen
            RectTransform body = Instantiate(titleText.gameObject, panelRect).GetComponent<RectTransform>();
            body.name = "CreditsText";
            body.anchorMin = new Vector2(0.12f, 0.2f);
            body.anchorMax = new Vector2(0.88f, 0.8f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            TMP_Text bodyText = body.GetComponent<TMP_Text>();
            bodyText.text = creditsWords;
            bodyText.fontSizeMax = 32f;
            bodyText.fontSizeMin = 16f;
            bodyText.enableAutoSizing = true;
            bodyText.verticalAlignment = VerticalAlignmentOptions.Middle;
        }

        // The Back button, a copy of the Quit button near the bottom
        creditsBackButton = MakeShiftButton(quitButton, panelRect, "CreditsBackButton", 0.1f);
        creditsBackButton.onClick.AddListener(CloseCredits);
        SetLabel(creditsBackButton, "Back");

        creditsPanel.SetActive(false);
    }

    /* Public OpenCredits Method:
     * ~ Called by the Credits button
     * ~ Hides the title and its buttons, shows the credits page and highlights Back for gamepad players
     */
    public void OpenCredits()
    {
        if (creditsPanel == null)
        {
            return;
        }

        SetMainButtonsVisible(false);
        // The game's title moves out of the way so the credits have the whole screen
        if (titleText != null)
        {
            titleText.gameObject.SetActive(false);
        }
        creditsPanel.SetActive(true);
        SelectButton(creditsBackButton);
    }

    /* Public CloseCredits Method:
     * ~ Called by the Back button on the credits page
     * ~ Hides the page, brings the title and its buttons back, and puts the highlight back on Credits
     */
    public void CloseCredits()
    {
        creditsPanel.SetActive(false);
        // The game's title comes back
        if (titleText != null)
        {
            titleText.gameObject.SetActive(true);
        }
        SetMainButtonsVisible(true);
        SelectButton(creditsButton);
    }

    /* Public OpenShiftSelect Method:
     * ~ Called by the Shift Select button
     * ~ Hides the title's own buttons, shows the panel and highlights Shift 1 for gamepad players
     */
    public void OpenShiftSelect()
    {
        if (shiftSelectPanel == null)
        {
            return;
        }

        SetMainButtonsVisible(false);
        shiftSelectPanel.SetActive(true);
        SelectButton(shift1Button);
    }

    /* Public CloseShiftSelect Method:
     * ~ Called by the Back button
     * ~ Hides the panel, brings the title's own buttons back, and puts the highlight back on Shift Select
     */
    public void CloseShiftSelect()
    {
        shiftSelectPanel.SetActive(false);
        SetMainButtonsVisible(true);
        SelectButton(shiftSelectButton);
    }

    /* Void SetMainButtonsVisible Method:
     * ~ Shows or hides the title's own buttons, so they don't sit behind the shift select or the credits
     * ~ Continue only comes back if it was showing before
     */
    private void SetMainButtonsVisible(bool visible)
    {
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(visible && continueAvailable);
        }
        if (playButton != null)
        {
            playButton.gameObject.SetActive(visible);
        }
        if (shiftSelectButton != null)
        {
            shiftSelectButton.gameObject.SetActive(visible);
        }
        if (settingsButton != null)
        {
            settingsButton.gameObject.SetActive(visible);
        }
        if (quitButton != null)
        {
            quitButton.gameObject.SetActive(visible);
        }
        if (creditsButton != null)
        {
            creditsButton.gameObject.SetActive(visible);
        }
    }

    /* Void SetLabel Method:
     * ~ Changes the words on a button (its label is the text inside it)
     * ~ Long words (like "Continue (Shift 3)") shrink to fit the button, short ones stay their normal size
     */
    private void SetLabel(Button button, string words)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            return;
        }

        // First time this label is changed: lets it shrink down to half its normal size, but never grow past it
        if (!label.enableAutoSizing)
        {
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.5f;
            label.enableAutoSizing = true;
        }

        label.text = words;
    }

    /* Void SelectButton Method:
     * ~ Highlights a button so a gamepad can press it straight away
     */
    private void SelectButton(Button button)
    {
        if (EventSystem.current == null || button == null)
        {
            return;
        }

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    /* Public QuitGame Method:
     * ~ Closes the app in a built game, or stops play mode when testing inside the Unity editor
     */
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
