using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitBuy : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private ResourceType resourceType;
    [SerializeField] private int cost;
    [SerializeField] private int upgradeCost;
    [SerializeField] private UpgraderManager unlock;
    [SerializeField] private Button upgradeButton;
    [SerializeField] private TMP_Text buyText, upgradeText, levelText, outputText;
    private Button buyButton;

    private int Level => resourceManager.GetLevel(resourceType);
    private int Amount => resourceManager.GetResource(resourceType);
    private int UpgradePrice => (int)System.Math.Min(int.MaxValue, (long)upgradeCost * Level * Level);

    private void Awake() => buyButton = GetComponent<Button>();

    private void OnEnable()
    {
        buyButton.onClick.AddListener(OnBuy);
        upgradeButton.onClick.AddListener(OnUpgrade);
        resourceManager.Changed += Refresh;
        resourceManager.BalanceChanged += RefreshAvailability;
        Refresh();
    }

    public void Refresh()
    {
        if (unlock.Locked)
        {
            buyButton.interactable = upgradeButton.interactable = false;
            return;
        }
        bool factory = resourceType >= ResourceType.Factory1;
        levelText.text = $"Lv. {Level}   /   Owned {UImanager.Number(Amount)}";
        outputText.text = UImanager.Number(resourceManager.OutputPerUnit(resourceType)) +
            (factory ? " / sec each" : " AS each");
        buyText.text = "Buy   " + UImanager.Number(cost);
        upgradeText.text = "Upgrade   " + UImanager.Number(UpgradePrice);
        RefreshAvailability();
    }

    private void RefreshAvailability()
    {
        if (unlock.Locked) return;
        UImanager.SetAvailable(buyButton, buyText, resourceManager.CanSpend(cost));
        UImanager.SetAvailable(upgradeButton, upgradeText, Amount > 0 && resourceManager.CanSpend(UpgradePrice));
    }

    private void OnBuy()
    {
        if (!unlock.Locked && resourceManager.TrySpend(cost))
            resourceManager.AddResource(resourceType, 1);
    }

    private void OnUpgrade()
    {
        if (!unlock.Locked && Amount > 0 && resourceManager.TrySpend(UpgradePrice))
            resourceManager.AddLevel(resourceType, 1);
    }

    private void OnDisable()
    {
        resourceManager.Changed -= Refresh;
        resourceManager.BalanceChanged -= RefreshAvailability;
        buyButton.onClick.RemoveListener(OnBuy);
        upgradeButton.onClick.RemoveListener(OnUpgrade);
    }
}
