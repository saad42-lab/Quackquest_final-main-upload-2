using UnityEngine;

namespace DashingDuck
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance;

        public AudioSource[] AllBackgroundMusic;

        void Awake()
        {
            // Check if an instance of AudioManager already exists
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject); // Prevent the AudioManager from being destroyed when loading new scenes
            }
            else
            {
                Destroy(gameObject); // Destroy this instance if one already exists
            }
        }

        void Start()
        {
            // Play a random music track at the start
            var musicToPlay = AllBackgroundMusic[UnityEngine.Random.Range(0, AllBackgroundMusic.Length)];
            musicToPlay.Play();
        }
    }
}
