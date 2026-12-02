using TMPro;
using UnityEngine;

public class PostOfficeSign : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     * ~ Same look as the door nameplates, but always on so the post office is easy to spot
     */
    [Header("Sign")]
    // The words on the sign
    [SerializeField] private string signText = "Post Office";
    // Where the sign sits, measured from the post office's pivot (the bottom middle of the building), so (-2, 2.6) is right above the door
    [SerializeField] private Vector2 signOffset = new Vector2(-2f, 2.6f);

    [Header("Look")]
    [SerializeField] private float fontSize = 5f;
    [SerializeField] private Color textColor = new Color(1f, 0.95f, 0.85f, 1f);
    [SerializeField] private Color outlineColor = new Color(0.23f, 0.13f, 0.15f, 1f);
    // How thick the dark outline is (thicker makes the sign stand out against the roof)
    [SerializeField] private float outlineWidth = 0.4f;
    // Draws the sign above the houses and props, same layer as the nameplates
    [SerializeField] private int sortingOrder = 90;

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // The sign text built in Start
    private TextMeshPro sign;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Builds the sign text in code (same way as the nameplates), so it can be moved with Sign Offset
     */
    private void Start()
    {
        GameObject signObject = new GameObject(name + "_Sign");
        signObject.transform.position = transform.position + (Vector3)signOffset;

        sign = signObject.AddComponent<TextMeshPro>();
        sign.text = signText;
        sign.fontSize = fontSize;
        sign.color = textColor;
        sign.alignment = TextAlignmentOptions.Center;
        sign.textWrappingMode = TextWrappingModes.NoWrap;
        sign.fontStyle = FontStyles.Bold;
        sign.outlineWidth = outlineWidth;
        sign.outlineColor = outlineColor;
        sign.sortingOrder = sortingOrder;
        sign.rectTransform.sizeDelta = new Vector2(8f, 1.5f);
    }

    /* Void OnDestroy Method:
     * ~ Runs when the scene unloads
     * ~ Cleans up the sign, since it isn't a child of this object
     */
    private void OnDestroy()
    {
        if (sign != null)
        {
            Destroy(sign.gameObject);
        }
    }

    /* Void OnDrawGizmosSelected Method:
     * ~ Select the post office in the Scene view to see a yellow box where the sign will go
     */
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + (Vector3)signOffset, new Vector3(3.5f, 0.9f, 0f));
    }
}
