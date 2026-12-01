using UnityEngine;
using UnityEngine.EventSystems;

public class ClosePanelOnClickOutside : MonoBehaviour
{
    public GameObject infoPanel; // Assign your Info Panel here

    void Update()
    {
        if (infoPanel.activeSelf && Input.GetMouseButtonDown(0))
        {
            // Check if clicked on a UI element
            if (!EventSystem.current.IsPointerOverGameObject())
            {
                infoPanel.SetActive(false);
            }
        }
    }
}
