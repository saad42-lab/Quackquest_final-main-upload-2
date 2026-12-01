using System.Collections;
using Cysharp.Threading.Tasks;
using DashingDuck;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class CustomIconMarker : MonoBehaviour
{
    [SerializeField] private Image _iconImage;
    [SerializeField] private Image _shadowImg;
    [SerializeField] private UI_CustomIconMarkerHint _customIconMarkerHintUI;
    [SerializeField] private UI_CustomIconMarkerDetail _customIconMarkerDetailUI;
    [SerializeField] private Button _btn;

    [SerializeField] private Animator _mainAnim;
    [SerializeField] private Animator _shadowAnim;

    public UnityEvent<CustomIconInfo> OnCustomIconClick;

    /// <summary>Called right after this marker opens its detail popup (used to add the landmark button).</summary>
    public System.Action<CustomIconInfo, UI_CustomIconMarkerDetail> OnDetailShown;


    // a speical icon for long click made for admin so when its invoked we can remove the icon from the backend as well
    public UnityEvent<CustomIconInfo> OnLongPressCustomIcon;

    [SerializeField] private CustomIconInfo _customIconInfo;
    public CustomIconInfo Info => _customIconInfo;
    private Camera _mainCamera;
    private bool _isVisible = false;

    private void Start()
    {
        _mainCamera = Camera.main;
        StartCoroutine(CheckVisibility());
    }

    private IEnumerator CheckVisibility()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.1f); // check every 0.1s

            bool visibleNow = IsVisibleFromCamera();

            if (visibleNow && !_isVisible)
            {
                _isVisible = true;
                OnBecameVisibleUI();
            }
            else if (!visibleNow && _isVisible)
            {
                _isVisible = false;
                OnBecameInvisibleUI();
            }
        }
    }

    private bool IsVisibleFromCamera()
    {
        if (_mainCamera == null) return false;

        Vector3 screenPoint = _mainCamera.WorldToViewportPoint(transform.position);
        return screenPoint.z > 0 &&
               screenPoint.x > 0 && screenPoint.x < 1 &&
               screenPoint.y > 0 && screenPoint.y < 1;
    }

    private void OnBecameVisibleUI()
    {
        StartCoroutine(ShowWithDelay());
    }

    private IEnumerator ShowWithDelay()
    {
        yield return new WaitForSeconds(0.5f); // adjust delay as needed

        // The client doesn't want any hint bubbles now
        //_customIconMarkerHintUI.SetUI_CustomIcoMarkerHint(_customIconInfo, true);
    }

    private void OnBecameInvisibleUI()
    {
        // The client doesn't want any hint bubbles now                  
        //_customIconMarkerHintUI.SetUI_CustomIcoMarkerHint(null, false);
    }

    public void OnCustomIconClickBtn()
    {
        //if (_isAdmin && (_timer >= _maxTimeForDeletionTrigger)) return;
        if (_customIconInfo.IsStatic) return;

        // the popup made in the scene Hierarchy ([LandmarkPopupCanvas]) is used when it exists
        var popupScreen = LandmarkPopupScreen.Instance;
        var scenePopup = popupScreen != null ? popupScreen.Popup : null;
        if (scenePopup != null)
        {
            popupScreen.ShowCanvas(); // canvas is off until a landmark is clicked
            scenePopup.SetUI_CustomIcoMarkerDetail(_customIconInfo, true);
            OnDetailShown?.Invoke(_customIconInfo, scenePopup);
            return;
        }

        // no scene popup (e.g. other scenes): old behaviour, the marker's own popup is moved onto the screen
        MovePopupToScreen();
        _customIconMarkerDetailUI.SetUI_CustomIcoMarkerDetail(_customIconInfo, true);
        OnDetailShown?.Invoke(_customIconInfo, _customIconMarkerDetailUI);

        // This old code was being used from the manager side but now totally shifted to this independant Custom Icon Marker
    
        //OnCustomIconClick?.Invoke(_customIconInfo);
    }

    // ───────────── Landmark popup on the screen (not tiny on the map) ─────────────

    [Tooltip("Size of the landmark popup on the screen (like the Loading popup)")]
    [SerializeField] private float _popupScreenScale = 1.89f;

    private static Canvas s_popupCanvas;
    private RectTransform _popupHolder;

    /// <summary>
    /// The popup (duck + note) lives on the marker in the 3D map. Like the Loading popup, it is shown
    /// in the middle of the screen with a dark panel behind it: the first time it opens it is moved
    /// onto a full-screen canvas.
    /// </summary>
    private void MovePopupToScreen()
    {
        if (_popupHolder != null || _customIconMarkerDetailUI == null) return;

        if (s_popupCanvas == null)
        {
            var canvasGo = new GameObject("[LandmarkPopupCanvas]");
            s_popupCanvas = canvasGo.AddComponent<Canvas>();
            s_popupCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            s_popupCanvas.sortingOrder = 400;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2338);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
        }

        // holder sets the size; the popup's own open/close animation keeps working inside it
        var holderGo = new GameObject("LandmarkPopup_" + name, typeof(RectTransform));
        _popupHolder = (RectTransform)holderGo.transform;
        _popupHolder.SetParent(s_popupCanvas.transform, false);
        _popupHolder.anchorMin = _popupHolder.anchorMax = new Vector2(0.5f, 0.5f);
        _popupHolder.pivot = new Vector2(0.5f, 0.5f);
        _popupHolder.anchoredPosition = Vector2.zero;
        _popupHolder.sizeDelta = Vector2.zero;
        _popupHolder.localScale = Vector3.one * _popupScreenScale;

        var popupRt = (RectTransform)_customIconMarkerDetailUI.transform;
        popupRt.SetParent(_popupHolder, false);
        popupRt.anchorMin = popupRt.anchorMax = new Vector2(0.5f, 0.5f);
        popupRt.anchoredPosition = new Vector2(-5f, -9f); // centres duck + note + buttons on the screen
        popupRt.localRotation = Quaternion.identity;
        var p = popupRt.localPosition;
        popupRt.localPosition = new Vector3(p.x, p.y, 0f);
    }

    private void OnDestroy()
    {
        // the popup was moved off the marker, so remove it together with the marker
        if (_popupHolder != null) Destroy(_popupHolder.gameObject);
    }

    private void OnDisable()
    {
        OnCustomIconClick.RemoveAllListeners();
        StopAllCoroutines();
    }

    public void SetCustomIconMarker(CustomIconInfo info)
    {
        _customIconInfo = info;

        // set static information
        _mainAnim.enabled = _shadowAnim.enabled = !info.IsStatic;

        ApplyAdminMapIconStyle();
    }

    /// <summary>
    /// Shared look for every admin-uploaded map image:
    /// readable size + ground shadow so it feels planted on the map.
    /// </summary>
    void ApplyAdminMapIconStyle()
    {
        transform.localScale = Vector3.one * 0.28f; // landmark icon size on the map (was 0.37)
        transform.localRotation = Quaternion.Euler(30f, 0f, 0f);

        if (_iconImage != null)
        {
            var rt = _iconImage.rectTransform;
            rt.sizeDelta = new Vector2(100f, 100f);
            rt.localScale = Vector3.one * 1.55f;
            rt.anchoredPosition = new Vector2(0f, 22f);
            rt.localPosition = new Vector3(0f, 22f, -28f);
            _iconImage.preserveAspect = true;
        }

        // Ground contact shadow — depth / “sitting on map” feel
        if (_shadowImg != null)
        {
            _shadowImg.gameObject.SetActive(true);
            _shadowImg.enabled = true;
            var srt = _shadowImg.rectTransform;
            srt.sizeDelta = new Vector2(90f, 36f);
            srt.localScale = new Vector3(1.55f, 0.5f, 1f);
            srt.anchoredPosition = new Vector2(2f, -6f);
            srt.localPosition = new Vector3(2f, -6f, -8f);
            srt.localRotation = Quaternion.Euler(55f, 0f, 0f);
            var c = _shadowImg.color;
            c.r = 0f;
            c.g = 0f;
            c.b = 0f;
            c.a = 0.4f;
            _shadowImg.color = c;
        }
    }

    public async void SetImage(Texture2D texture)
    {
        _shadowImg.enabled = _iconImage.enabled = false;
        _iconImage.sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f)
        );

        _shadowImg.sprite = _iconImage.sprite;

        await UniTask.WaitForSeconds(1.5f);

        _shadowImg.enabled = _iconImage.enabled = true;
        ApplyAdminMapIconStyle();
    }


    // especially for adminds

    [SerializeField] bool _isAdmin = false;

    [SerializeField] float _maxTimeForDeletionTrigger = 2.0f;
    private float _timer = 0.0f;

    public void SetIsAdmin(bool isAdmin)
    {
        _isAdmin = isAdmin;
    }



    public void OnPointerDown()
    {
        if (_isAdmin == false) return;

        _timer = Time.time;
    }

    public void OnPointerUp()
    {
        if (_isAdmin == false) return;

        float pointerUpTime = Time.time - _timer;

        Debug.Log($"Pointer up time {pointerUpTime}");

        if (pointerUpTime >= _maxTimeForDeletionTrigger)
        {
            // invoke the deletion event
            OnLongPressCustomIcon?.Invoke(_customIconInfo);
        }

    }
}
