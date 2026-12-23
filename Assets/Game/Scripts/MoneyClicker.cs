using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MoneyClicker : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private AttackManager attacks;
    [SerializeField] private TMP_Text incomeText;
    [SerializeField] private int incomePerClick = 1;
    [SerializeField] private float strength;
    [SerializeField] private float duration;
    [SerializeField] private AnimationCurve curve;
    private Button button;
    private Tween punch;
    private Vector3 restScale;

    private void Awake()
    {
        button = GetComponent<Button>();
        restScale = transform.localScale;
        ChangeIncome(0);
    }

    private void OnEnable() => button.onClick.AddListener(Clicker);

    private void Clicker()
    {
        if (punch != null || attacks.Paused) return;
        attacks.Begin();
        punch = transform.DOPunchScale(Vector3.one * strength, duration, 1)
            .SetEase(curve).OnKill(() => punch = null);
        resourceManager.AddResource(ResourceType.Money, incomePerClick);
    }

    public void ChangeIncome(int addedIncome)
    {
        incomePerClick = (int)System.Math.Min((long)incomePerClick + addedIncome, int.MaxValue);
        incomeText.text = "+" + UImanager.Number(incomePerClick) + " / click";
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(Clicker);
        punch?.Kill();
        transform.localScale = restScale;
    }
}
