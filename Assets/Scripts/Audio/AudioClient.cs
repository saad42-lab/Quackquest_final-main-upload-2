using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TeaSort
{
    public class AudioClient : MonoBehaviour
    {
        [Tooltip("For example: SFXVolume, MusicVolume")]
        public string AudioClientName = ""; // Do NOT use "MasterVolume" here!

        private AudioSource _audioSource;

        public bool CanAffectAudio = true;


        private void Awake()
        {
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnSceneChanged(Scene scene1, Scene scene2)
        {
            CanAffectAudio = scene2.name != "GameplayScene";
        }


        private void Start()
        {
            _audioSource = GetComponent<AudioSource>();
            InvokeRepeating(nameof(KeepUpdatingVolume), 0.25f, 0.25f);
        }

        private void KeepUpdatingVolume()
        {
            float volumeValue = PlayerPrefs.HasKey(AudioClientName) ? PlayerPrefs.GetFloat(AudioClientName) : .25f;

            // now keep applying the volume to this audio source
            _audioSource.volume = volumeValue;
        }
    }
}