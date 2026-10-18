using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace DollShop.View
{
    public sealed class AudioService : MonoBehaviour
    {
        [System.Serializable] public struct ClipEntry { public string key; public AudioClip clip; }
        public static AudioService Instance { get; private set; }
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private ClipEntry[] library = System.Array.Empty<ClipEntry>();
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly List<AudioClip> generated = new List<AudioClip>();
        private AudioSource bgm, ambience, tension;
        private AudioSource[] pool;
        private int cursor;
        private float targetTension, sfxVolume = .25f, bgmVolume = .15f, ambVolume = .1f;
        private Coroutine fade;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance=this;
            mixer = mixer != null ? mixer : Resources.Load<AudioMixer>("NightAudio");
            bgm=Source("BGM",true); ambience=Source("AMB",true); tension=Source("BGM",true);
            pool=new AudioSource[8]; for(int i=0;i<pool.Length;i++) pool[i]=Source("SFX",false);
            foreach(var entry in library) if(!string.IsNullOrEmpty(entry.key) && entry.clip!=null) clips[entry.key]=entry.clip;
            RegisterTone("tap",540,.055f); RegisterTone("stitch",760,.035f);
            RegisterTone("snap",920,.07f); RegisterTone("cut",310,.065f);
            RegisterTone("warning",170,.35f); RegisterTone("success",620,.2f); RegisterTone("error",110,.15f);
            RegisterTone("room",260,.12f); RegisterTone("ambience",53,4,true); RegisterTone("tension",79,4,true);
            RegisterTone("night",132,8,true);
            SetAmbience("ambience"); PlayBgm("night");
            tension.clip=clips["tension"]; tension.volume=0; tension.Play();
        }
        private AudioSource Source(string group, bool loop)
        {
            var source=gameObject.AddComponent<AudioSource>(); source.playOnAwake=false; source.loop=loop; source.spatialBlend=0;
            if(mixer!=null) { var groups=mixer.FindMatchingGroups(group); if(groups.Length>0) source.outputAudioMixerGroup=groups[0]; }
            return source;
        }
        private void RegisterTone(string key,float frequency,float seconds,bool loop=false)
        {
            if(clips.ContainsKey(key)) return;
            const int rate=22050; int count=Mathf.CeilToInt(rate*seconds); var samples=new float[count];
            for(int i=0;i<count;i++)
            {
                float t=(float)i/rate;
                float envelope=loop ? 1 : Mathf.Sin(Mathf.PI*i/count)*Mathf.Exp(-4f*i/count);
                samples[i]=(Mathf.Sin(2*Mathf.PI*frequency*t)+.2f*Mathf.Sin(2*Mathf.PI*frequency*2*t))*envelope*.18f;
            }
            var clip=AudioClip.Create(key,count,1,rate,false); clip.SetData(samples,0); clips[key]=clip; generated.Add(clip);
        }
        public void PlaySfx(string key)
        {
            if(pool==null || !clips.TryGetValue(key,out var clip)) return;
            var source=pool[cursor++%pool.Length]; source.Stop(); source.pitch=Random.Range(.95f,1.05f);
            source.volume=sfxVolume; source.PlayOneShot(clip);
        }
        public void PlayBgm(string key,float fadeDuration=.5f)
        {
            if(!clips.TryGetValue(key,out var clip) || bgm.clip==clip) return;
            if(fade!=null) StopCoroutine(fade);
            fade=StartCoroutine(FadeBgm(clip,Mathf.Max(.01f,fadeDuration)));
        }
        private IEnumerator FadeBgm(AudioClip clip,float duration)
        {
            float start=bgm.volume;
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime) { bgm.volume=Mathf.Lerp(start,0,t/duration); yield return null; }
            bgm.clip=clip; bgm.Play();
            for(float t=0;t<duration;t+=Time.unscaledDeltaTime) { bgm.volume=bgmVolume*t/duration; yield return null; }
            bgm.volume=bgmVolume; fade=null;
        }
        public void SetAmbience(string key)
        { if(clips.TryGetValue(key,out var clip)) { ambience.clip=clip; ambience.volume=ambVolume; ambience.Play(); } }
        public void SetTension(float value) => targetTension=Mathf.Clamp01(value);
        private void Update()
        { if(tension!=null) tension.volume=Mathf.MoveTowards(tension.volume,targetTension*bgmVolume,Time.unscaledDeltaTime*.15f); }
        public void ApplySettings(float music, float effects)
        {
            SetVolume("BGM",music*.1875f); SetVolume("SFX",effects*.25f); SetVolume("AMB",effects*.1f);
        }
        public void SetVolume(string group,float value)
        {
            value=Mathf.Clamp01(value);
            if(group=="SFX") { sfxVolume=value; if(pool!=null) foreach(var source in pool) source.volume=value; }
            if(group=="BGM") { bgmVolume=value; if(bgm!=null) bgm.volume=value; if(tension!=null) tension.volume=targetTension*value; }
            if(group=="AMB") { ambVolume=value; if(ambience!=null) ambience.volume=value; }
        }
        private void OnDestroy()
        {
            if(Instance!=this) return;
            Instance=null; foreach(var clip in generated) Destroy(clip);
        }
    }
}
