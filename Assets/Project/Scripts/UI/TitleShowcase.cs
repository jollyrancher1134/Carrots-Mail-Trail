using System.Collections;
using UnityEngine;

public class TitleShowcase : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    [Header("Carrot")]
    // The Carrot on the title screen (just his sprite, animator, shadow and parcel, no player controls)
    [SerializeField] private Transform carrot;
    // Carrot's animator, fed the same MoveX, MoveY, Speed and IsSprinting values PlayerMovement uses
    [SerializeField] private Animator animator;
    // The parcel Carrot holds over his head, shown while he's carrying one to the house
    [SerializeField] private GameObject heldParcel;

    [Header("Paths")]
    // Where Carrot stops to deliver (in front of the house's door)
    [SerializeField] private Transform doorSpot;
    // Each route is an empty object whose children are points, in order from the edge of the screen to just before the door
    // ~ Carrot comes in along one route and leaves along a different one, so he shows up from every direction
    [SerializeField] private Transform[] routes;

    [Header("Movement")]
    // Same walk and sprint speeds as the real Carrot
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 7f;
    // The chance each stretch of path is a sprint instead of a walk (0.5 = half of them)
    [SerializeField] private float sprintChance = 0.5f;
    // The chance Carrot stops partway to look around, which makes the customer impatient
    [SerializeField] private float pauseChance = 0.35f;
    // How long Carrot looks each way when he stops
    [SerializeField] private float lookSeconds = 0.5f;

    [Header("Deliveries")]
    // How long the screen stays quiet before the next customer's bubble pops up, in seconds
    [SerializeField] private float quietSeconds = 1.5f;
    // How long the waiting bubble shows before Carrot comes in
    [SerializeField] private float waitingSeconds = 1f;
    // How long a customer's reaction stays up
    [SerializeField] private float reactionSeconds = 1.5f;
    // How long Carrot's Deliver and PickUp animations get before he moves again
    [SerializeField] private float handOffSeconds = 0.5f;
    // The chance Carrot hands over the wrong parcel first (he swaps it and tries again, so it still ends happy)
    [SerializeField] private float mistakeChance = 0.3f;
    // How far Carrot steps back from the door to swap parcels after a mistake
    [SerializeField] private float stepBackDistance = 1.2f;

    [Header("Bubble")]
    // The same bubble frames the customers use in the game
    [SerializeField] private Sprite[] happyFrames;
    [SerializeField] private Sprite[] impatientFrames;
    [SerializeField] private Sprite[] angryFrames;
    [SerializeField] private float framesPerSecond = 8f;
    // Angry plays faster, so it reads as urgent
    [SerializeField] private float angryFramesPerSecond = 12f;
    // Unlit sprite material, so the bubble stays readable no matter how the scene is lit
    [SerializeField] private Material bubbleMaterial;
    // Where the tip of the bubble's tail sits, measured from the door spot
    [SerializeField] private Vector2 bubbleOffset = new Vector2(0f, 2.5f);
    // Draws the bubble above the house and Carrot
    [SerializeField] private int sortingOrder = 100;
    // How fast and how much the bubble pulses (0.1 = 10% bigger)
    [SerializeField] private float pulseSpeed = 3f;
    [SerializeField] private float angryPulseSpeed = 8f;
    [SerializeField] private float pulseAmount = 0.1f;
    // How far and how fast the bubble shakes on a wrong parcel
    [SerializeField] private float shakeAmount = 0.08f;
    [SerializeField] private float shakeSpeed = 40f;

    /* Declare private fields:
     * ~ Fields can only be accessed within the script, cannot be seen outside
     */
    // The bubble object built above the door in Start
    private GameObject bubbleObject;
    // Draws the current bubble frame
    private SpriteRenderer bubbleRenderer;
    // Where the bubble rests when it isn't shaking
    private Vector3 bubbleRest;
    // The animation the bubble is playing, how fast, and whether it shakes or pulses
    private Sprite[] bubbleFrames;
    private float bubbleFps;
    private float bubblePulseSpeed;
    private bool bubbleShakes;
    // Which way Carrot is facing, kept so he stays facing that way when he stops
    private Vector2 facing = Vector2.down;
    // True once Carrot has stopped to look around this delivery, so he only does it once per trip
    private bool pausedThisTrip;
    // The route Carrot left along last time, so the next trip comes in a different way
    private int lastRoute = -1;

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Turns off Carrot's animation events, builds the bubble above the door, then starts the delivery loop
     */
    private void Start()
    {
        // Nothing to show without Carrot, the door and at least two routes (one in, one out)
        if (carrot == null || doorSpot == null || routes == null || routes.Length < 2)
        {
            enabled = false;
            return;
        }

        // Carrot's run animation calls OnFootstep for the footstep sounds and dust, which only exist in the game, so the title Carrot skips those calls
        if (animator != null)
        {
            animator.fireEvents = false;
        }

        BuildBubble();
        StartCoroutine(DeliveryLoop());
    }

    /* Void BuildBubble Method:
     * ~ Makes the bubble sprite in code above the door, the same way CustomerBubble does in the game
     */
    private void BuildBubble()
    {
        bubbleObject = new GameObject("ShowcaseBubble");
        bubbleRest = doorSpot.position + (Vector3)bubbleOffset;
        bubbleObject.transform.position = bubbleRest;

        bubbleRenderer = bubbleObject.AddComponent<SpriteRenderer>();
        bubbleRenderer.sortingOrder = sortingOrder;

        if (bubbleMaterial != null)
        {
            bubbleRenderer.sharedMaterial = bubbleMaterial;
        }

        bubbleObject.SetActive(false);
    }

    /* IEnumerator DeliveryLoop Method:
     * ~ Plays a delivery forever, a little different every time:
     *   ~ a customer's bubble pops up and Carrot comes in along a random route, walking or sprinting each stretch
     *   ~ sometimes he stops to look around, and the customer gets angry waiting
     *   ~ sometimes he hands over the wrong parcel, steps back, swaps it and tries again
     *   ~ the customer ends happy, then Carrot leaves along a different route
     */
    private IEnumerator DeliveryLoop()
    {
        while (true)
        {
            int inRoute = PickRoute(lastRoute);
            int outRoute = PickRoute(inRoute);
            lastRoute = outRoute;
            pausedThisTrip = false;

            // Starts off screen at the edge of the route, holding a parcel
            Transform route = routes[inRoute];
            carrot.position = route.GetChild(0).position;
            SetParcel(true);
            Stand();
            ShowBubble(null, false, 0f, 0f);
            yield return new WaitForSeconds(quietSeconds);

            // A customer is waiting
            ShowBubble(impatientFrames, false, framesPerSecond, pulseSpeed);
            yield return new WaitForSeconds(waitingSeconds);

            // Comes in along the route, point by point, then up to the door
            for (int i = 1; i < route.childCount; i++)
            {
                yield return StartCoroutine(MoveLeg(route.GetChild(i).position, true));
            }
            yield return StartCoroutine(MoveLeg(doorSpot.position, false));

            // Hands the parcel over
            yield return StartCoroutine(HandOver());

            // Wrong parcel: the customer is angry, Carrot steps back, swaps parcels and tries again
            if (Random.value < mistakeChance)
            {
                ShowBubble(angryFrames, true, angryFramesPerSecond, 0f);
                yield return new WaitForSeconds(reactionSeconds);

                Vector3 backSpot = doorSpot.position + new Vector3(0f, -stepBackDistance, 0f);
                yield return StartCoroutine(MoveTo(backSpot, walkSpeed, false));
                facing = Vector2.up;
                Stand();
                Trigger("PickUp");
                yield return new WaitForSeconds(handOffSeconds);

                ShowBubble(impatientFrames, false, framesPerSecond, pulseSpeed);
                yield return StartCoroutine(MoveTo(doorSpot.position, walkSpeed, false));
                yield return StartCoroutine(HandOver());
            }

            // Right parcel: the customer is happy and the parcel is gone
            ShowBubble(happyFrames, false, framesPerSecond, pulseSpeed);
            SetParcel(false);
            yield return new WaitForSeconds(reactionSeconds);
            ShowBubble(null, false, 0f, 0f);

            // Leaves along the other route, from the point nearest the door back out to the edge
            route = routes[outRoute];
            for (int i = route.childCount - 1; i >= 0; i--)
            {
                yield return StartCoroutine(MoveLeg(route.GetChild(i).position, false));
            }
        }
    }

    /* Int PickRoute Method:
     * ~ Picks a random route that isn't the one given, so Carrot never comes in and leaves the same way
     */
    private int PickRoute(int avoid)
    {
        int pick = Random.Range(0, routes.Length);

        // Landed on the one to avoid: moves to the next route instead
        if (pick == avoid)
        {
            pick = (pick + 1) % routes.Length;
        }

        return pick;
    }

    /* IEnumerator MoveLeg Method:
     * ~ One stretch of path: a walk or a sprint, picked at random
     * ~ canPause lets Carrot stop to look around partway (once per trip), which makes the customer angry
     */
    private IEnumerator MoveLeg(Vector3 target, bool canPause)
    {
        bool sprinting = Random.value < sprintChance;
        float speed = walkSpeed;

        // Sprint stretch: goes faster with the sprint animation
        if (sprinting)
        {
            speed = sprintSpeed;
        }

        // Stops halfway this time: walks to the middle, looks around, then carries on
        if (canPause && !pausedThisTrip && Random.value < pauseChance)
        {
            pausedThisTrip = true;
            Vector3 middle = Vector3.Lerp(carrot.position, target, 0.5f);
            yield return StartCoroutine(MoveTo(middle, speed, sprinting));
            yield return StartCoroutine(LookAround());

            // The customer has been kept waiting
            ShowBubble(angryFrames, false, angryFramesPerSecond, angryPulseSpeed);
        }

        yield return StartCoroutine(MoveTo(target, speed, sprinting));
    }

    /* IEnumerator LookAround Method:
     * ~ Carrot stands still and looks down, left, then right, showing his idle animation each way
     */
    private IEnumerator LookAround()
    {
        facing = Vector2.down;
        Stand();
        yield return new WaitForSeconds(lookSeconds);

        facing = Vector2.left;
        Stand();
        yield return new WaitForSeconds(lookSeconds);

        facing = Vector2.right;
        Stand();
        yield return new WaitForSeconds(lookSeconds);
    }

    /* IEnumerator HandOver Method:
     * ~ Carrot turns to face the door and plays his Deliver animation
     */
    private IEnumerator HandOver()
    {
        facing = Vector2.up;
        Stand();
        Trigger("Deliver");
        yield return new WaitForSeconds(handOffSeconds);
    }

    /* IEnumerator MoveTo Method:
     * ~ Moves Carrot to a point at a speed, playing his walk or sprint animation on the way
     */
    private IEnumerator MoveTo(Vector3 target, float speed, bool sprinting)
    {
        while (Vector3.Distance(carrot.position, target) > 0.01f)
        {
            Vector3 direction = (target - carrot.position).normalized;
            facing = new Vector2(direction.x, direction.y);

            if (animator != null)
            {
                animator.SetFloat("MoveX", facing.x);
                animator.SetFloat("MoveY", facing.y);
                animator.SetFloat("Speed", speed);
                animator.SetBool("IsSprinting", sprinting);
            }

            carrot.position = Vector3.MoveTowards(carrot.position, target, speed * Time.deltaTime);
            yield return null;
        }

        carrot.position = target;
        Stand();
    }

    /* Void Stand Method:
     * ~ Puts Carrot in his idle animation, facing the way he was last going
     */
    private void Stand()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat("MoveX", facing.x);
        animator.SetFloat("MoveY", facing.y);
        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsSprinting", false);
    }

    /* Void Trigger Method:
     * ~ Plays one of Carrot's one off animations (Deliver or PickUp)
     */
    private void Trigger(string triggerName)
    {
        if (animator != null)
        {
            animator.SetTrigger(triggerName);
        }
    }

    /* Void SetParcel Method:
     * ~ Shows or hides the parcel over Carrot's head
     */
    private void SetParcel(bool holding)
    {
        if (heldParcel != null)
        {
            heldParcel.SetActive(holding);
        }
    }

    /* Void ShowBubble Method:
     * ~ Starts a bubble animation above the door (null hides the bubble)
     * ~ shakes is true for a wrong parcel, otherwise it pulses at pulse speed (0 = no pulse)
     */
    private void ShowBubble(Sprite[] frames, bool shakes, float fps, float pulse)
    {
        bubbleFrames = frames;
        bubbleShakes = shakes;
        bubbleFps = fps;
        bubblePulseSpeed = pulse;

        // No frames: hides the bubble
        if (frames == null || frames.Length == 0)
        {
            bubbleObject.SetActive(false);
        }
        // Frames to play: shows it
        else
        {
            bubbleObject.SetActive(true);
        }
    }

    /* Void Update Method:
     * ~ Runs every frame
     * ~ Plays the bubble's frames, and shakes or pulses it
     */
    private void Update()
    {
        // Nothing to play while the bubble is hidden
        if (bubbleObject == null || !bubbleObject.activeSelf || bubbleFrames == null || bubbleFrames.Length == 0)
        {
            return;
        }

        // Counts whole frames since the game started, then wraps around to loop the animation
        int frame = Mathf.FloorToInt(Time.time * bubbleFps) % bubbleFrames.Length;
        bubbleRenderer.sprite = bubbleFrames[frame];

        // Wrong parcel: shakes side to side
        if (bubbleShakes)
        {
            float offsetX = Mathf.Sin(Time.time * shakeSpeed) * shakeAmount;
            bubbleObject.transform.position = bubbleRest + new Vector3(offsetX, 0f, 0f);
            bubbleObject.transform.localScale = Vector3.one;
        }
        // Otherwise: grows and shrinks gently from the tip of its tail
        else
        {
            float wave = (Mathf.Sin(Time.time * bubblePulseSpeed) + 1f) * 0.5f;
            float scale = 1f + wave * pulseAmount;
            bubbleObject.transform.position = bubbleRest;
            bubbleObject.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
