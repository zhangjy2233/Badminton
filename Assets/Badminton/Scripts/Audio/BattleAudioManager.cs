using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Audio manager playing the extracted original SMASH Badminton .ogg BGM and SFX clips.
    /// </summary>
    public class BattleAudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        public AudioSource bgmSource;
        public AudioSource sfxSource;

        [Header("Original Extracted Clips")]
        public AudioClip bgmClip;
        public AudioClip hitClip;
        public AudioClip hitAltClip;
        public AudioClip smashClip;
        public AudioClip dropShotClip;
        public AudioClip whooshClip;
        public AudioClip ballDropClip;
        public AudioClip introBannerClip;
        public AudioClip scoreBannerClip;
        public AudioClip matchPointClip;
        public AudioClip victoryClip;
        public AudioClip defeatClip;
        public AudioClip uiClickClip;

        public float bgmVolume = 0.25f;
        public float sfxVolume = 0.85f;
        public bool isMuted;

        private void Awake()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }
        }

        public void PlayMatchBGM()
        {
            if (isMuted || bgmClip == null || bgmSource == null) return;
            if (bgmSource.clip != bgmClip) bgmSource.clip = bgmClip;
            bgmSource.volume = bgmVolume;
            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        public void PlayShotSound(ShotType type)
        {
            if (isMuted || sfxSource == null) return;
            AudioClip clip = hitClip;
            if ((type & ShotType.Smash) != 0 && smashClip != null) clip = smashClip;
            else if ((type & (ShotType.DropShot | ShotType.LongDropShot | ShotType.HighDropShot)) != 0 && dropShotClip != null) clip = dropShotClip;
            else if (hitAltClip != null && Random.value > 0.5f) clip = hitAltClip;

            if (clip != null)
            {
                sfxSource.pitch = Random.Range(0.95f, 1.06f);
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
            if (whooshClip != null && (type & (ShotType.Smash | ShotType.ThrowShot)) != 0)
            {
                sfxSource.PlayOneShot(whooshClip, sfxVolume * 0.55f);
            }
        }

        public void PlayShuttleDrop() => PlayOneShot(ballDropClip, 0.7f);
        public void PlayIntroBanner() => PlayOneShot(introBannerClip, 0.8f);
        public void PlayScoreBanner() => PlayOneShot(scoreBannerClip, 0.85f);
        public void PlayMatchPointBanner() => PlayOneShot(matchPointClip, 0.9f);
        public void PlayMatchResult(bool won) => PlayOneShot(won ? victoryClip : defeatClip, 0.9f);
        public void PlayClick() => PlayOneShot(uiClickClip, 0.75f);

        private void PlayOneShot(AudioClip clip, float scale)
        {
            if (isMuted || clip == null || sfxSource == null) return;
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, sfxVolume * scale);
        }
    }
}
