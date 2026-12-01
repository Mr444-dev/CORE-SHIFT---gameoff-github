using UnityEngine;

namespace CoreShift
{
    [DisallowMultipleComponent]
    public sealed class CoreShiftAudio : MonoBehaviour
    {
        private const string VolumePreference = "CoreShift.MasterVolume";
        private const int VoiceCount = 8;

        private AudioSource musicSource;
        private AudioSource voiceSource;
        private AudioSource[] voices;
        private AudioClip musicLoop;
        private AudioClip lightShot;
        private AudioClip heavyShot;
        private AudioClip transfer;
        private AudioClip impact;
        private AudioClip lowEnergy;
        private AudioClip roundEnd;
        private AudioClip uiConfirm;
        private AudioClip warning;
        private AudioClip spawn;
        private AudioClip countershift;
        private AudioClip voiceTutorial;
        private AudioClip voiceArenaStart;
        private AudioClip voiceThreat;
        private AudioClip voiceCoreShift;
        private AudioClip voiceLowEnergy;
        private AudioClip voiceCountershift;
        private AudioClip voiceVictory;
        private AudioClip voiceDefeat;
        private int nextVoice;
        private float masterVolume;
        private float nextImpactAt;
        private float nextWarningAt;
        private float nextSpawnAt;
        private float nextThreatVoiceAt;
        private bool lowEnergyActive;

        public float MasterVolume => masterVolume;

        private void Awake()
        {
            musicSource = CreateSource();
            musicSource.loop = true;
            voiceSource = CreateSource();
            voices = new AudioSource[VoiceCount];
            for (int i = 0; i < voices.Length; i++)
                voices[i] = CreateSource();

            musicLoop = Resources.Load<AudioClip>("Audio/Music_ArenaLoop");
            lightShot = LoadPreferredClip("Audio/ElevenLabs/SFX_LightShot", "Audio/SFX_LightShot");
            heavyShot = LoadPreferredClip("Audio/ElevenLabs/SFX_HeavyShot", "Audio/SFX_HeavyShot");
            transfer = LoadPreferredClip("Audio/ElevenLabs/SFX_Transfer", "Audio/SFX_Transfer");
            impact = LoadPreferredClip("Audio/ElevenLabs/SFX_Impact", "Audio/SFX_Impact");
            lowEnergy = LoadPreferredClip("Audio/ElevenLabs/SFX_LowEnergy", "Audio/SFX_LowEnergy");
            roundEnd = LoadPreferredClip("Audio/ElevenLabs/SFX_RoundEnd", "Audio/SFX_RoundEnd");
            uiConfirm = LoadPreferredClip("Audio/ElevenLabs/SFX_UIConfirm", "Audio/SFX_UIConfirm");
            warning = LoadPreferredClip("Audio/ElevenLabs/SFX_Warning", "Audio/SFX_Warning");
            spawn = LoadPreferredClip("Audio/ElevenLabs/SFX_Spawn", "Audio/SFX_Spawn");
            countershift = LoadPreferredClip("Audio/ElevenLabs/SFX_Countershift", "Audio/SFX_Countershift");
            voiceTutorial = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_Tutorial");
            voiceArenaStart = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_ArenaStart");
            voiceThreat = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_Threat");
            voiceCoreShift = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_CoreShift");
            voiceLowEnergy = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_LowEnergy");
            voiceCountershift = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_Countershift");
            voiceVictory = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_Victory");
            voiceDefeat = Resources.Load<AudioClip>("Audio/ElevenLabs/VO_Defeat");

            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 0.72f));
            AudioListener.volume = masterVolume;
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(VolumePreference, masterVolume);
        }

        public void SaveMasterVolume()
        {
            PlayerPrefs.Save();
        }

        public void PlayMusic()
        {
            if (musicLoop == null || musicSource == null)
                return;

            if (musicSource.clip != musicLoop)
            {
                musicSource.clip = musicLoop;
                musicSource.time = 0f;
            }

            if (!musicSource.isPlaying)
                musicSource.Play();
        }

        public void StopMusic()
        {
            if (musicSource != null)
                musicSource.Stop();
        }

        public void PauseAll()
        {
            if (musicSource != null)
                musicSource.Pause();

            if (voiceSource != null)
                voiceSource.Pause();

            for (int i = 0; i < voices.Length; i++)
                voices[i].Pause();
        }

        public void ResumeAll()
        {
            if (musicSource != null && musicSource.clip == musicLoop && musicSource.time > 0f)
                musicSource.UnPause();

            if (voiceSource != null)
                voiceSource.UnPause();

            for (int i = 0; i < voices.Length; i++)
                voices[i].UnPause();
        }

        public void PlayShot(RobotBodyType bodyType)
        {
            PlayOneShot(bodyType == RobotBodyType.Heavy ? heavyShot : lightShot, bodyType == RobotBodyType.Heavy ? 0.88f : 0.84f);
        }

        public void PlayUIConfirm()
        {
            PlayOneShot(uiConfirm, 0.72f);
        }

        public void PlayWarning()
        {
            if (Time.unscaledTime < nextWarningAt)
                return;

            nextWarningAt = Time.unscaledTime + 0.22f;
            PlayOneShot(warning, 0.72f);
        }

        public void PlayThreatVoice()
        {
            if (Time.unscaledTime < nextThreatVoiceAt)
                return;

            nextThreatVoiceAt = Time.unscaledTime + 7f;
            PlayVoice(voiceThreat);
        }

        public void PlaySpawn()
        {
            if (Time.unscaledTime < nextSpawnAt)
                return;

            nextSpawnAt = Time.unscaledTime + 0.18f;
            PlayOneShot(spawn, 0.58f);
        }

        public void PlayCountershift()
        {
            PlayOneShot(countershift, 0.92f);
            PlayVoice(voiceCountershift, true);
        }

        public void PlayTutorialVoice()
        {
            PlayVoice(voiceTutorial, true);
        }

        public void PlayArenaStartVoice()
        {
            PlayVoice(voiceArenaStart, true);
        }

        public void PlayCoreShiftVoice()
        {
            PlayVoice(voiceCoreShift);
        }

        public void PlayTransfer()
        {
            PlayOneShot(transfer, 0.82f);
            lowEnergyActive = false;
        }

        public void PlayImpact()
        {
            if (Time.unscaledTime < nextImpactAt)
                return;

            nextImpactAt = Time.unscaledTime + 0.045f;
            PlayOneShot(impact, 0.78f);
        }

        public void SetLowEnergyState(bool active)
        {
            if (active && !lowEnergyActive)
            {
                PlayOneShot(lowEnergy, 0.9f);
                PlayVoice(voiceLowEnergy, true);
            }

            lowEnergyActive = active;
        }

        public void PlayRoundEnd(bool completed)
        {
            StopMusic();
            PlayOneShot(roundEnd, 0.9f);
            PlayVoice(completed ? voiceVictory : voiceDefeat, true);
        }

        private AudioSource CreateSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 1f;
            return source;
        }

        private void PlayOneShot(AudioClip clip, float gain)
        {
            if (clip == null || voices == null || voices.Length == 0)
                return;

            AudioSource source = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            source.Stop();
            source.PlayOneShot(clip, gain);
        }

        private void PlayVoice(AudioClip clip, bool interrupt = false)
        {
            if (clip == null || voiceSource == null)
                return;

            if (voiceSource.isPlaying)
            {
                if (!interrupt)
                    return;

                voiceSource.Stop();
            }

            voiceSource.PlayOneShot(clip, 0.88f);
        }

        private static AudioClip LoadPreferredClip(string preferredPath, string fallbackPath)
        {
            AudioClip preferred = Resources.Load<AudioClip>(preferredPath);
            return preferred != null ? preferred : Resources.Load<AudioClip>(fallbackPath);
        }
    }
}
