using UnityEngine;

namespace Gossnab
{
    [CreateAssetMenu(fileName = "GossnabAudioLibrary", menuName = "Gossnab/Audio Library")]
    public class GossnabAudioLibrary : ScriptableObject
    {
        public AudioClip mainMenu;
        public AudioClip[] startGameMusic;
        public AudioClip[] gameplayMusic;
        public AudioClip[] endGameMusic;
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
        public AudioClip scan;
        public AudioClip alert;
        public AudioClip newPackage;
        public AudioClip newPremiumPackage;
        public AudioClip newPvzPackage;
        public AudioClip[] sleepSounds;
    }
}
