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
        private int _activePhase = -1;
        private int _playlistOverride = -1;
        private AudioClip _currentMusic;
        private bool _gameplayMusicMode;
        private bool _paused;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public int PlaylistOverride { get { return _playlistOverride; } }
        public string CurrentTrackName { get { return _currentMusic != null ? _currentMusic.name : "—"; } }
        public float CurrentTrackTime { get { return _musicSource != null && _musicSource.clip != null ? _musicSource.time : 0f; } }
        public float CurrentTrackLength { get { return _musicSource != null && _musicSource.clip != null ? _musicSource.clip.length : 0f; } }
        public bool GameplayMusicMode { get { return _gameplayMusicMode; } }
        public int CurrentPhase { get { return EffectivePhase(); } }
        public string MusicModeName
        {
            get
            {
                if (!_gameplayMusicMode) return "МЕНЮ";
                int phase = EffectivePhase();
                return phase == 0 ? "СТАРТ" : phase == 1 ? "GENERAL" : "END";
            }
        }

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
            int desired = EffectivePhase();
            if (desired != _activePhase)
            {
                // Let the current track finish; the next one will be picked from
                // the new playlist when the source stops.
                _activePhase = desired;
            }
            if (!_musicSource.isPlaying)
            {
                PlayNextGameplayTrack();
            }
        }

        private int EffectivePhase()
        {
            if (_playlistOverride >= 0) return _playlistOverride;
            var game = GameManager.Instance;
            if (game == null) return 1;
            float progress = game.TargetDeliveries <= 0
                ? 0f
                : Mathf.Clamp01((float)game.Delivered / game.TargetDeliveries);
            if (progress < 1f / 3f) return 0;
            if (progress < 2f / 3f) return 1;
            return 2;
        }

        private AudioClip[] PoolForPhase(int phase)
        {
            if (_library == null) return null;
            if (phase == 0 && _library.startGameMusic != null && _library.startGameMusic.Length > 0)
                return _library.startGameMusic;
            if (phase == 2 && _library.endGameMusic != null && _library.endGameMusic.Length > 0)
                return _library.endGameMusic;
            return _library.gameplayMusic;
        }

        public void PlayMenuMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            _activePhase = -1;
            _paused = false;
            ApplyVolumes();
            PlayMusic(_library.mainMenu, true);
        }

        public void PlayGameplayMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = true;
            _activePhase = EffectivePhase();
            PlayNextGameplayTrack();
        }

        public void SetPlaylistOverride(int phase)
        {
            _playlistOverride = Mathf.Clamp(phase, -1, 2);
            _activePhase = EffectivePhase();
            if (_gameplayMusicMode) PlayNextGameplayTrack();
        }

        public void NextTrackManual()
        {
            if (!_gameplayMusicMode) return;
            PlayNextGameplayTrack();
        }

        private void PlayNextGameplayTrack()
        {
            if (_library == null) return;
            int phase = EffectivePhase();
            AudioClip[] pool = PoolForPhase(phase);
            AudioClip clip = PickClip(pool);
            if (clip == null && pool != _library.gameplayMusic)
            {
                clip = PickClip(_library.gameplayMusic);
            }
            if (clip == null && _library.mainMenu != null)
            {
                clip = _library.mainMenu;
            }
            if (clip != null) PlayMusic(clip, false);
        }

        private AudioClip PickClip(AudioClip[] pool)
        {
            if (pool == null || pool.Length == 0) return null;
            int start = Random.Range(0, pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                var clip = pool[(start + i) % pool.Length];
                if (clip != null && clip != _currentMusic) return clip;
            }
            return null;
        }

        public void PlayWinMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            _activePhase = -1;
            PlayMusic(_library.win, false);
        }

        public void PlayLoseMusic()
        {
            if (_library == null) return;
            _gameplayMusicMode = false;
            _activePhase = -1;
            PlayMusic(_library.lose, false);
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            ApplyVolumes();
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

        public void PlayNewPackage(bool premium)
        {
            if (_library == null || _sfxSource == null) return;
            AudioClip clip = premium ? _library.newPremiumPackage : _library.newPackage;
            if (clip != null) _sfxSource.PlayOneShot(clip, SfxVolume * 0.9f);
        }

        public void PlayPvzPackage(bool premium)
        {
            if (_library == null || _sfxSource == null) return;
            AudioClip clip = premium ? _library.newPremiumPackage : _library.newPvzPackage;
            if (clip != null) _sfxSource.PlayOneShot(clip, SfxVolume * 0.9f);
        }

        public void StopSleepAmbience()
        {
            if (_sleepSource != null) _sleepSource.Stop();
        }

        public void ResumeSleepAmbience()
        {
            if (_sleepSource != null && !_sleepSource.isPlaying) _sleepSource.Play();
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

        public void PlayScan()
        {
            if (_library != null && _library.scan != null)
            {
                _sfxSource.PlayOneShot(_library.scan, SfxVolume * 0.9f);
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

        public void StartSleepAmbience(Transform source)
        {
            if (source == null || _library == null || _library.sleepSounds == null ||
                _library.sleepSounds.Length == 0) return;
            var sleepGo = new GameObject("SLEEPING_COLLEAGUE_AUDIO");
            sleepGo.transform.SetParent(source, false);
            sleepGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            _sleepSource = sleepGo.AddComponent<AudioSource>();
            _sleepSource.clip = _library.sleepSounds[Random.Range(0, _library.sleepSounds.Length)];
            if (_sleepSource.clip == null) return;
            _sleepSource.loop = true;
            _sleepSource.playOnAwake = false;
            _sleepSource.spatialBlend = 1f;
            _sleepSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _sleepSource.minDistance = 1.2f;
            _sleepSource.maxDistance = 13f;
            _sleepSource.volume = 0.55f * SfxVolume;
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
            if (_musicSource != null) _musicSource.volume = MusicVolume * 0.75f * (_paused ? 0.35f : 1f);
            if (_sfxSource != null) _sfxSource.volume = SfxVolume;
            if (_sleepSource != null) _sleepSource.volume = SfxVolume * 0.55f;
        }
    }
}
