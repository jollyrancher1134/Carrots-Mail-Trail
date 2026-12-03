using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class GameOverPanel : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // The panel to show once the shift ends (final score + Restart button)
    [SerializeField] private GameObject panel;
    // Displays the final score
    [SerializeField] private TMP_Text finalScoreText;
    // Displays the player's final letter grade
    [SerializeField] private TMP_Text letterGradeText;
    // Carrot's movement script, disabled while game end so input can't sneak through
    [SerializeField] private PlayerMovement playerMovement;
    // The order/delivery count source, for the deliveries made/missed breakdown
    [SerializeField] private OrderManager orderManager;
    // The ShiftManager, for the Restart button
    [SerializeField] private ShiftManager shiftManager;
    // The hand drawn report card shown at the end of the shift (faces, grade stamp and score)
    [SerializeField] private ReportCard reportCard;
    // Shown instead of/alongside Restart after a win, while shifts are still left to play
    private Button nextShiftButton;

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // The Restart button, highlighted when the panel shows so a gamepad can press it
    private Button restartButtonFound;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Makes sure the panel starts hidden until the shift actually ends
     * ~ Wires the Restart and Quit buttons found under the panel
     */
    private void Start()
    {
        panel.SetActive(false);

        if (orderManager == null)
        {
            orderManager = FindFirstObjectByType<OrderManager>();
        }
        if (shiftManager == null)
        {
            shiftManager = FindFirstObjectByType<ShiftManager>();
        }

        if (shiftManager != null)
        {
            Transform restartButton = panel.transform.Find("RestartButton");
            if (restartButton != null)
            {
                restartButtonFound = restartButton.GetComponent<Button>();
                restartButtonFound.onClick.AddListener(shiftManager.RestartShift);
            }

            Transform quitButton = panel.transform.Find("QuitGameButton");
            if (quitButton != null)
            {
                quitButton.GetComponent<Button>().onClick.AddListener(shiftManager.QuitGame);
            }
        }

        Transform nextShiftButtonTransform = panel.transform.Find("NextShiftButton");
        if (nextShiftButtonTransform != null)
        {
            nextShiftButton = nextShiftButtonTransform.GetComponent<Button>();
            nextShiftButton.onClick.AddListener(NextShift);
            nextShiftButton.gameObject.SetActive(false);
        }
    }

    /* Public NextShift Method:
     * ~ Called by the Next Shift button, only shown after a win with shifts still left
     * ~ Carries the grade into the next shift: a B or better earns every customer bonus patience
     * ~ Advances ShiftProgress then reloads the scene the same way Restart does
     */
    public void NextShift()
    {
        float finishedScore = ShiftProgress.ShiftScores[ShiftProgress.CurrentShift - 1];

        // B or better: next shift's customers wait a little longer
        if (ShiftProgress.EarnsBonus(finishedScore))
        {
            ShiftProgress.BonusPatience = ShiftProgress.BonusPatienceSeconds;
        }
        // C or below: no bonus
        else
        {
            ShiftProgress.BonusPatience = 0f;
        }

        if (ShiftProgress.CurrentShift < ShiftProgress.MaxShift)
        {
            ShiftProgress.CurrentShift++;
            // Saves the new shift as reached, so Continue and the shift select remember it
            ShiftProgress.UnlockShift(ShiftProgress.CurrentShift);
        }

        if (shiftManager != null)
        {
            shiftManager.RestartShift();
        }
    }

    /* Public Show Method:
     * ~ Called by ShiftManager.EndShift()/Win() once the shift is over
     * ~ Displays the final score plus deliveries made/missed (with a win/lose framing),
     *   and shows the panel
     *   
     * ~ Added a letter grade system that calculates the player's grade
     *   based on their final score and displays it on the day grade
     *   review screen.
     */
    public void Show(int finalScore, bool won, float gradeScore)
    {
        // Convert normalized grade (0.00-1.00) to a score (0-1000)
        int displayScore = Mathf.RoundToInt(gradeScore * 1000f);

        string prefix = won ? "You Win! Final Score: " : "Shift Over! Final Score: ";
        string deliveries = "";

        if (orderManager != null)
        {
            int total = orderManager.GetOrders().Count;
            int made = orderManager.DeliveredCount;

            deliveries = "\nDeliveries: " + made + "/" + total +
                         " (missed " + (total - made) + ")";
        }

        // Display the calculated score instead of raw delivery points
        finalScoreText.text = prefix + displayScore + deliveries;

        // Display only the letter grade
        if (letterGradeText != null)
        {
            string letterGrade = ShiftGrading.GetLetterGrade(gradeScore);

            letterGradeText.text = "Day Grade: " + letterGrade;
        }

        panel.SetActive(true);
        playerMovement.enabled = false;

        // Saves this shift's score for the report card history and the next shift's bonus
        ShiftProgress.RecordScore(gradeScore);

        if (nextShiftButton != null)
        {
            nextShiftButton.gameObject.SetActive(won && ShiftProgress.CurrentShift < ShiftProgress.MaxShift);
        }

        // Highlights a button so a gamepad can use the report card (nothing is highlighted otherwise)
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);

            // Next Shift is showing: it's the one to go to
            if (nextShiftButton != null && nextShiftButton.gameObject.activeSelf)
            {
                EventSystem.current.SetSelectedGameObject(nextShiftButton.gameObject);
            }
            // Otherwise Restart
            else if (restartButtonFound != null)
            {
                EventSystem.current.SetSelectedGameObject(restartButtonFound.gameObject);
            }
        }

        // Fills in the report card with each customer's face, the stamped grade, and the score
        if (reportCard != null)
        {
            reportCard.Show(orderManager, ShiftGrading.GetLetterGrade(gradeScore), displayScore);
        }
    }

    /* Calculate Grade Method (no longer used):
     * ~ Determines the player's letter grade based on their final score.
     * ~ The higher the score the better the grade.
     * ~ Returns a letter grade from A to F.
     
    private string CalculateGrade(int finalScore)
    {
        if (finalScore >= 50)
            return "A";
        else if (finalScore >= 40)
            return "B";
        else if (finalScore >= 30)
            return "C";
        else if (finalScore >= 20)
            return "D";
        else
            return "F";
    }
   */
}
