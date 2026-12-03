using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // The panel with the sliders/toggle, hidden until Open() is called
    [SerializeField] private GameObject panel;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Toggle cameraMotionToggle;
    [SerializeField] private Button closeButton;

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // Whatever was highlighted before the panel opened (like the Settings button), handed back on Close
    private GameObject selectedBeforeOpen;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Loads the saved settings into the controls and wires them up, hides the panel
     */
    private void Start()
    {
        musicSlider.value = GameSettings.MusicVolume;
        sfxSlider.value = GameSettings.SfxVolume;
        cameraMotionToggle.isOn = GameSettings.CameraMotionEnabled;

        musicSlider.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
        sfxSlider.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);
        cameraMotionToggle.onValueChanged.AddListener(v => GameSettings.CameraMotionEnabled = v);

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }

        panel.SetActive(false);
    }

    /* Public Open/Close Methods:
     * ~ Shows or hides the settings panel, called by whatever button opened it (Title, Pause, etc.)
     * ~ Open highlights the music slider so a gamepad can use the panel, Close hands the highlight back
     */
    public void Open()
    {
        panel.SetActive(true);

        // Highlights the music slider (nothing is highlighted otherwise, so a gamepad couldn't move)
        if (EventSystem.current != null)
        {
            selectedBeforeOpen = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
        }
    }

    public void Close()
    {
        panel.SetActive(false);

        // Hands the highlight back to whatever had it before (the Settings button)
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(selectedBeforeOpen);
            selectedBeforeOpen = null;
        }
    }
}
