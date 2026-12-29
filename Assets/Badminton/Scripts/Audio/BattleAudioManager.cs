using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Badminton.Battle
{
    public enum RewardCurrency { Coins=0, SkillPoints=6, Diamonds=10, Skipits=12, AchievementPoints=13 }

    public static class GameButtonAudio
    {
        public static void OnGameClick(this Button button, UnityAction action)
        {
            button.onClick.AddListener(() =>
            {
                if (BattleAudioManager.Current) BattleAudioManager.Current.PlayClick();
                action();
            });
        }
    }

    public class BattleAudioManager : MonoBehaviour
    {
        public static BattleAudioManager Current { get; private set; }
        public AudioSource bgmSource, sfxSource;
        public GameAudioBank bank;
        public event Action<GameSound> Played;
        public GameSound Music { get; private set; }
        public bool MusicMuted => SaveManager.Data.musicMuted;
        public bool SoundMuted => SaveManager.Data.soundMuted;
        const float FadeSeconds = 0.8f;
        static readonly GameSound[] Tracks = {GameSound.MainThemeLoop,GameSound.AlternateThemeLoop,GameSound.Court};
        static readonly float[] Levels = {0.13f,0.15f,0.5f};
        readonly AudioSource[] loops = new AudioSource[3];
        readonly float[] startLevels = new float[3];
        readonly System.Random audioRandom = new System.Random();
        AudioSource bagBonus, audition;
        public GameSound? Previewing { get; private set; }
        public bool Preview(GameSound cue)
        {
            int index=Array.IndexOf(Tracks,cue);
            if (!bank || !isActiveAndEnabled || (index>=0 ? MusicMuted : SoundMuted)) return false;
            if(!audition) audition=Source(null,false);
            audition.Stop();
            audition.clip=bank[cue];
            audition.volume=index>=0?Levels[index]:1f;
            Previewing=cue;
            UpdateMute();
            audition.Play();
            return true;
        }
        public void StopPreview()
        {
            if(!Previewing.HasValue)return;
            if(audition)audition.Stop();
            Previewing=null;
            UpdateMute();
        }
        float fade;
        int destination = -1;
        double musicEpoch;

        AudioSource Source(AudioSource existing,bool loop)
        {
            var source = existing ? existing : gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.pitch = 1f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        void Awake()
        {
            Current=this;
            if(!bank) bank=Resources.Load<GameAudioBank>("GameAudioBank");
            sfxSource=Source(sfxSource,false);
            bgmSource=loops[0]=Source(bgmSource,true);
            loops[1]=Source(null,true);
            loops[2]=Source(null,true);
            bagBonus=Source(null,true);
            musicEpoch=AudioSettings.dspTime;
            UpdateMute();
        }
        void OnDestroy() { if(Current==this) Current=null; }
        public void SetMusicMuted(bool muted)
        {
            SaveManager.Data.musicMuted=muted;
            UpdateMute();
            SaveManager.Save();
        }
        public void SetSoundMuted(bool muted)
        {
            SaveManager.Data.soundMuted=muted;
            UpdateMute();
            SaveManager.Save();
        }
        public void UpdateMute()
        {
            bool solo=Previewing.HasValue;
            foreach(var loop in loops) if(loop) loop.mute=solo || MusicMuted;
            if(sfxSource) { sfxSource.mute=solo || SoundMuted; if(SoundMuted) sfxSource.Stop(); }
            if(bagBonus) bagBonus.mute=solo || SoundMuted;
            if(audition && solo)audition.mute=Array.IndexOf(Tracks,Previewing.Value)>=0?MusicMuted:SoundMuted;
        }
        public void PlayHome() => SwitchMusic(0);
        public void PlayStore() => SwitchMusic(1);
        public void PlayMatchBGM() => SwitchMusic(2);
        void SwitchMusic(int target)
        {
            if(!bank || !loops[target]) return;
            if(destination==target && loops[target].isPlaying) return;
            destination=target;
            Music=Tracks[target];
            var source=loops[target];
            for(int i=0;i<loops.Length;i++) startLevels[i]=loops[i].volume;
            if(!source.isPlaying)
            {
                var clip=bank[Music];
                source.clip=clip;
                // Keep the two equal-length menu themes on the same sample clock.
                source.timeSamples=(int)(Math.Max(0,AudioSettings.dspTime-musicEpoch)*clip.frequency % clip.samples);
                source.Play();
            }
            fade=0;
            Played?.Invoke(Music);
        }
        void Update()
        {
            if(Previewing.HasValue && (!audition || !audition.isPlaying))StopPreview();
            if(destination<0 || fade>=1f) return;
            fade=Mathf.Min(1f,fade+Time.unscaledDeltaTime/FadeSeconds);
            for(int i=0;i<loops.Length;i++)
            {
                var source=loops[i];
                source.volume=Mathf.Lerp(startLevels[i],i==destination?Levels[i]:0f,fade);
                if(fade>=1f && i!=destination && source.isPlaying) source.Stop();
            }
        }
        public void Play(GameSound cue)
        {
            if(SoundMuted || !bank || !sfxSource || !isActiveAndEnabled) return;
            var clip=bank[cue];
            if(!clip) return;
            sfxSource.PlayOneShot(clip,1f);
            Played?.Invoke(cue);
        }
        GameSound Pick(GameSound a,GameSound b) => audioRandom.Next(2)==0?a:b;
        public void PlayShotSound(ShootDetails shot,float nearDistance)
        {
            switch(shot.shotType)
            {
                case ShotType.None: return;
                case ShotType.Miss: PlayMiss(); return;
                case ShotType.Smash: Play(GameSound.Smash);return;
                case ShotType.DropShot:
                case ShotType.HighDropShot:
                case ShotType.LongDropShot:
                    bool far=shot.shotType==ShotType.LongDropShot || Mathf.Abs(shot.startPosition.z)>nearDistance;
                    Play(far?GameSound.FarDrop:Pick(GameSound.NearDrop2,GameSound.NearDrop3));
                    return;
                default: Play(Pick(GameSound.Hit1,GameSound.Hit3));return;
            }
        }
        public void PlayMiss() => Play(Pick(GameSound.Miss04,GameSound.Miss07));
        public void PlayShuttleDrop() => Play(GameSound.BallDrop);
        public void PlayIntroBanner() => Play(GameSound.IntroBanner);
        public void PlayScoreBanner() => Play(GameSound.ScoreBanner);
        public void PlayMatchPointBanner() => Play(GameSound.MatchPointBanner);
        public void PlayMatchResult(bool won) => Play(won?GameSound.Victory:GameSound.Defeat);
        public void PlayGadget(bool upgrade) => Play(upgrade?GameSound.GadgetUpgrade:GameSound.GadgetActivation);
        public void PlayClick() => Play(GameSound.Click);
        public static GameSound CurrencySound(RewardCurrency currency,bool collect)
        {
            switch(currency)
            {
                case RewardCurrency.Coins: return collect?GameSound.Coins_Collect:GameSound.Coins_Appear;
                case RewardCurrency.SkillPoints: return collect?GameSound.SkilPoint_Collect:GameSound.SkilPoint_Appear;
                case RewardCurrency.Diamonds: return collect?GameSound.Gems_Collect:GameSound.Gems_Appear;
                case RewardCurrency.Skipits: return collect?GameSound.Ticket_Collect:GameSound.Ticket_Appear;
                case RewardCurrency.AchievementPoints: return collect?GameSound.AchievementPoint_Collect:GameSound.AchievementPoint_Appear;
                default: throw new ArgumentOutOfRangeException(nameof(currency));
            }
        }
        public void PlayCurrency(RewardCurrency currency,bool collect) => Play(CurrencySound(currency,collect));
        public void PlayReveal(int rarity)
        {
            Play(rarity==0 ? GameSound.Bag_ItemLvl1 : rarity<=2 ? GameSound.Bag_ItemLvl3 :
                rarity==3 ? GameSound.Bag_ItemLvl4 : GameSound.Bag_ItemLvl5);
        }
        public void BonusLoop(bool active)
        {
            if(!active) {bagBonus.Stop();return;}
            if(bagBonus.isPlaying) return;
            bagBonus.clip=bank[GameSound.Bag_BonusLoop];
            bagBonus.volume=1f;
            bagBonus.Play();
            if(!SoundMuted) Played?.Invoke(GameSound.Bag_BonusLoop);
        }
    }
}
