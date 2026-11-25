using UnityEngine;

namespace Gossnab
{
    [CreateAssetMenu(fileName = "GossnabAudioLibrary", menuName = "Gossnab/Audio Library")]
    public class GossnabAudioLibrary : ScriptableObject
    {
        public AudioClip mainMenu;
        public AudioClip[] gameplayMusic;
        public AudioClip win;
        public AudioClip lose;
        public AudioClip[] footsteps;
        public AudioClip[] uiClicks;
        public AudioClip delivered;
        public AudioClip penalty;
        public AudioClip packageHitLow;
        public AudioClip packageHitMedium;
        public AudioClip packageHitHard;
        public AudioClip glassBreak;
        public AudioClip shopOpen;
        public AudioClip shopBuy;
        public AudioClip alert;
        public AudioClip[] sleepSounds;
    }
}
