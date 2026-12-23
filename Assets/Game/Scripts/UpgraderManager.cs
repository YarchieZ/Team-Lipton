using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpgraderManager : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private Button unlockButton;
    [SerializeField] private GameObject lockPanel;
    [SerializeField] private int cost;
    [SerializeField] private TextMeshProUGUI costText;

    public bool Locked => lockPanel.activeSelf;

    private void OnEnable()
    {
        if (!Locked) return;
        costText.text = "Unlock   " + UImanager.Number(cost);
        unlockButton.onClick.AddListener(Unlock);
        resourceManager.BalanceChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        UImanager.SetAvailable(unlockButton, costText, resourceManager.CanSpend(cost));
    }

    public void Unlock()
    {
        if (!Locked || !resourceManager.TrySpend(cost)) return;
        lockPanel.SetActive(false);
        Unsubscribe();
        GetComponentInChildren<UnitBuy>(true).Refresh();
    }

    private void Unsubscribe()
    {
        resourceManager.BalanceChanged -= Refresh;
        unlockButton.onClick.RemoveListener(Unlock);
    }

    private void OnDisable() => Unsubscribe();
}
