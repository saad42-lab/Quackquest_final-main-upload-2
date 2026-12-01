using DashingDuck.Enums;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class UI_TimeContent : MonoBehaviour
{
    [SerializeField] Button _btn;
    public TMP_Text ContentText;
    public GraphType CurrentGraphType;


    public Action<string, GraphType> ClickEvent;


    void Start()
    {
        _btn.onClick.RemoveAllListeners();
        _btn.onClick.AddListener(() => ClickEvent?.Invoke(ContentText.text, CurrentGraphType));

        ContentText.text = TestValue;
    }


    [Header("Test value")]
    public string TestValue;


    [ContextMenu("Set value")]
    void Test()
    {
        ContentText.text = TestValue;
    }
}
