using System.Reflection.Metadata.Ecma335;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class MoneyClicker : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private int incomePerClick = 1;
    [SerializeField] private float strength;
    [SerializeField] private Ease ease;
    [SerializeField] private float duration;
    [SerializeField] private AnimationCurve curve;
    private Button button;
    private RectTransform rectTransform;
    private bool canClick = true;

    private void Awake()
    {
        rectTransform  = GetComponent<RectTransform>();
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (button != null)
        {
            button.onClick.AddListener(Clicker);
        }
    }

    private void Clicker()
    {
        if (!canClick) return;
        canClick = false;
        rectTransform.DOPunchScale(Vector3.one * strength, duration, 1).SetEase(curve).OnComplete(() => canClick = true);
        resourceManager.AddResource(ResourceType.Money, incomePerClick);
    }

    public void ChangeIncome(int addedIncome)
    {
        incomePerClick += addedIncome;
    }

    private void OnDisable()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(Clicker);
        }
    }
}
