using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PhoneMap : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     * ~ The map panel, map camera and pins are all made in code, so nothing needs to be laid out by hand in the scene
     */
    [Header("Scene References")]
    // The phone, flipped sideways into the map and back (auto-found if left empty)
    [SerializeField] private HandheldPackage handheld;
    // The MAP tab on the phone, wired to OpenMap
    [SerializeField] private Button mapTabButton;
    // The phone's red X button, copied for the map's back button so it looks the same
    [SerializeField] private Button closeButtonTemplate;
    // The playable area of the map, so the map camera can fit the whole village (the same MapBounds the camera uses)
    [SerializeField] private BoxCollider2D mapBounds;
    // Gives each house pin its customer's name and tells it if they're still waiting (auto-found if left empty)
    [SerializeField] private OrderManager orderManager;

    [Header("Panel")]
    // The landscape panel's size (the phone's 500 x 740 turned on its side, so the flip lines up)
    [SerializeField] private Vector2 panelSize = new Vector2(740f, 500f);
    // Where the phone's screen starts inside the panel (left, right, top, bottom)
    // ~ 30 is the inside of the dark screen edge (20 for the orange shell, 10 for the dark edge)
    // ~ The left is wider because that's where the phone's camera ends up once it's turned sideways
    [SerializeField] private Vector4 screenInset = new Vector4(80f, 30f, 30f, 30f);
    // Where the phone's orange header ends once it's turned sideways (the frame art's cream starts after this)
    [SerializeField] private float headerEnd = 245f;
    // The screen's cream (the same color as the phone's screen in the frame art)
    [SerializeField] private Color screenColor = new Color32(255, 220, 198, 255);
    // How tall the title bar at the top of the screen is
    [SerializeField] private float titleBarHeight = 84f;
    // How big the back button is (the same 70 as the X on the phone, so its pixel border doesn't squish the X)
    [SerializeField] private float backButtonSize = 70f;
    // Space between the screen's edge and the map picture
    [SerializeField] private float picturePadding = 15f;
    // How long the phone takes to turn sideways and grow into the middle of the screen, in seconds
    [SerializeField] private float flipSeconds = 0.3f;
    // How much of the screen the map fills (0.85 = most of it, with the game still showing around the edges)
    [SerializeField] private float screenFill = 0.85f;
    // The words at the top of the map
    [SerializeField] private string titleText = "Village Map";
    // How sharp the map picture is (3 = drawn at three times the panel's size, so it stays smooth once the map is enlarged)
    [SerializeField] private int mapSharpness = 3;

    [Header("Pins")]
    // The layer only the map camera draws (add it in Edit > Project Settings > Tags and Layers if it's missing)
    [SerializeField] private string pinLayerName = "MapMarker";
    // How big the pins are, in world units (the map is zoomed far out, so they need to be big)
    [SerializeField] private float pinSize = 3.5f;
    [SerializeField] private float carrotPinSize = 4.5f;
    // How far above each door or Carrot the pin floats
    [SerializeField] private float pinHeight = 2.5f;
    // How big the names under the pins are
    [SerializeField] private float nameSize = 40f;
    // Two house pins closer than this (in world units) count as neighbors, so one name goes above its pin instead of below
    [SerializeField] private float neighborDistance = 12f;
    [SerializeField] private Color carrotPinColor = new Color(1f, 0.55f, 0.15f, 1f);
    [SerializeField] private Color postOfficePinColor = new Color(0.85f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color labelColor = new Color(1f, 0.95f, 0.85f, 1f);
    [SerializeField] private Color outlineColor = new Color(0.23f, 0.13f, 0.15f, 1f);
    // How much the post office pin grows and shrinks until the parcels are picked up, and how fast
    [SerializeField] private float pulseAmount = 0.2f;
    [SerializeField] private float pulseSpeed = 5f;
    // The ping ring around a waiting customer's pin: how big it grows (times the pin's size) and how many pings a second
    [SerializeField] private float pingGrow = 2.5f;
    [SerializeField] private float pingsPerSecond = 0.8f;

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // The landscape map panel, made in Start
    private RectTransform mapPanel;
    // The map's back button (a copy of the phone's X)
    private Button backButton;
    // Looks down over the whole village and draws into the map picture
    private Camera mapCamera;
    // The picture the map camera draws into, shown on the panel
    private RenderTexture mapTexture;
    // The map picture's size on the panel (the same shape as the village, so there are no black bars)
    private Vector2 pictureSize;
    // The village's width divided by its height
    private float villageAspect = 1.9f;
    // The phone's RectTransform, turned during the flip
    private RectTransform phoneRect;
    // The phone's resting pivot and position, put back after every flip
    private Vector2 phonePivot;
    private Vector2 phonePosition;
    // Where the middle of the phone and the middle of the map panel sit on screen
    private Vector2 phoneCenter;
    private Vector2 mapCenter;
    // How much bigger the map is than the phone, so it fills screenFill of the screen
    private float mapScale = 1f;
    // Where the phone sits in the Canvas's draw order, put back after every flip
    private int phoneDrawOrder;
    // True while the map is showing, and while the phone is mid flip
    private bool mapOpen;
    private bool flipping;
    // The pin layer's number (-1 if the layer hasn't been added)
    private int pinLayer;
    // One pin sprite and one ring sprite, made in code and tinted for each pin
    private Sprite pinSprite;
    private Sprite ringSprite;
    // Each house pin, the delivery zone it belongs to, and its color while the customer is waiting
    private readonly List<SpriteRenderer> housePins = new List<SpriteRenderer>();
    private readonly List<DeliveryZone> houseZones = new List<DeliveryZone>();
    private readonly List<Color> houseColors = new List<Color>();
    private readonly List<TextMeshPro> houseLabels = new List<TextMeshPro>();
    // The ping ring around each house pin
    private readonly List<SpriteRenderer> housePings = new List<SpriteRenderer>();
    // The post office pin, which pulses until the parcels are picked up
    private SpriteRenderer postOfficePin;
    // Carrot, and the pin and name that follow him around the map
    private Transform carrot;
    private SpriteRenderer carrotPin;
    private TextMeshPro carrotLabel;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Finds any empty references, then builds the map camera, the panel and the pins, and wires the MAP tab
     */
    private void Start()
    {
        // If a field was left empty in the inspector, find it in the scene instead
        if (handheld == null)
        {
            handheld = FindFirstObjectByType<HandheldPackage>(FindObjectsInactive.Include);
        }
        if (orderManager == null)
        {
            orderManager = FindFirstObjectByType<OrderManager>();
        }

        // No phone in this scene (like Testbed): nothing to do
        if (handheld == null)
        {
            return;
        }

        phoneRect = handheld.GetComponent<RectTransform>();
        phoneDrawOrder = phoneRect.GetSiblingIndex();
        phonePivot = phoneRect.pivot;
        phonePosition = phoneRect.anchoredPosition;

        // The middle of the phone, measured from its bottom right corner
        Vector2 bottomRight = phonePosition + new Vector2((1f - phonePivot.x) * phoneRect.sizeDelta.x, -phonePivot.y * phoneRect.sizeDelta.y);
        phoneCenter = bottomRight + new Vector2(-phoneRect.sizeDelta.x * 0.5f, phoneRect.sizeDelta.y * 0.5f);
        FitMapToScreen();

        pinLayer = LayerMask.NameToLayer(pinLayerName);
        if (pinLayer < 0)
        {
            Debug.Log("PhoneMap: add a layer called " + pinLayerName + " so the pins only show on the map");
        }

        // The picture is made the same shape as the village, so the whole village fits with nothing cut off
        if (mapBounds != null)
        {
            villageAspect = mapBounds.bounds.size.x / mapBounds.bounds.size.y;
        }
        pictureSize = GetPictureSize();

        BuildMapCamera();
        BuildPanel();
        BuildPins();

        if (mapTabButton != null)
        {
            mapTabButton.onClick.AddListener(OpenMap);
        }
    }

    /* Void Update Method:
     * ~ Runs every frame
     * ~ Closes the map if the phone was closed (Tab or Y), and pulses the pins while the map is showing
     */
    private void Update()
    {
        // No phone in this scene (like Testbed)
        if (handheld == null)
        {
            return;
        }

        // The phone was closed while the map was up: put everything away
        if (mapOpen && !handheld.IsOpen)
        {
            HideMap();
            return;
        }

        if (!mapOpen)
        {
            return;
        }

        // Carrot's pin and name follow him (kept separate from Carrot, so his squash and stretch doesn't squish the pin)
        if (carrot != null)
        {
            PlacePin(carrotPin, carrotLabel, carrot.position, carrotPinSize, true);
        }

        // Unscaled time, so the pins still pulse if the game is paused
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount;

        // Where the ping ring is in its ripple, from 0 (just started) to 1 (fully grown and faded)
        float ping = (Time.unscaledTime * pingsPerSecond) % 1f;

        for (int i = 0; i < housePins.Count; i++)
        {
            Order order = GetHouseOrder(houseZones[i].HouseName);
            bool waiting = order != null && !orderManager.IsDelivered(order) && order.mood != CustomerMood.Gone;

            // Only customers still waiting for their parcel get a beacon
            housePins[i].enabled = waiting;
            houseLabels[i].enabled = waiting;
            housePings[i].enabled = waiting;

            // Waiting: the ring ripples out from the pin and fades away, then starts again
            if (waiting)
            {
                housePings[i].transform.localScale = Vector3.one * pinSize * (1f + ping * (pingGrow - 1f));
                Color pingColor = houseColors[i];
                pingColor.a = 1f - ping;
                housePings[i].color = pingColor;
            }
        }

        // The post office pulses until the parcels are picked up, so new players know where to start
        if (postOfficePin != null)
        {
            // Parcels not picked up yet: pulsing
            if (orderManager != null && !orderManager.ParcelsCollected)
            {
                postOfficePin.transform.localScale = Vector3.one * pinSize * pulse;
            }
            // Picked up: still
            else
            {
                postOfficePin.transform.localScale = Vector3.one * pinSize;
            }
        }
    }

    /* Public OpenMap Method:
     * ~ Called by the MAP tab
     * ~ Turns the phone sideways, then swaps it for the landscape map
     */
    public void OpenMap()
    {
        if (mapOpen || flipping)
        {
            return;
        }

        StartCoroutine(Flip(true));
    }

    /* Public CloseMap Method:
     * ~ Called by the map's back button
     * ~ Swaps the map back for the phone, then turns the phone upright again on the Manifest
     */
    public void CloseMap()
    {
        if (!mapOpen || flipping)
        {
            return;
        }

        StartCoroutine(Flip(false));
    }

    /* IEnumerator Flip Method:
     * ~ The phone turns a quarter turn around its middle while gliding to the middle of the screen and growing to the map's size
     * ~ Turned sideways, the phone is the exact shape of the map panel, so the two swap without a jump
     * ~ Going back, it shrinks and glides back to its corner while turning upright
     * ~ Uses unscaled time, so it still plays if the game is paused
     */
    private IEnumerator Flip(bool toMap)
    {
        flipping = true;

        // Measures the screen again, in case the window was resized
        FitMapToScreen();

        // Going back to the phone: the map hides first, and the phone starts sideways where the map was
        if (!toMap)
        {
            HideMap();
            handheld.gameObject.SetActive(true);
        }

        // Turns around the phone's middle instead of its corner (moving the pivot and position together, so nothing jumps)
        phoneRect.pivot = new Vector2(0.5f, 0.5f);

        // Draws the phone over the HUD while it grows, so the timer and points don't sit on top of it
        DrawUnderReportCard(phoneRect);

        float timer = 0f;
        while (timer < flipSeconds)
        {
            // The phone was closed mid flip: stop and tidy up
            if (!handheld.IsOpen)
            {
                break;
            }

            timer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(timer / flipSeconds);
            // Eases in and out, so the turn starts and lands softly
            t = t * t * (3f - 2f * t);

            // To the map: 0 to 90 degrees and growing, back to the phone: 90 to 0 degrees and shrinking
            if (toMap)
            {
                phoneRect.localEulerAngles = new Vector3(0f, 0f, 90f * t);
                phoneRect.anchoredPosition = Vector2.Lerp(phoneCenter, mapCenter, t);
                phoneRect.localScale = Vector3.one * Mathf.Lerp(1f, mapScale, t);
            }
            else
            {
                phoneRect.localEulerAngles = new Vector3(0f, 0f, 90f * (1f - t));
                phoneRect.anchoredPosition = Vector2.Lerp(mapCenter, phoneCenter, t);
                phoneRect.localScale = Vector3.one * Mathf.Lerp(mapScale, 1f, t);
            }

            yield return null;
        }

        // Puts the phone back the way it was (upright, normal size, its own pivot, position and draw order)
        phoneRect.SetSiblingIndex(phoneDrawOrder);
        phoneRect.localEulerAngles = Vector3.zero;
        phoneRect.localScale = Vector3.one;
        phoneRect.pivot = phonePivot;
        phoneRect.anchoredPosition = phonePosition;

        // Restore the handheld's correct size and screen position.
        PixelPerfectPhone pixelPhone = phoneRect.GetComponent<PixelPerfectPhone>();

        if (pixelPhone != null)
        {
            pixelPhone.ApplyScale();
        }

        // To the map: hides the phone (it stays open underneath) and shows the map
        if (toMap && handheld.IsOpen)
        {
            handheld.gameObject.SetActive(false);
            ShowMap();
        }
        // Back to the phone: lands on the Manifest
        else if (!toMap && handheld.IsOpen)
        {
            handheld.ShowManifest();
        }

        flipping = false;
    }

    /* Void FitMapToScreen Method:
     * ~ Works out the middle of the screen (measured from the phone's corner, since the panel uses the same anchor)
     * ~ and how much to grow the map so it fills screenFill of the screen without spilling off the sides or top
     */
    private void FitMapToScreen()
    {
        RectTransform screenRect = (RectTransform)phoneRect.parent;
        Vector2 screenSize = screenRect.rect.size;

        // The phone is anchored to a corner, so the middle of the screen is half the screen away from that corner
        mapCenter = new Vector2((0.5f - phoneRect.anchorMin.x) * screenSize.x, (0.5f - phoneRect.anchorMin.y) * screenSize.y);

        // Whichever runs out first, the width or the height, decides the size
        mapScale = Mathf.Min(screenSize.x * screenFill / panelSize.x, screenSize.y * screenFill / panelSize.y);

        // Never smaller than the phone itself
        if (mapScale < 1f)
        {
            mapScale = 1f;
        }

        if (mapPanel != null)
        {
            mapPanel.anchoredPosition = mapCenter;
            mapPanel.localScale = Vector3.one * mapScale;
        }
    }

    /* Void DrawUnderReportCard Method:
     * ~ Moves something in the Canvas list to just before the GameOverPanel, so it draws over the HUD but under the report card and pause menu
     * ~ Things lower in the Canvas list draw on top
     */
    private void DrawUnderReportCard(RectTransform item)
    {
        Transform reportCardPanel = phoneRect.parent.Find("GameOverPanel");

        // No report card panel: on top of everything
        if (reportCardPanel == null)
        {
            item.SetAsLastSibling();
        }
        // Already above the panel in the list: taking it out moves the panel up one, so it goes one spot earlier
        else if (item.GetSiblingIndex() < reportCardPanel.GetSiblingIndex())
        {
            item.SetSiblingIndex(reportCardPanel.GetSiblingIndex() - 1);
        }
        // Below the panel in the list: takes the panel's spot, pushing the panel down one
        else
        {
            item.SetSiblingIndex(reportCardPanel.GetSiblingIndex());
        }
    }

    /* Void ShowMap Method:
     * ~ Shows the panel, turns the map camera on, and highlights the back button for gamepad players
     */
    private void ShowMap()
    {
        mapOpen = true;
        DrawUnderReportCard(mapPanel);
        mapPanel.gameObject.SetActive(true);
        mapCamera.enabled = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        }
    }

    /* Void HideMap Method:
     * ~ Hides the panel and turns the map camera off (it only draws while the map is showing)
     */
    private void HideMap()
    {
        mapOpen = false;
        mapPanel.gameObject.SetActive(false);
        mapCamera.enabled = false;
    }

    /* Void BuildMapCamera Method:
     * ~ Makes a second camera above the middle of MapBounds, zoomed out to fit the whole village into the map picture
     * ~ It draws everything except the UI, and the main camera stops drawing the pin layer so pins only show on the map
     */
    private void BuildMapCamera()
    {
        mapTexture = new RenderTexture(Mathf.RoundToInt(pictureSize.x * mapSharpness), Mathf.RoundToInt(pictureSize.y * mapSharpness), 16);
        mapTexture.filterMode = FilterMode.Bilinear;

        mapCamera = new GameObject("MapCamera").AddComponent<Camera>();
        mapCamera.orthographic = true;
        mapCamera.targetTexture = mapTexture;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = screenColor;
        mapCamera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
        mapCamera.enabled = false;

        // Fits the whole village: tall enough for its height, or wide enough for its width, whichever needs more
        if (mapBounds != null)
        {
            Bounds village = mapBounds.bounds;
            mapCamera.transform.position = new Vector3(village.center.x, village.center.y, -10f);
            mapCamera.orthographicSize = Mathf.Max(village.extents.y, village.extents.x / (pictureSize.x / pictureSize.y));
        }
        // No MapBounds: a rough view around the middle of the scene
        else
        {
            mapCamera.transform.position = new Vector3(0f, 0f, -10f);
            mapCamera.orthographicSize = 30f;
        }

        // The main camera stops drawing the pin layer
        Camera mainCamera = Camera.main;
        if (mainCamera != null && pinLayer >= 0)
        {
            mainCamera.cullingMask = mainCamera.cullingMask & ~(1 << pinLayer);
        }
    }

    /* Void BuildPanel Method:
     * ~ Makes the landscape panel next to the phone, using the phone's own frame art (turned sideways), title style and X button
     * ~ Holds the title, the back button and the live map picture
     */
    private void BuildPanel()
    {
        mapPanel = new GameObject("MapPanel", typeof(RectTransform)).GetComponent<RectTransform>();
        mapPanel.SetParent(phoneRect.parent, false);
        mapPanel.anchorMin = phoneRect.anchorMin;
        mapPanel.anchorMax = phoneRect.anchorMax;
        mapPanel.pivot = new Vector2(0.5f, 0.5f);
        mapPanel.sizeDelta = panelSize;
        mapPanel.anchoredPosition = mapCenter;
        mapPanel.localScale = Vector3.one * mapScale;

        // The phone's own frame art, turned a quarter turn like the phone itself, so its camera ends up on the left edge
        Image phoneFrame = handheld.GetComponent<Image>();
        Image panelFrame = new GameObject("Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        panelFrame.transform.SetParent(mapPanel, false);
        panelFrame.rectTransform.sizeDelta = new Vector2(panelSize.y, panelSize.x);
        panelFrame.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
        if (phoneFrame != null)
        {
            panelFrame.sprite = phoneFrame.sprite;
            panelFrame.type = phoneFrame.type;
            panelFrame.pixelsPerUnitMultiplier = phoneFrame.pixelsPerUnitMultiplier;
            panelFrame.color = phoneFrame.color;
        }

        // Covers the turned phone's orange header with cream, leaving only the thin strip with the camera
        // ~ Only the header is covered, so the frame art's own cream (with its rounded corners) shows everywhere else
        Image headerCover = new GameObject("HeaderCover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        headerCover.transform.SetParent(mapPanel, false);
        headerCover.raycastTarget = false;
        headerCover.color = screenColor;
        headerCover.rectTransform.anchorMin = Vector2.zero;
        headerCover.rectTransform.anchorMax = new Vector2(0f, 1f);
        headerCover.rectTransform.pivot = new Vector2(0f, 0.5f);
        headerCover.rectTransform.offsetMin = new Vector2(screenInset.x, screenInset.w);
        headerCover.rectTransform.offsetMax = new Vector2(headerEnd, -screenInset.z);

        // The middle of the title row, measured from the panel's top right corner
        float titleRowY = -screenInset.z - titleBarHeight * 0.5f;

        // Title, copied from the phone's Carrot Mail title so it has the same font and outline
        Transform phoneTitle = handheld.transform.Find("Title");
        if (phoneTitle != null)
        {
            RectTransform title = Instantiate(phoneTitle.gameObject, mapPanel).GetComponent<RectTransform>();
            title.name = "MapTitle";
            title.anchorMin = new Vector2(0.5f, 1f);
            title.anchorMax = new Vector2(0.5f, 1f);
            // Centered over the screen (not the whole panel, since the camera side is wider)
            title.anchoredPosition = new Vector2((screenInset.x - screenInset.y) * 0.5f, titleRowY);
            title.GetComponent<TMP_Text>().text = titleText;
        }

        // Back button, copied from the phone's X so it looks the same
        if (closeButtonTemplate != null)
        {
            backButton = Instantiate(closeButtonTemplate.gameObject, mapPanel).GetComponent<Button>();
            backButton.name = "MapBackButton";

            // The copy still has the phone's layout settings, which only matter inside the tab row
            LayoutElement layout = backButton.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.ignoreLayout = true;
            }

            RectTransform backRect = backButton.GetComponent<RectTransform>();
            backRect.anchorMin = new Vector2(1f, 1f);
            backRect.anchorMax = new Vector2(1f, 1f);
            backRect.pivot = new Vector2(0.5f, 0.5f);
            backRect.sizeDelta = new Vector2(backButtonSize, backButtonSize);
            // Inside the screen's top right, lined up with the map picture's right edge, so it never touches the dark screen edge or the shell
            backRect.anchoredPosition = new Vector2(-screenInset.y - picturePadding - backButtonSize * 0.5f, titleRowY);

            // Clears the copied X's click (which would close the whole phone) and makes it go back to the phone instead
            backButton.onClick = new Button.ButtonClickedEvent();
            backButton.onClick.AddListener(CloseMap);
        }

        // The live map picture
        RawImage picture = new GameObject("MapPicture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        picture.transform.SetParent(mapPanel, false);
        picture.texture = mapTexture;
        picture.raycastTarget = false;
        RectTransform pictureRect = picture.rectTransform;
        // Centered in the space under the title row
        float spaceLeft = screenInset.x + picturePadding;
        float spaceRight = panelSize.x - screenInset.y - picturePadding;
        float spaceTop = panelSize.y - screenInset.z - titleBarHeight;
        float spaceBottom = screenInset.w + picturePadding;
        pictureRect.anchorMin = Vector2.zero;
        pictureRect.anchorMax = Vector2.zero;
        pictureRect.pivot = new Vector2(0.5f, 0.5f);
        pictureRect.sizeDelta = pictureSize;
        pictureRect.anchoredPosition = new Vector2((spaceLeft + spaceRight) * 0.5f, (spaceTop + spaceBottom) * 0.5f);

        mapPanel.gameObject.SetActive(false);
    }

    /* Vector2 GetPictureSize Method:
     * ~ The biggest picture with the village's shape that fits in the space under the title row
     * ~ Too wide for the space: it uses the full height, otherwise it uses the full width
     */
    private Vector2 GetPictureSize()
    {
        float spaceWidth = panelSize.x - screenInset.x - screenInset.y - picturePadding * 2f;
        float spaceHeight = panelSize.y - screenInset.z - screenInset.w - titleBarHeight - picturePadding;

        // The space is wider than the village: fit the height
        if (spaceWidth / spaceHeight > villageAspect)
        {
            return new Vector2(spaceHeight * villageAspect, spaceHeight);
        }
        // The space is narrower than the village: fit the width
        else
        {
            return new Vector2(spaceWidth, spaceWidth / villageAspect);
        }
    }

    /* Void BuildPins Method:
     * ~ Makes a pin over Carrot, the post office and every delivery house, all on the pin layer so only the map shows them
     * ~ House pins get the house's color and the customer's name underneath
     */
    private void BuildPins()
    {
        pinSprite = MakePinSprite();
        ringSprite = MakeRingSprite();

        // Carrot's pin, moved to him every frame while the map is up
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            carrot = player.transform;
            carrotPin = MakePin("MapPin_Carrot", carrotPinColor, 210);
            carrotLabel = MakeLabel("Carrot");
            PlacePin(carrotPin, carrotLabel, carrot.position, carrotPinSize, true);
        }

        // The post office pin
        GameObject postOffice = GameObject.Find("PostOffice");
        if (postOffice != null)
        {
            postOfficePin = MakePin("MapPin_PostOffice", postOfficePinColor, 200);
            PlacePin(postOfficePin, MakeLabel("Post Office"), postOffice.transform.position, pinSize, false);
        }

        // One pin for every delivery house (houses don't move, so they're placed once)
        foreach (DeliveryZone zone in FindObjectsByType<DeliveryZone>(FindObjectsSortMode.None))
        {
            Color houseColor = GetHouseColor(zone.HouseName);
            SpriteRenderer pin = MakePin("MapPin_" + zone.HouseName, houseColor, 200);

            // The customer's name, or the house's name if no order is going there
            Order order = GetHouseOrder(zone.HouseName);
            string words = zone.HouseName;
            if (order != null)
            {
                words = order.customerName;
            }

            TextMeshPro label = MakeLabel(words);

            // A house right next to one already placed puts its name above its pin, so the two names don't overlap
            bool nameAbove = false;
            foreach (DeliveryZone placed in houseZones)
            {
                if (Vector2.Distance(placed.transform.position, zone.transform.position) < neighborDistance)
                {
                    nameAbove = true;
                }
            }

            PlacePin(pin, label, zone.transform.position, pinSize, nameAbove);

            // The ping ring sits on the pin, just behind it
            SpriteRenderer pingRing = MakePin("MapPing_" + zone.HouseName, houseColor, 199);
            pingRing.sprite = ringSprite;
            pingRing.transform.position = pin.transform.position;
            housePings.Add(pingRing);

            housePins.Add(pin);
            houseZones.Add(zone);
            houseColors.Add(houseColor);
            houseLabels.Add(label);
        }
    }

    /* Void PlacePin Method:
     * ~ Puts a pin above a spot in the world, with its name just under the pin (or just above it, when nameAbove is true)
     */
    private void PlacePin(SpriteRenderer pin, TextMeshPro label, Vector3 spot, float size, bool nameAbove)
    {
        pin.transform.position = new Vector3(spot.x, spot.y + pinHeight, 0f);
        pin.transform.localScale = Vector3.one * size;

        // How far the name sits from the pin's middle: half the pin, plus room for the letters (bigger names need more room)
        float nameGap = size * 0.5f + nameSize * 0.06f + 0.3f;

        // Name above the pin (Carrot, and a house next to another house)
        if (nameAbove)
        {
            label.transform.position = new Vector3(spot.x, spot.y + pinHeight + nameGap, 0f);
        }
        // Name below the pin
        else
        {
            label.transform.position = new Vector3(spot.x, spot.y + pinHeight - nameGap, 0f);
        }
    }

    /* SpriteRenderer MakePin Method:
     * ~ Makes one round pin, on the pin layer
     */
    private SpriteRenderer MakePin(string pinName, Color color, int order)
    {
        SpriteRenderer pin = new GameObject(pinName).AddComponent<SpriteRenderer>();
        pin.sprite = pinSprite;
        pin.color = color;
        pin.sortingOrder = order;

        if (pinLayer >= 0)
        {
            pin.gameObject.layer = pinLayer;
        }

        return pin;
    }

    /* TextMeshPro MakeLabel Method:
     * ~ Writes a name for under a pin, in the same style as the door nameplates, on the pin layer
     */
    private TextMeshPro MakeLabel(string words)
    {
        TextMeshPro label = new GameObject("MapLabel_" + words).AddComponent<TextMeshPro>();
        label.text = words;
        label.fontSize = nameSize;
        label.color = labelColor;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.fontStyle = FontStyles.Bold;
        label.outlineWidth = 0.3f;
        label.outlineColor = outlineColor;
        label.sortingOrder = 220;
        label.rectTransform.sizeDelta = new Vector2(40f, 6f);

        if (pinLayer >= 0)
        {
            label.gameObject.layer = pinLayer;
        }

        return label;
    }

    /* Sprite MakePinSprite Method:
     * ~ Draws a 16 x 16 pixel art circle with a dark outline in code, so no extra art file is needed
     * ~ The inside is white, so each pin can be tinted any color
     */
    private Sprite MakePinSprite()
    {
        Texture2D texture = new Texture2D(16, 16);
        texture.filterMode = FilterMode.Point;

        for (int x = 0; x < 16; x++)
        {
            for (int y = 0; y < 16; y++)
            {
                // How far this pixel is from the middle
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f));

                // Inside the circle: white (tinted later)
                if (distance <= 6f)
                {
                    texture.SetPixel(x, y, Color.white);
                }
                // The ring around it: the dark outline
                else if (distance <= 7.5f)
                {
                    texture.SetPixel(x, y, outlineColor);
                }
                // Outside: see through
                else
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0.5f), 16f);
    }

    /* Sprite MakeRingSprite Method:
     * ~ Draws a 32 x 32 pixel art ring in code for the ping, white so it can be tinted to the house color
     */
    private Sprite MakeRingSprite()
    {
        Texture2D texture = new Texture2D(32, 32);
        texture.filterMode = FilterMode.Point;

        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                // How far this pixel is from the middle
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f));

                // On the ring: white (tinted later)
                if (distance >= 13f && distance <= 15f)
                {
                    texture.SetPixel(x, y, Color.white);
                }
                // Inside or outside the ring: see through
                else
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }
        }

        texture.Apply();
        // 32 pixels per unit, so the ring is 1 unit across like the pin before it's scaled
        return Sprite.Create(texture, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 32f);
    }

    /* Order GetHouseOrder Method:
     * ~ Finds the order going to a house (delivered or not), or null if no order goes there this shift
     */
    private Order GetHouseOrder(string houseName)
    {
        if (orderManager == null)
        {
            return null;
        }

        foreach (Order order in orderManager.GetOrders())
        {
            if (order.houseName == houseName)
            {
                return order;
            }
        }

        return null;
    }

    /* Color GetHouseColor Method:
     * ~ Gives each delivery house's pin the color of its roof
     */
    private Color GetHouseColor(string houseName)
    {
        if (houseName == "Pink")
        {
            return new Color(1f, 0.6f, 0.75f, 1f);
        }
        else if (houseName == "Orange")
        {
            return new Color(1f, 0.65f, 0.3f, 1f);
        }
        else if (houseName == "Yellow")
        {
            return new Color(1f, 0.9f, 0.35f, 1f);
        }
        else if (houseName == "Cyan")
        {
            return new Color(0.4f, 0.9f, 0.9f, 1f);
        }
        else if (houseName == "Blue")
        {
            return new Color(0.45f, 0.6f, 1f, 1f);
        }
        else if (houseName == "Green")
        {
            return new Color(0.45f, 0.85f, 0.45f, 1f);
        }
        else if (houseName == "Purple")
        {
            return new Color(0.75f, 0.55f, 1f, 1f);
        }
        else if (houseName == "Brown")
        {
            return new Color(0.75f, 0.5f, 0.3f, 1f);
        }
        else if (houseName == "Slate")
        {
            return new Color(0.6f, 0.65f, 0.75f, 1f);
        }
        else
        {
            return Color.white;
        }
    }
}
