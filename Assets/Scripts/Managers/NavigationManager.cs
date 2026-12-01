using UnityEngine;

public class NavigationManager : MonoBehaviour
{
    private UI_NavigationItem _currentActive;
    public static NavigationManager Instance;

    void Awake()
    {
        Instance = this;
    }

    public void OnNavItemClicked(UI_NavigationItem clicked)
    {
        // Deactivate previous
        if (_currentActive != null && _currentActive != clicked)
            _currentActive._scaleUI.StopScaling();

        // Activate new one
        _currentActive = clicked;
        _currentActive._scaleUI.StartScaling();
    }
}
