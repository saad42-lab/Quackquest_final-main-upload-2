using UnityEngine;
using System;
using UnityEngine.UI;
using AppleAuthSample;
using UnityEngine.SceneManagement;


namespace DashingDuck.UI
{
    public class UI_Settings : MonoBehaviour
    {
        [SerializeField] private GameObject _settingsContent;//
        [SerializeField] private UI_Scale _scaleUI;
        public Button MainMenuBtn;

        void Start()
        {
            MainMenuBtn.onClick.AddListener(() =>
            {
                SceneManager.LoadScene(0);
            });
        }
        public void EnableSettings()
        {
            _scaleUI.StartScaling();
        }

        public void DisableSettings()
        {
            _scaleUI.StopScaling();
        }


        void OnDisable()
        {
            UnSubscribe();
        }

        void OnDestroy()
        {
            UnSubscribe();
        }


        void UnSubscribe()
        {
            MainMenuBtn.onClick.RemoveAllListeners();
        }
    }
}