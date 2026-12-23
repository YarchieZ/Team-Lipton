using UnityEngine;
using UnityEngine.UI;

public class ChangePanel : MonoBehaviour
{
    [SerializeField] private GameObject currentPanel;
    [SerializeField] private GameObject newPanel;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnPanelChange);
    }

    private void OnPanelChange()
    {
        if (currentPanel) currentPanel.SetActive(false);
        if (newPanel) newPanel.SetActive(true);
    }

    private void OnDestroy()
    {
        if (button) button.onClick.RemoveListener(OnPanelChange);
    }
}
