using DashingDuck;
using UnityEngine;
using UnityEngine.UI;

namespace TeaSort
{
    public class AudioHost : MonoBehaviour
    {
        public string AudioHostName;

        private bool _isAdjusting = false;

        private void Start()
        {
            CheckForIfAudioHostDataExists();
        }

        /// <summary>
        /// This checks the data for the audio if exists otherwise, the default slider value is .25f;
        /// </summary>
        void CheckForIfAudioHostDataExists()
        {
            var slider = GetComponent<Slider>();
            slider.value = PlayerPrefs.HasKey(AudioHostName) ? PlayerPrefs.GetFloat(AudioHostName) : .25f;
        }

        public void OnAudioSliderChange(float value)
        {
            PlayerPrefs.SetFloat(AudioHostName, value);
            PlayerPrefs.Save();
            KeepCameraInCheckWhileAdjustingAudio();

            Invoke(nameof(ResetCamera), 1.5f);
        }

        void KeepCameraInCheckWhileAdjustingAudio()
        {
            if (Camera.main.TryGetComponent<MapCamera>(out var mapCamera))
            {
                mapCamera.enabled = false;
            }
        }

        void ResetCamera()
        {
            if (Camera.main.TryGetComponent<MapCamera>(out var mapCamera))
            {
                mapCamera.enabled = true;
            }
        }
    }
}