using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

[Serializable]
public class ResourceUI
{
    public ResourceType type;
    public string stringAmount;
    public string stringForce;
    public TextMeshProUGUI textAmount;
    public TextMeshProUGUI textForce;
}

public class UImanager : MonoBehaviour
{
    [SerializeField] private List<ResourceUI> units;
    [SerializeField] private TMP_Text money, strength;
    [SerializeField] private TMP_Text production;

    public static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public static void SetAvailable(UnityEngine.UI.Button button, TMP_Text label, bool available)
    {
        button.interactable = available;
        label.color = available ? new Color32(255, 239, 209, 255) : new Color32(189, 163, 152, 255);
    }

    public void SetMoney(int amount) => money.text = Number(amount);

    public void Refresh(ResourceManager resources)
    {
        foreach (var item in units)
        {
            if (item.textAmount)
                item.textAmount.text = item.stringAmount + Number(resources.GetResource(item.type));
            if (item.textForce)
                item.textForce.text = item.stringForce + Number(resources.GetForce(item.type));
        }
        strength.text = Number(resources.ArmyStrength);
        production.text = "+" + Number(resources.IncomePerSecond) + " / sec";
    }
}
