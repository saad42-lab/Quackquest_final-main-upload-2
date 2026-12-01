using DashingDuck;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopImageOnMap : MonoBehaviour, IPointerClickHandler
{
    private UI_Scale _scaleUI;
    public UI_Scale ScaleUI => _scaleUI;

    void Start()
    {
        _scaleUI = GetComponent<UI_Scale>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        CitySimulatorUIManager.Instance.OnNavItemClicked(this);
    }
}
