using UnityEngine;

namespace Gossnab
{
    public class AudioManager : MonoBehaviour
    {
        private const string MusicPref = "gossnab_music_volume";
        private const string SfxPref = "gossnab_sfx_volume";

        private GossnabAudioLibrary _library;
        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _sleepSource;
        private int _lastGameplayTrack = -1;
        private AudioClip _currentMusic;
        private bool _gameplayMusicMode;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }

        public void Initialize()
        {
            _library = Resources.Load<GossnabAudioLibrary>("GossnabAudioLibrary");
            if (_library == null)
            {
                Debug.LogWarning("Gossnab: audio library not found. Rebuild runtime assets from the Gossnab menu.");
            }

            MusicVolume = PlayerPrefs.GetFloat(MusicPref, 0.58f);
            SfxVolume = PlayerPrefs.GetFloat(SfxPref, 0.82f);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.ignoreListenerPause = true;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.ignoreListenerPause = true;

            ApplyVolumes();
            PlayMenuMusic();
        }

        private void Update()
        {
            if (!_gameplayMusicMode || _musicSource == null || _library == null) return;
            if (!_musicSource.isPlaying)
            {
                PlayNextGameplayTrack();
            }
        }

        public void PlayMenuMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            PlayMusic(_library.mainMenu, true);
        }

        public void PlayGameplayMusic()
        {
            if (_library == null || _library.gameplayMusic == null || _library.gameplayMusic.Length == 0) return;
            _gameplayMusicMode = true;
            PlayNextGameplayTrack();
        }

        private void PlayNextGameplayTrack()
        {
            if (_library == null || _library.gameplayMusic == null || _library.gameplayMusic.Length == 0) return;
            int index = Random.Range(0, _library.gameplayMusic.Length);
            if (_library.gameplayMusic.Length > 1 && index == _lastGameplayTrack)
            {
                index = (index + 1) % _library.gameplayMusic.Length;
            }
            _lastGameplayTrack = index;
            PlayMusic(_library.gameplayMusic[index], false);
        }

        public void PlayWinMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            PlayMusic(_library.win, false);
        }

        public void PlayLoseMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            PlayMusic(_library.lose, false);
        }

        private void PlayMusic(AudioClip clip, bool loop)
        {
            if (clip == null) return;
            if (_currentMusic == clip && _musicSource.isPlaying && _musicSource.loop == loop) return;
            _currentMusic = clip;
            _musicSource.clip = clip;
            _musicSource.loop = loop;
            _musicSource.Play();
        }

        public void PlayUiClick()
        {
            PlayRandom(_library != null ? _library.uiClicks : null, 0.55f);
        }

        public void PlayFootstep()
        {
            PlayRandom(_library != null ? _library.footsteps : null, 0.42f);
        }

        public void PlayDelivery()
        {
            if (_library != null && _library.delivered != null)
            {
                _sfxSource.PlayOneShot(_library.delivered, SfxVolume * 0.95f);
            }
        }

        public void PlayPenalty()
        {
            if (_library != null && _library.penalty != null)
            {
                _sfxSource.PlayOneShot(_library.penalty, SfxVolume * 0.9f);
            }
        }

        public void PlayAlert()
        {
            if (_library != null && _library.alert != null)
            {
                _sfxSource.PlayOneShot(_library.alert, SfxVolume * 0.8f);
            }
        }

        public void PlayShopOpen()
        {
            if (_library != null && _library.shopOpen != null)
            {
                _sfxSource.PlayOneShot(_library.shopOpen, SfxVolume * 0.9f);
            }
        }

        public void PlayShopBuy()
        {
            if (_library != null && _library.shopBuy != null)
            {
                _sfxSource.PlayOneShot(_library.shopBuy, SfxVolume * 0.9f);
            }
        }

        public void PlayGlassBreak()
        {
            if (_library != null && _library.glassBreak != null)
            {
                _sfxSource.PlayOneShot(_library.glassBreak, SfxVolume);
            }
        }

        public void PlayPackageImpact(float impact, Vector3 position)
        {
            if (_library == null || _sfxSource == null || impact < 1.2f) return;
            AudioClip clip = impact < 3f ? _library.packageHitLow :
                impact < 6f ? _library.packageHitMedium : _library.packageHitHard;
            if (clip == null) return;
            float volume = Mathf.Clamp01(0.22f + impact / 18f) * SfxVolume;
            _sfxSource.PlayOneShot(clip, volume);
        }

        public void StartSleepAmbience(Vector3 position)
        {
            if (_library == null || _library.sleepSounds == null || _library.sleepSounds.Length == 0) return;
            var sleepGo = new GameObject("SLEEPING_COLLEAGUE_AUDIO");
            sleepGo.transform.SetParent(transform, false);
            sleepGo.transform.position = position;
            _sleepSource = sleepGo.AddComponent<AudioSource>();
            _sleepSource.clip = _library.sleepSounds[Random.Range(0, _library.sleepSounds.Length)];
            if (_sleepSource.clip == null) return;
            _sleepSource.loop = true;
            _sleepSource.playOnAwake = false;
            _sleepSource.spatialBlend = 1f;
            _sleepSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _sleepSource.minDistance = 1.5f;
            _sleepSource.maxDistance = 9f;
            _sleepSource.volume = 0.3f * SfxVolume;
            _sleepSource.Play();
        }

        private void PlayRandom(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0 || _sfxSource == null) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) _sfxSource.PlayOneShot(clip, SfxVolume * volume);
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicPref, MusicVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxPref, SfxVolume);
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (_musicSource != null) _musicSource.volume = MusicVolume * 0.75f;
            if (_sfxSource != null) _sfxSource.volume = SfxVolume;
            if (_sleepSource != null) _sleepSource.volume = SfxVolume * 0.3f;
        }
    }
}
