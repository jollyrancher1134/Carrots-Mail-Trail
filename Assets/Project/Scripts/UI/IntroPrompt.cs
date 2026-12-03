using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class IntroPrompt : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // The panel shown the moment the shift loads (before Carrot has even reached the post office)
    [SerializeField] private GameObject panel;
    // Carrot's movement script, disabled while the prompt is up so he can't wander off mid-read
    [SerializeField] private PlayerMovement playerMovement;
    // The message on the panel, so a bonus patience note can be added under it (auto-found as the panel's Title if left empty)
    [SerializeField] private TMP_Text messageText;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Shows the prompt immediately and freezes Carrot until it's dismissed
     * ~ Wires the Got It button found under the panel
     * ~ Adds a note when a good grade last shift earned the customers bonus patience
     */
    private void Start()
    {
        panel.SetActive(true);

        // Finds the message text if it wasn't dragged in through the inspector
        if (messageText == null)
        {
            Transform title = panel.transform.Find("Title");

            // Found it: grab its text
            if (title != null)
            {
                messageText = title.GetComponent<TMP_Text>();
            }
        }

        // A B or better last shift: lets the player know their good work carried over
        if (messageText != null && ShiftProgress.BonusPatience > 0f)
        {
            messageText.text += "\nGreat grade last shift! Customers wait " + ShiftProgress.BonusPatience + "s longer.";
            // The longer message grows upward from the bottom of its box, so it never runs under the Got It button
            messageText.verticalAlignment = VerticalAlignmentOptions.Bottom;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        Transform gotItButton = panel.transform.Find("GotItButton");
        if (gotItButton != null)
        {
            gotItButton.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(Dismiss);
        }
    }

    /* Public Dismiss Method:
     * ~ Called by the Got It button
     * ~ Hides the prompt and lets Carrot move
     * ~ Clears the highlight off Got It, so the hidden button doesn't keep the gamepad's focus
     */
    public void Dismiss()
    {
        panel.SetActive(false);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }
    }
}
