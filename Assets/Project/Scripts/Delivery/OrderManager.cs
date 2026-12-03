using System.Collections.Generic;
using UnityEngine;

public class OrderManager : MonoBehaviour
{
    /*Serialize fields:
     * ~ this allows for the value to be viewed inside the inspector
     */
    // The hard coded list of orders for this shift (filled in through the inspector)
    // ~ Only used when the Residents list is empty (like in Testbed), otherwise Awake makes the orders from the pool
    [SerializeField] private List<Order> orders;
    // The ShiftManager, told to add a strike when a customer runs out of patience
    [SerializeField] private ShiftManager shiftManager;

    [Header("Customer Pool")]
    // Everyone who lives in the village, one per house (each shift picks some of them at random)
    [SerializeField] private List<Resident> residents;
    // Every parcel that can be ordered (each customer gets a different one, picked at random)
    [SerializeField] private List<string> parcels;

    [Header("Difficulty (Shift 1, Shift 2, Shift 3)")]
    // How many customers each shift has, Shift 1 first (up to 9, supported by report card pagination)
    [SerializeField] private int[] customersEachShift = { 3, 6, 9 };
    // Each customer's patience is picked at random between the min and max for this shift, in seconds
    // ~ Shift 1 is the most patient so new players can learn the village, later shifts get less patient
    [SerializeField] private float[] minPatienceEachShift = { 140f, 125f, 110f };
    [SerializeField] private float[] maxPatienceEachShift = { 200f, 180f, 160f };
    // The shift clock: a base time plus some extra for every customer, in seconds
    // ~ Later shifts give less extra time per customer, so the clock gets tighter (140, 194, 242 seconds with 3, 6, 9 customers)
    [SerializeField] private float clockBaseSeconds = 80f;
    [SerializeField] private float[] clockSecondsPerCustomerEachShift = { 20f, 19f, 18f };

    // The most customers a shift can have (the report card supports pagination)
    private const int MaxCustomers = 9;

    // Orders that have already been delivered this shift (so they can't be delivered twice)
    private readonly List<Order> deliveredOrders = new List<Order>();

    // Running total of points earned from completed deliveries
    public int Score { get; private set; }
    // Maximum possible points for this shift, because every customer can give up to 20 points.
    public int MaxPossibleScore => orders.Count * 20;
    // Points performance normalized from 0.00 to 1.00
    public float PointsPerformance => MaxPossibleScore > 0 ? Mathf.Clamp01((float)Score / MaxPossibleScore): 0f;
    // True once every order in the shift has been delivered
    public bool AllDelivered => deliveredOrders.Count == orders.Count;
    // True once every order has either been delivered or gone (nothing left for Carrot to do this shift)
    public bool AllResolved => orders.TrueForAll(order => deliveredOrders.Contains(order) || order.mood == CustomerMood.Gone);
    // How many orders have been delivered this shift, for the day-grade screen
    public int DeliveredCount => deliveredOrders.Count;
    // True if this order has been delivered (used by the report card to pick each customer's face)
    public bool IsDelivered(Order order) => deliveredOrders.Contains(order);

    // This shift's slot in the difficulty lists (Shift 1 is slot 0), worked out in Awake
    private int shiftSlot;
    // True once Carrot has picked up the parcels at the post office
    private bool parcelsCollected;
    // True once the shift has started, so customers' patience begins counting down
    private bool patienceRunning;

    /* Public Events:
     * ~ Other scripts (like CustomerBubble) listen to these to react when something happens to an order
     * ~ The order it happened to is passed along, so each bubble can check if it was their customer
     */
    // Raised when the wrong package is confirmed at a customer's door
    public event System.Action<Order> WrongPick;
    // Raised when the right package is delivered
    public event System.Action<Order> OrderDelivered;

    /* Public ParcelsCollected Property:
     * ~ Lets the PostOffice read whether the parcels were picked up, without being able to change it
     */
    public bool ParcelsCollected
    {
        get { return parcelsCollected; }
    }

    /* Public UsesCustomerPool Property:
     * ~ True when this shift's orders were made from the resident and parcel pool (false in Testbed)
     */
    public bool UsesCustomerPool
    {
        get { return residents != null && residents.Count > 0 && parcels != null && parcels.Count > 0; }
    }

    /* Public ShiftClockSeconds Property:
     * ~ How long the shift clock should be: the base time plus this shift's extra time for every customer
     * ~ Read by the ShiftManager when the shift starts
     */
    public float ShiftClockSeconds
    {
        get { return clockBaseSeconds + ForThisShift(clockSecondsPerCustomerEachShift) * orders.Count; }
    }

    /* Void Awake Method:
     * ~ Runs once when the scene loads, before every Start, so the orders are ready when the phone, nameplates and map set themselves up
     * ~ Makes this shift's orders from the resident and parcel pool (Testbed has no pool, so it keeps its inspector orders)
     * ~ Works out this shift's slot first, so the patience and clock pace for this shift are picked from the difficulty lists
     */
    private void Awake()
    {
        // Shift 1 is slot 0, kept inside the 3 shifts
        shiftSlot = Mathf.Clamp(ShiftProgress.CurrentShift - 1, 0, ShiftProgress.MaxShift - 1);

        if (UsesCustomerPool)
        {
            MakeOrders();
        }
    }

    /* Void MakeOrders Method:
     * ~ Picks random residents (nobody twice) and gives each one a random parcel (no parcel twice)
     * ~ Each customer gets a random patience between this shift's min and max, rounded to 5 seconds
     */
    private void MakeOrders()
    {
        // Copies of the pools, so picked residents and parcels can be taken out without changing the inspector lists
        List<Resident> residentsLeft = new List<Resident>(residents);
        List<string> parcelsLeft = new List<string>(parcels);

        // This shift's customer count (Shift 1 is slot 0 in the list)
        int shiftIndex = ShiftProgress.CurrentShift - 1;

        // Past the end of the list: uses the last number
        if (shiftIndex >= customersEachShift.Length)
        {
            shiftIndex = customersEachShift.Length - 1;
        }
        // Before the start (shouldn't happen): uses the first number
        else if (shiftIndex < 0)
        {
            shiftIndex = 0;
        }

        // How many customers: this shift's number, but never more than there are residents, parcels, or the maximum customer count
        int customerCount = Mathf.Min(customersEachShift[shiftIndex], MaxCustomers);
        customerCount = Mathf.Min(customerCount, residentsLeft.Count);
        customerCount = Mathf.Min(customerCount, parcelsLeft.Count);

        orders = new List<Order>();

        for (int i = 0; i < customerCount; i++)
        {
            // A random resident, taken out so they can't be picked again
            int residentIndex = Random.Range(0, residentsLeft.Count);
            Resident resident = residentsLeft[residentIndex];
            residentsLeft.RemoveAt(residentIndex);

            // A random parcel, taken out so nobody else gets the same one
            int parcelIndex = Random.Range(0, parcelsLeft.Count);
            string parcel = parcelsLeft[parcelIndex];
            parcelsLeft.RemoveAt(parcelIndex);

            Order order = new Order();
            order.customerName = resident.customerName;
            order.houseName = resident.houseName;
            order.packageName = parcel;
            // Rounded to 5 seconds so the timers look tidy on the manifest
            float patience = Random.Range(ForThisShift(minPatienceEachShift), ForThisShift(maxPatienceEachShift));
            order.patienceSeconds = Mathf.Round(patience / 5f) * 5f;
            orders.Add(order);
        }

        Debug.Log("Made " + orders.Count + " orders from the customer pool");
    }

    /* Float ForThisShift Method:
     * ~ Picks this shift's number out of one of the difficulty lists
     * ~ If the list is shorter than the number of shifts, the last number is used for the later shifts
     */
    private float ForThisShift(float[] values)
    {
        // Empty list (shouldn't happen): no extra
        if (values == null || values.Length == 0)
        {
            return 0f;
        }
        // Shorter list: the last number covers the later shifts
        else if (shiftSlot >= values.Length)
        {
            return values[values.Length - 1];
        }
        // This shift's own number
        else
        {
            return values[shiftSlot];
        }
    }

    /* Void Start Method:
     * ~ Runs once before the first frame
     * ~ Fills every customer's patience timer, which starts counting down once the shift starts
     * ~ Adds the bonus patience earned by a B or better on the shift before (0 if none was earned)
     */
    private void Start()
    {
        // If the ShiftManager field was left empty in the inspector, find it in the scene instead
        if (shiftManager == null)
        {
            shiftManager = FindFirstObjectByType<ShiftManager>();
        }

        foreach (Order order in orders)
        {
            // Bonus patience from a good grade last shift (added before the timer fills, so it's part of their full patience)
            order.patienceSeconds += ShiftProgress.BonusPatience;
            order.StartTimer();
        }
    }

    /* Void Update Method:
     * ~ Runs every frame
     * ~ Counts down every waiting customer's patience, and gives a strike when one gives up
     */
    private void Update()
    {
        // Shift's over: stop ticking patience entirely, so moods don't keep changing behind the game over screen
        if (shiftManager != null && shiftManager.IsShiftOver)
        {
            return;
        }

        // Shift hasn't started yet: Carrot is still at the post office, so nobody's patience counts down
        if (!patienceRunning)
        {
            return;
        }

        foreach (Order order in orders)
        {
            // Delivered customers are done, so their timer stops
            if (deliveredOrders.Contains(order))
            {
                continue;
            }

            CustomerMood moodBefore = order.mood;
            order.Tick(Time.deltaTime);

            // A customer who just ran out of patience counts as a strike (a late order, per the GDD)
            if (moodBefore != CustomerMood.Gone && order.mood == CustomerMood.Gone)
            {
                if (shiftManager != null)
                {
                    shiftManager.AddStrike();
                }
            }
        }

        // Nothing left to deliver and the shift didn't already end in strikes: wrap it up instead of
        // ticking an empty shift down to zero (AllDelivered is handled separately, as an instant win)
        if (!AllDelivered && AllResolved && shiftManager != null && !shiftManager.IsShiftOver)
        {
            shiftManager.EndShiftNoOrdersLeft();
        }
    }

    /* Public GetOrders Method:
     * ~ Returns our list of orders for the shift
     */
    public List<Order> GetOrders()
    {
        return orders;
    }

    /* Public GetOrderForHouse Method:
     * ~ Other scripts (like DeliveryZone) call this to ask which order belongs to a house
     * ~ Returns the matching order, or null if the parcels haven't been picked up yet, that house has no order,
     *   it's already delivered, or the customer is Gone
     */
    public Order GetOrderForHouse(string houseName)
    {
        // Carrot hasn't picked up the parcels yet, so there is nothing to deliver
        if (!parcelsCollected)
        {
            return null;
        }

        // Checks each order in the list one at a time
        foreach (Order order in orders)
        {
            // If this order's house matches, it isn't delivered yet, and the customer is still waiting, hand it back
            if (order.houseName == houseName && !deliveredOrders.Contains(order) && order.mood != CustomerMood.Gone)
            {
                return order;
            }
        }

        // No order matched this house
        return null;
    }

    /* Public CollectParcels Method:
     * ~ Called by the PostOffice when Carrot presses Interact at the counter
     * ~ Marks the parcels as picked up, so houses can now accept deliveries
     */
    public void CollectParcels()
    {
        parcelsCollected = true;
    }

    /* Public StartPatience Method:
     * ~ Called by the ShiftManager when the shift starts (Carrot leaves the post office)
     * ~ Starts every customer's patience counting down
     */
    public void StartPatience()
    {
        patienceRunning = true;
    }

    /* Private GetDeliveryPoints Method:
    * ~ Calculates delivery points based on customer mood
    */
    private int GetDeliveryPoints(CustomerMood mood)
    {
        switch (mood)
        {
            case CustomerMood.Happy:
                return 20;

            case CustomerMood.Impatient:
                return 15;

            case CustomerMood.Angry:
                return 5;

            default:
                return 0;
        }
    }

    /* Public CompleteOrder Method:
     * ~ Called by HandheldPackage once the correct package has been confirmed
     * ~ Marks the order delivered so it can't be redelivered, and adds its points to the score
     */
    public void CompleteOrder(Order order)
    {
        // Updated so that customers that are Gone cannot receive deliveries.
        if (order == null || deliveredOrders.Contains(order) || order.mood == CustomerMood.Gone)
        {
            return;
        }

        // Calculate points from the customer's mood at delivery
        int earnedPoints = GetDeliveryPoints(order.mood);

        // Mark the order as delivered
        deliveredOrders.Add(order);

        // Add the earned points to the shift score
        Score += earnedPoints;

        Debug.Log("Delivered to " + order.customerName + " (" + order.mood + ", +" + earnedPoints + " pts, score: " + Score + ")");

        // Lets the customer's bubble show the delivered face
        if (OrderDelivered != null)
        {
            OrderDelivered(order);
        }
    }

    /* Public ReportWrongPick Method:
     * ~ Called by HandheldPackage when the wrong package is confirmed at a door
     * ~ Lets the customer's bubble react, so the wrong pick reads in the world, not just on the handheld
     */
    public void ReportWrongPick(Order order)
    {
        if (order == null)
        {
            return;
        }

        Debug.Log(order.customerName + " got the wrong package");

        if (WrongPick != null)
        {
            WrongPick(order);
        }
    }
}
