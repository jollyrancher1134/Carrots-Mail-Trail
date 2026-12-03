[System.Serializable]
public class Resident
{
    /* Resident data (filled in through the OrderManager inspector):
     * ~ One resident = one villager and the house they live in, they never move house
     * ~ Each shift picks some of them at random to be that shift's customers
     */
    // The villager's name, shown on the manifest, nameplate, map and report card
    public string customerName;
    // Which house they live in (must match the delivery zone's House Name exactly)
    public string houseName;
}
