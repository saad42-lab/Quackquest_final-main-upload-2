using DashingDuck.UI;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The landmark popup (duck + note + buttons) that lives in the scene Hierarchy under [LandmarkPopupCanvas].
/// Edit it freely in the Editor; every landmark marker opens this one popup.
/// The canvas is turned off in the scene: it is turned on when a landmark is clicked
/// and turned off again once the popup has closed.
/// Responsive: the popup keeps the size it has in the Editor, and is only made smaller (as one piece,
/// so text, images, buttons and spacing keep their proportions) when a screen is too narrow or too short
/// for it. It always stays centred inside the screen's safe area (notches / rounded corners).
/// </summary>
public class LandmarkPopupScreen : MonoBehaviour
{
    private static LandmarkPopupScreen s_instance;

    /// <summary>The scene popup canvas, also found while it is turned off.</summary>
    public static LandmarkPopupScreen Instance
    {
        get
        {
            if (s_instance == null)
            {
                var found = FindObjectsByType<LandmarkPopupScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (found.Length > 0) s_instance = found[0];
            }
            return s_instance;
        }
    }

    [SerializeField] private UI_CustomIconMarkerDetail _popup;
    public UI_CustomIconMarkerDetail Popup => _popup;

    [Header("Responsive")]
    [Tooltip("Free space kept around the popup on each side of the screen (part of the safe area).")]
    [Range(0f, 0.2f)]
    [SerializeField] private float _screenMargin = 0.04f;

    private bool _wasOpen;

    private RectTransform _holder;      // the popup's parent (LandmarkPopup)
    private float _designScale = 1f;    // holder scale set in the Editor
    private Vector2 _designPos;         // holder position set in the Editor
    private Vector2Int _lastScreen;
    private Rect _lastSafeArea;

    private void Awake()
    {
        s_instance = this;

        if (_popup != null)
        {
            _holder = _popup.transform.parent as RectTransform;
            if (_holder != null)
            {
                _designScale = _holder.localScale.x;
                _designPos = _holder.anchoredPosition;
            }

            // visible in the Editor for editing, closed when it first turns on (then opens with its scale animation)
            var scaleUI = _popup.GetComponent<UI_Scale>();
            if (scaleUI != null) _popup.transform.localScale = scaleUI.scaleDown;
        }
    }

    /// <summary>Turns the canvas on so the popup can open.</summary>
    public void ShowCanvas()
    {
        _wasOpen = false;
        gameObject.SetActive(true);
        FitToScreen();
    }

    private void Update()
    {
        if (_popup == null) return;

        // screen rotated / resized (also split screen, foldables)
        if (_lastScreen.x != Screen.width || _lastScreen.y != Screen.height || _lastSafeArea != Screen.safeArea)
            FitToScreen();

        // once the popup has opened and then shrunk back to nothing (closed), turn the canvas off again
        float s = _popup.transform.localScale.x;
        if (s > 0.05f) _wasOpen = true;
        else if (_wasOpen && s <= 0.001f)
        {
            _wasOpen = false;
            gameObject.SetActive(false);
        }
    }

    /// <summary>Sizes and centres the popup for the current screen.</summary>
    private void FitToScreen()
    {
        _lastScreen = new Vector2Int(Screen.width, Screen.height);
        _lastSafeArea = Screen.safeArea;
        if (_holder == null || _popup == null || Screen.width <= 0 || Screen.height <= 0) return;

        Canvas.ForceUpdateCanvases();
        var canvasRt = (RectTransform)transform;
        Vector2 canvasSize = canvasRt.rect.size;
        if (canvasSize.x <= 0f || canvasSize.y <= 0f) return;

        // safe area in canvas units
        Rect safe = Screen.safeArea;
        float toCanvasX = canvasSize.x / Screen.width;
        float toCanvasY = canvasSize.y / Screen.height;
        float availW = safe.width * toCanvasX * (1f - 2f * _screenMargin);
        float availH = safe.height * toCanvasY * (1f - 2f * _screenMargin);

        // size of the open popup (duck + note + buttons) at the Editor scale
        if (!MeasureOpenPopup(out Vector2 size)) return;
        float w = size.x * _designScale;
        float h = size.y * _designScale;

        // never bigger than designed; smaller only when it doesn't fit
        float fit = 1f;
        if (w > availW) fit = Mathf.Min(fit, availW / w);
        if (h > availH) fit = Mathf.Min(fit, availH / h);
        _holder.localScale = Vector3.one * (_designScale * fit);

        // centre of the safe area (relative to the screen centre), plus the Editor offset
        Vector2 safeCentre = new Vector2(
            (safe.center.x - Screen.width * 0.5f) * toCanvasX,
            (safe.center.y - Screen.height * 0.5f) * toCanvasY);
        _holder.anchoredPosition = _designPos * fit + safeCentre;
    }

    /// <summary>
    /// Width/height (in the holder's units) of everything visible in the popup when it is open.
    /// Measured from the transforms, so it works while the popup is still closed (scale 0).
    /// The full-screen dim panel behind the popup is left out.
    /// </summary>
    private bool MeasureOpenPopup(out Vector2 size)
    {
        size = Vector2.zero;
        Transform popupT = _popup.transform;
        var scaleUI = _popup.GetComponent<UI_Scale>();
        Vector3 open = scaleUI != null ? scaleUI.scaleUp : popupT.localScale;
        Matrix4x4 popupOpen = Matrix4x4.TRS(popupT.localPosition, popupT.localRotation, open);

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        bool any = false;
        var corners = new Vector3[4];

        foreach (var g in _popup.GetComponentsInChildren<Graphic>(false))
        {
            if (!g.enabled) continue;
            RectTransform rt = g.rectTransform;

            // popup-space matrix of this graphic (skip the huge dim background)
            Matrix4x4 m = Matrix4x4.identity;
            Transform t = rt;
            bool skip = false;
            while (t != null && t != popupT)
            {
                if (Mathf.Abs(t.localScale.x) > 1000f) { skip = true; break; }
                m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
                t = t.parent;
            }
            if (skip || t == null) continue;
            m = popupOpen * m;

            Rect r = rt.rect;
            corners[0] = new Vector3(r.xMin, r.yMin);
            corners[1] = new Vector3(r.xMin, r.yMax);
            corners[2] = new Vector3(r.xMax, r.yMax);
            corners[3] = new Vector3(r.xMax, r.yMin);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(corners[i]);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            any = true;
        }

        if (!any) return false;
        size = max - min;
        return size.x > 0f && size.y > 0f;
    }

    private void OnDestroy()
    {
        if (s_instance == this) s_instance = null;
    }
}
