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

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Shows the prompt immediately and freezes Carrot until it's dismissed
     * ~ Wires the Got It button found under the panel
     */
    private void Start()
    {
        panel.SetActive(true);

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
