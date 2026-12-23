using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClickUpgrade : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private MoneyClicker moneyClicker;
    [SerializeField] private int cost;
    [SerializeField] private int addedIncome;
    [SerializeField] private TextMeshProUGUI costText;
    private Button upgradeButton;
    private int purchases;

    private int Price => (int)System.Math.Min(int.MaxValue, (long)cost * (purchases + 1));

    private void OnEnable()
    {
        upgradeButton = GetComponent<Button>();
        upgradeButton.onClick.AddListener(BuyClickUpgrade);
        resourceManager.BalanceChanged += Refresh;
        Refresh();
    }

    public void BuyClickUpgrade()
    {
        if (!resourceManager.TrySpend(Price)) return;
        moneyClicker.ChangeIncome(addedIncome);
        purchases++;
        Refresh();
    }

    private void Refresh()
    {
        costText.text = "Upgrade\n" + UImanager.Number(Price);
        UImanager.SetAvailable(upgradeButton, costText, resourceManager.CanSpend(Price));
    }

    private void OnDisable()
    {
        resourceManager.BalanceChanged -= Refresh;
        upgradeButton.onClick.RemoveListener(BuyClickUpgrade);
    }
}
