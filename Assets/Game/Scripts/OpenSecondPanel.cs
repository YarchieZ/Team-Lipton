using UnityEngine;
using UnityEngine.UI;

public class OpenSecondPanel : MonoBehaviour
{
    private Button btn;
    [SerializeField] private GameObject currentPanel;
    [SerializeField] private GameObject panel1;
    [SerializeField] private GameObject panel2;

    private void Start()
    {
        btn = gameObject.GetComponent<Button>();
    }

    private void Update()
    {
        if (currentPanel.activeInHierarchy || panel1.activeInHierarchy || panel2.activeInHierarchy)
        {
            btn.interactable = false;
        }
        else if (currentPanel.activeInHierarchy == false
                 || panel1.activeInHierarchy == false
                 || panel2.activeInHierarchy == false)
        {
            btn.interactable = true;
        }
    }
    
}
