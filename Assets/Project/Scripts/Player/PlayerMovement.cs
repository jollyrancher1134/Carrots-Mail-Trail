using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

// Makes sure Carrot always has a Rigidbody2D, since this script can't work without one
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // Walk speed of carrot (since serialized it can change inside the inspector)
    [SerializeField] private float walkSpeed = 4f;
    // Sprint speed of carrot in tiles per second
    [SerializeField] private float sprintSpeed = 7f;
    // Reads the Move action from the Input Actions asset (is not device specific, application automatically identifies controller input type)
    [SerializeField] private InputActionReference moveAction;
    // Reads the Sprint action from the Input Actions asset (Left Shift, left stick press, or any other sprint binding)
    [SerializeField] private InputActionReference sprintAction;
    // How much stamina Carrot has when full
    [SerializeField] private float maxStamina = 100f;
    // How much stamina sprinting uses per second (100 / 30 = about 3 seconds of sprint)
    [SerializeField] private float staminaDrain = 30f;
    // How much stamina refills per second while not sprinting
    [SerializeField] private float staminaRegen = 20f;
    // How much stamina Carrot needs before sprinting again after running out
    [SerializeField] private float exhaustedRecover = 30f;
    // Animator fed MoveX, MoveY, Speed and IsSprinting each frame (optional, auto-found if left empty)
    [SerializeField] private Animator animator;
    // Reads the Interact action from the Input Actions asset (E on keyboard, A on gamepad)
    [SerializeField] private InputActionReference interactAction;
    // How long an Interact press is remembered, in seconds (the 100 to 200 ms buffer window from W6)
    [SerializeField] private float interactBufferTime = 0.15f;
    // A parcel sprite held above Carrot's head, shown only while an action state (PickUp or Deliver) plays
    [SerializeField] private GameObject heldParcel;
    // The Paths tilemap, checked under Carrot's feet so he knows if he's on a path or on grass (auto-found by name if left empty)
    [SerializeField] private Tilemap pathsTilemap;
    // The Paths tiles that count as trail (the corner and edge pieces that are mostly grass are left out, so they count as grass)
    [SerializeField] private List<TileBase> trailTiles;
    // How much grass slows Carrot down (0.65 = 35% slower, so walk 4 becomes 2.6 and sprint 7 becomes 4.55)
    [SerializeField] private float grassSpeedMultiplier = 0.65f;

    /* Declare private fields:
     * Fields can only be accessed within the script, cannot be seen outside
    */
    // Handles the physics of Carrot by setting velocity while handling physical collisions with walls
    private Rigidbody2D rb;
    // Carrot's directional inputs per frame
    private Vector2 moveInput;
    // Carrot's last direction moved
    private Vector2 facing = Vector2.down;
    // Carrot's stamina right now
    private float currentStamina;
    // The speed Carrot moves at this frame (walk or sprint, then slowed down if he's on grass)
    private float currentSpeed;
    // True after stamina runs out, until it recovers to exhaustedRecover
    private bool isExhausted;
    // True while an action state (PickUp or Deliver) is playing, set by ActionLock on those states
    private bool isBusy;
    // Seconds left before a buffered Interact press is forgotten (0 means nothing is buffered)
    private float interactBufferTimer;

    /* Public StaminaPercent Property:
     * ~ Gives stamina as a fraction from 0 (empty) to 1 (full)
     * ~ Read only, so the HUD can show a stamina bar without being able to change stamina
     */
    public float StaminaPercent
    {
        get { return currentStamina / maxStamina; }
    }

    /* Public IsExhausted Property:
     * ~ True while Carrot is on his sprint cooldown (ran out of stamina and hasn't recovered yet)
     * ~ Read only, so the HUD can recolor the stamina bar without being able to change it
     */
    public bool IsExhausted
    {
        get { return isExhausted; }
    }

    [Header("UI References")]
    [SerializeField] private HandheldPackage handheldPackage;

    /* Void Awake Method:
     * ~ Awake runs once when Carrot is loaded into the scene, before anything else
     * ~ Uses GetComponent to find Carrot's Rigidbody2D and save it in rb
     * ~ Starts Carrot with full stamina and at walking speed
     * ~ Finds the Paths tilemap by name if it wasn't dragged in, so terrain speeds work without extra setup
     */
    void Awake()
    {
        // Finds the Rigidbody2D attached to Carrot and saves it in rb
        rb = GetComponent<Rigidbody2D>();

        // Carrot starts the shift fully rested
        currentStamina = maxStamina;
        currentSpeed = walkSpeed;

        // Finds Carrot's Animator if one wasn't dragged in through the inspector
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        // The held parcel starts hidden until an action state shows it
        if (heldParcel != null)
        {
            heldParcel.SetActive(false);
        }

        // Finds the Paths tilemap if one wasn't dragged in through the inspector
        if (pathsTilemap == null)
        {
            GameObject pathsObject = GameObject.Find("Paths");

            // Found it: grab its Tilemap (Testbed has no Paths, so it just stays empty there)
            if (pathsObject != null)
            {
                pathsTilemap = pathsObject.GetComponent<Tilemap>();
            }
        }
    }

    /* Void OnEnable Method:
     * ~ Runs whenever the script is switched on
     * ~ Turns on the input for the moveAction and sprintAction
     */
    void OnEnable()
    {
        // Move action (field of reference), action (calling the reference to the Move action), Enable (switch on method)
        moveAction.action.Enable();
        // Same idea for the Sprint action
        sprintAction.action.Enable();
        // Same idea for the Interact action
        interactAction.action.Enable();
    }

    /* Void OnDisable Method:
     * ~ Runs whenever the script is switched off (pause or game over)
     * ~ Stops Carrot in place, otherwise his last velocity would keep him sliding
     */
    void OnDisable()
    {
        moveInput = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
    }

    /* Void Update Method:
     * ~ Method is called once per frame
     * ~ Reads Carrot's input each frame and remembers the last direction moved
     * ~ Decides walk or sprint speed and drains or refills stamina
     * ~ Slows Carrot down on grass, on top of walk or sprint
     * ~ Buffers Interact presses first, so a press during an action or the handheld isn't dropped
     */
    void Update()
    {
        // Input buffer: an Interact press is remembered for interactBufferTime seconds instead of being dropped
        if (interactAction.action.WasPressedThisFrame())
        {
            interactBufferTimer = interactBufferTime;
        }
        else if (interactBufferTimer > 0f)
        {
            interactBufferTimer -= Time.deltaTime;
        }

        // Stop Carrot from moving while an action state (PickUp or Deliver) is playing
        if (isBusy)
        {
            moveInput = Vector2.zero;
            currentSpeed = walkSpeed;

            // Keep Carrot facing the same direction while the action plays
            FeedAnimator(false, false);
            return;
        }

        // Stop Carrot from moving while navigating the handheld
        if (handheldPackage != null && handheldPackage.IsOpen)
        {
            moveInput = Vector2.zero;
            currentSpeed = walkSpeed;

            // Keep Carrot facing the same direction, but play idle
            FeedAnimator(false, false);
            return;
        }

        // Stores what the player is pressing this frame as a direction (x, y)
        // moveInput = moveAction.action.ReadValue<Vector2>(); (removed)

        // Ignore movement controls while the handheld is open.
        // The rest of Update still runs, allowing stamina to regenerate while stopped at a zone.
        bool handheldOpen = handheldPackage != null && handheldPackage.IsOpen;

        moveInput = handheldOpen
            ? Vector2.zero
            : moveAction.action.ReadValue<Vector2>();

        // Only updates facing while Carrot is moving, so Carrot remembers their direction when standing still
        if (moveInput.sqrMagnitude > 0.01f)
        {
            facing = moveInput.normalized;
        }

        // Whether Carrot is actually moving, and whether the sprint button is held this frame
        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        bool sprintHeld = sprintAction.action.IsPressed();

        // Sprinting only happens while moving, holding sprint, and not exhausted
        if (sprintHeld && isMoving && !isExhausted)
        {
            currentSpeed = sprintSpeed;

            // Time.deltaTime turns "per frame" into "per second", so drain is the same on any computer
            currentStamina -= staminaDrain * Time.deltaTime;

            // Ran out: stop at zero and become exhausted
            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
                Debug.Log("Carrot is exhausted! Stamina: " + currentStamina);
            }
        }
        else
        {
            currentSpeed = walkSpeed;

            // Refills stamina, but never past the maximum
            currentStamina += staminaRegen * Time.deltaTime;
            currentStamina = Mathf.Min(currentStamina, maxStamina);

            // Recovered enough to sprint again
            if (isExhausted && currentStamina >= exhaustedRecover)
            {
                isExhausted = false;
                Debug.Log("Carrot recovered and can sprint again. Stamina: " + currentStamina.ToString("F0"));
            }
        }

        // Terrain speed: paths keep Carrot at normal speed, grass slows him down
        currentSpeed *= GetTerrainMultiplier();

        FeedAnimator(isMoving, sprintHeld);
    }

    /* Float GetTerrainMultiplier Method:
     * ~ Checks the tile under Carrot's feet (his pivot is at his feet, so his position is where he's standing)
     * ~ WorldToCell turns his position into a grid cell, then GetTile grabs the Paths tile there (null if there isn't one)
     * ~ Returns 1 (normal speed) on a trail tile, or grassSpeedMultiplier on grass and the mostly grass edge pieces
     */
    private float GetTerrainMultiplier()
    {
        // No Paths tilemap in this scene (like Testbed), so Carrot just moves at normal speed everywhere
        if (pathsTilemap == null)
        {
            return 1f;
        }

        // The grid cell Carrot is standing on
        Vector3Int cell = pathsTilemap.WorldToCell(transform.position);
        // The Paths tile Carrot is standing on (null if there isn't one)
        TileBase tile = pathsTilemap.GetTile(cell);

        // No Paths tile here: Carrot is on plain grass, slower
        if (tile == null)
        {
            return grassSpeedMultiplier;
        }
        // Trail Tiles list left empty: every Paths tile counts as trail, normal speed
        else if (trailTiles == null || trailTiles.Count == 0)
        {
            return 1f;
        }
        // On one of the trail tiles: normal speed
        else if (trailTiles.Contains(tile))
        {
            return 1f;
        }
        // On a mostly grass edge piece: slower
        else
        {
            return grassSpeedMultiplier;
        }
    }

    /* Void FeedAnimator Method:
     * ~ Sends this frame's movement into the Animator, so Idle/Walk/Run blend trees can react
     * ~ MoveX/MoveY hold Carrot's last facing direction (steady while idle, so idle still faces the right way)
     * ~ Speed is zero while standing still, otherwise the walk or sprint speed
     */
    private void FeedAnimator(bool isMoving, bool sprintHeld)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat("MoveX", facing.x);
        animator.SetFloat("MoveY", facing.y);
        animator.SetFloat("Speed", isMoving ? currentSpeed : 0f);
        animator.SetBool("IsSprinting", sprintHeld && isMoving && !isExhausted);
    }

    /* Public SetBusy Method:
     * ~ Called by ActionLock when an action state starts (true) and ends (false)
     * ~ While busy, Carrot can't move and buffered Interact presses wait instead of being used
     * ~ Also shows the parcel above Carrot's head for the length of the action, so the action is easy to read
     */
    public void SetBusy(bool busy)
    {
        isBusy = busy;

        if (heldParcel != null)
        {
            heldParcel.SetActive(busy);
        }
    }

    /* Public PlayAction Method:
     * ~ Sends an action trigger (PickUp or Deliver) to Carrot's Animator
     * ~ The Animator's Any State transition then plays that action state
     */
    public void PlayAction(string trigger)
    {
        if (animator != null)
        {
            animator.SetTrigger(trigger);
        }
    }

    /* Public ConsumeInteract Method:
     * ~ Called by things Carrot can interact with (like the PostOffice) to ask "was Interact pressed?"
     * ~ Returns true if Interact was pressed within the buffer window and Carrot isn't busy,
     *   then clears the buffer so one press only counts once
     */
    public bool ConsumeInteract()
    {
        if (interactBufferTimer > 0f && !isBusy)
        {
            interactBufferTimer = 0f;
            return true;
        }

        return false;
    }

    /* Void FixedUpdate Method:
     * ~ Method runs on the physics clock (50 times per second)
     * ~ Sets Carrot's Velocity to the input direction x current speed (walk or sprint)
     */
    private void FixedUpdate()
    {
        // Direction x speed = velocity; Rigidbody2D handles collisions so Carrot slides along walls
        rb.linearVelocity = moveInput * currentSpeed;
    }
}