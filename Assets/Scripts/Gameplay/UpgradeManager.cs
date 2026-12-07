using UnityEngine;

/// <summary>
/// The things you can buy at the shop desk during the prep phase.
/// Purchases last until you restart the game.
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    public const int BasePlates = 4;
    public const int MaxTables = 2;
    public const int MaxPlatePacks = 3;
    public const int TablePrice = 30;
    public const int PlatePackPrice = 15;
    public const int QuickHandsPrice = 50;

    // Assigned by CafeBootstrap
    public GameObject[][] extraTableGroups;
    public PlateStack plateStack;
    public ApplianceStation[] appliances;

    public int tablesBought;
    public int platePacksBought;
    public bool quickHands;

    public void ResetAll()
    {
        tablesBought = 0;
        platePacksBought = 0;
        quickHands = false;
        Apply();
    }

    /// <summary>Makes the world match what has been bought.</summary>
    public void Apply()
    {
        if (extraTableGroups != null)
        {
            for (int i = 0; i < extraTableGroups.Length; i++)
            {
                if (extraTableGroups[i] == null) continue;
                foreach (GameObject go in extraTableGroups[i])
                    if (go != null) go.SetActive(i < tablesBought);
            }
        }

        if (plateStack != null) plateStack.startPlates = BasePlates + 2 * platePacksBought;

        float multiplier = quickHands ? 0.7f : 1f;
        if (appliances != null)
            foreach (ApplianceStation a in appliances)
                if (a != null) a.speedMultiplier = multiplier;
    }

    public string GetOfferLabel(int index)
    {
        switch (index)
        {
            case 0:
                return tablesBought >= MaxTables
                    ? "1.  Extra Table  -  SOLD OUT"
                    : $"1.  Extra Table  -  ${TablePrice}   ({tablesBought}/{MaxTables})";
            case 1:
                return platePacksBought >= MaxPlatePacks
                    ? "2.  Extra Plates  -  SOLD OUT"
                    : $"2.  Extra Plates (+2)  -  ${PlatePackPrice}   ({platePacksBought}/{MaxPlatePacks})";
            case 2:
                return quickHands
                    ? "3.  Quick Hands  -  SOLD OUT"
                    : $"3.  Quick Hands (appliances 30% faster)  -  ${QuickHandsPrice}";
            default:
                return "";
        }
    }

    public bool TryBuy(int index, GameManager gm, out string message)
    {
        switch (index)
        {
            case 0:
                if (tablesBought >= MaxTables) { message = "You already own every table."; return false; }
                if (!gm.TrySpend(TablePrice)) { message = "Not enough money."; return false; }
                tablesBought++;
                Apply();
                message = "Bought an extra table!";
                return true;

            case 1:
                if (platePacksBought >= MaxPlatePacks) { message = "You can't carry more plates."; return false; }
                if (!gm.TrySpend(PlatePackPrice)) { message = "Not enough money."; return false; }
                platePacksBought++;
                Apply();
                if (plateStack != null) plateStack.ResetStation(); // refresh the stack count
                message = "Bought 2 more plates!";
                return true;

            case 2:
                if (quickHands) { message = "You already have Quick Hands."; return false; }
                if (!gm.TrySpend(QuickHandsPrice)) { message = "Not enough money."; return false; }
                quickHands = true;
                Apply();
                message = "Appliances now work faster!";
                return true;

            default:
                message = "";
                return false;
        }
    }
}
