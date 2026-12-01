using TMPro;
using UnityEngine;

public class HouseNameplate : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    [Header("Placement")]
    // Where the nameplate sits, measured from this delivery zone (just beside the door)
    [SerializeField] private Vector2 nameplateOffset = new Vector2(0f, 0.35f);

    [Header("Look")]
    [SerializeField] private float fontSize = 3.2f;
    [SerializeField] private Color textColor = new Color(1f, 0.95f, 0.85f, 1f);
    [SerializeField] private Color outlineColor = new Color(0.23f, 0.13f, 0.15f, 1f);
    // Draws the nameplate above the houses and props, but below the mood bubble and prompts
    [SerializeField] private int sortingOrder = 90;

    [Header("Float")]
    // How far the nameplate drifts up and down, in world units
    [SerializeField] private float bobAmount = 0.08f;
    // How fast the nameplate bobs
    [SerializeField] private float bobSpeed = 1.5f;

    /* Declare private fields:
     * Fields can only be accessed within the script, cannot be seen outside
    */
    // The OrderManager in the scene, used to look up this house's customer name
    private OrderManager orderManager;
    // The ShiftManager in the scene, used to hide the nameplate once the shift is over
    private ShiftManager shiftManager;
    // This door's delivery zone, read for the house name and current order
    private DeliveryZone zone;
    // The nameplate text built in Start
    private TextMeshPro nameplateText;
    // Where the nameplate rests before the bob is applied
    private Vector3 restPosition;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Finds the managers and builds the nameplate (hidden until the shift starts)
     */
    private void Start()
    {
        orderManager = FindFirstObjectByType<OrderManager>();
        shiftManager = FindFirstObjectByType<ShiftManager>();
        zone = GetComponent<DeliveryZone>();

        BuildNameplate();
    }

    /* Void BuildNameplate Method:
     * ~ Makes the nameplate text in code, instead of as a child of the zone
     * ~ Delivery zones are scaled up to make their triggers bigger, so a child text would come out stretched
     */
    private void BuildNameplate()
    {
        GameObject nameplateObject = new GameObject(name + "_Nameplate");
        restPosition = transform.position + (Vector3)nameplateOffset;
        nameplateObject.transform.position = restPosition;

        nameplateText = nameplateObject.AddComponent<TextMeshPro>();
        nameplateText.fontSize = fontSize;
        nameplateText.color = textColor;
        nameplateText.alignment = TextAlignmentOptions.Center;
        nameplateText.textWrappingMode = TextWrappingModes.NoWrap;
        nameplateText.fontStyle = FontStyles.Bold;
        nameplateText.outlineWidth = 0.25f;
        nameplateText.outlineColor = outlineColor;
        nameplateText.sortingOrder = sortingOrder;
        nameplateText.rectTransform.sizeDelta = new Vector2(6f, 1f);

        nameplateObject.SetActive(false);
    }

    /* Void Update Method:
     * ~ Runs every frame
     * ~ Shows this house's customer name while they still have an undelivered order, so Carrot can
     *   cross-reference the manifest against the street without opening the phone
     */
    private void Update()
    {
        if (nameplateText == null || orderManager == null || zone == null)
        {
            return;
        }

        if (shiftManager != null && (!shiftManager.IsShiftStarted || shiftManager.IsShiftOver))
        {
            nameplateText.gameObject.SetActive(false);
            return;
        }

        // GetOrderForHouse hands back null once the order is delivered or the customer is Gone
        Order order = orderManager.GetOrderForHouse(zone.HouseName);

        if (order == null)
        {
            nameplateText.gameObject.SetActive(false);
            return;
        }

        if (!nameplateText.gameObject.activeSelf)
        {
            nameplateText.gameObject.SetActive(true);
        }

        nameplateText.text = order.customerName;

        // A slow, gentle float so the nameplate doesn't sit dead still
        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        nameplateText.transform.position = restPosition + new Vector3(0f, bob, 0f);
    }

    /* Void OnDestroy Method:
     * ~ Runs when the scene unloads
     * ~ Cleans up the nameplate, since it isn't a child of this object
     */
    private void OnDestroy()
    {
        if (nameplateText != null)
        {
            Destroy(nameplateText.gameObject);
        }
    }
}
