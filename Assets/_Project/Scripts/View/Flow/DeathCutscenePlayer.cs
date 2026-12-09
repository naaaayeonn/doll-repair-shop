using System;
using System.Collections;
using System.Collections.Generic;
using DollShop.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DollShop.View
{
    /// <summary>Plays future Timeline scenes or video clips. No substitute 3D scene is generated.</summary>
    public sealed class DeathCutscenePlayer : MonoBehaviour
    {
        [SerializeField] private DeathCutsceneCatalog catalog;
        public bool IsPlaying { get; private set; }
        public bool CanSkip { get; private set; }
        public string LastFailure { get; private set; }
        private RawImage surface;
        private VideoPlayer video;
        private RenderTexture texture;
        private DeathCutsceneSource source;
        private string loadedScene;
        private readonly Dictionary<Behaviour,bool> suspended = new Dictionary<Behaviour,bool>();
        private bool skip, videoEnded, videoError;
        public void Initialize(RawImage target) { surface=target; if(catalog==null) catalog=Resources.Load<DeathCutsceneCatalog>("DeathCutscenes"); }
        public void Play(string id, Action completed)
        {
            if(IsPlaying) return;
            IsPlaying=true; skip=false; LastFailure=null;
            var entry=catalog!=null?catalog.Find(id):null;
            CanSkip=entry!=null && entry.allowSkip;
            StartCoroutine(Playback(id,entry,completed));
        }
        public void Skip() { if(IsPlaying && CanSkip) skip=true; }
        private IEnumerator Playback(string id, DeathCutsceneCatalog.Entry entry, Action completed)
        {
            bool presented=false;
            // A missing asset completes on the next frame; the death result remains fully usable.
            yield return null;
            if(entry!=null && entry.video!=null) {
                video=gameObject.AddComponent<VideoPlayer>(); video.playOnAwake=false; video.isLooping=false;
                video.clip=entry.video; video.timeUpdateMode=VideoTimeUpdateMode.UnscaledGameTime;
                texture=new RenderTexture(1280,720,0); texture.Create();
                video.renderMode=VideoRenderMode.RenderTexture; video.targetTexture=texture;
                video.audioOutputMode=VideoAudioOutputMode.Direct;
                if(entry.video.audioTrackCount>0) video.SetDirectAudioVolume(0,SaveSystem.Settings.sfx);
                videoEnded=false; videoError=false;
                video.loopPointReached+=VideoEnded; video.errorReceived+=VideoError;
                if(surface!=null) { surface.texture=texture; surface.gameObject.SetActive(true); }
                video.Prepare(); float started=Time.unscaledTime;
                while(!video.isPrepared && !videoError && !skip && Time.unscaledTime-started<entry.timeoutSeconds) yield return null;
                if(video.isPrepared && !videoError) {
                    video.Play(); presented=true;
                    while(!videoEnded && !videoError && !skip && Time.unscaledTime-started<entry.timeoutSeconds) yield return null;
                    presented=!videoError && (videoEnded || skip);
                }
                if(!presented && !skip && LastFailure==null) LastFailure="Video preparation or playback timed out.";
            } else if(entry!=null && !string.IsNullOrEmpty(entry.sceneName)) {
                if(!Application.CanStreamedLevelBeLoaded(entry.sceneName)) LastFailure="Cutscene scene is not in Build Settings: "+entry.sceneName;
                else {
                    var cameras=FindObjectsByType<Camera>(FindObjectsSortMode.None);
                    var listeners=FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
                    loadedScene=entry.sceneName;
                    AsyncOperation load=null;
                    try { load=SceneManager.LoadSceneAsync(loadedScene,LoadSceneMode.Additive); }
                    catch(Exception e) { LastFailure=e.Message; }
                    if(load==null) { loadedScene=null; IsPlaying=false; CanSkip=false; completed?.Invoke(); yield break; }
                    while(!load.isDone) yield return null;
                    var scene=SceneManager.GetSceneByName(loadedScene);
                    foreach(var root in scene.GetRootGameObjects()) {
                        source=root.GetComponentInChildren<DeathCutsceneSource>(true);
                        if(source!=null) break;
                    }
                    // The 3D scene supplies its own camera. Expose it below the result controls.
                    if(source!=null && source.Play()) {
                        foreach(var camera in cameras) if(camera!=null) { suspended[camera]=camera.enabled; camera.enabled=false; }
                        foreach(var listener in listeners) if(listener!=null) { suspended[listener]=listener.enabled; listener.enabled=false; }
                        var backdrop=surface!=null?surface.transform.parent.GetComponent<Image>():null;
                        if(backdrop!=null) backdrop.color=Color.clear;
                        float started=Time.unscaledTime;
                        yield return null;
                        while(!skip && source!=null && !source.Completed && source.Director.state==PlayState.Playing && Time.unscaledTime-started<entry.timeoutSeconds) yield return null;
                        presented=skip || (source!=null && (source.Completed || source.Director.state!=PlayState.Playing));
                        if(backdrop!=null) backdrop.color=Color.black;
                        if(!presented) LastFailure="Timeline playback timed out.";
                    } else LastFailure="Cutscene scene needs a DeathCutsceneSource with a Timeline.";
                }
            }
            if(presented) SaveSystem.MarkCutsceneSeen(id);
            CleanupMedia();
            if(!string.IsNullOrEmpty(loadedScene)) {
                var scene=SceneManager.GetSceneByName(loadedScene); loadedScene=null;
                if(scene.IsValid() && scene.isLoaded) { var unload=SceneManager.UnloadSceneAsync(scene); if(unload!=null) yield return unload; }
            }
            IsPlaying=false; CanSkip=false; completed?.Invoke();
        }
        private void VideoEnded(VideoPlayer player) => videoEnded=true;
        private void VideoError(VideoPlayer player,string error) { videoError=true; LastFailure=error; }
        private void CleanupMedia()
        {
            if(source!=null) source.Stop(); source=null;
            foreach(var pair in suspended) if(pair.Key!=null) pair.Key.enabled=pair.Value; suspended.Clear();
            if(video!=null) { video.Stop(); video.loopPointReached-=VideoEnded; video.errorReceived-=VideoError; Destroy(video); video=null; }
            if(surface!=null) { surface.texture=null; surface.gameObject.SetActive(false); }
            if(texture!=null) { texture.Release(); Destroy(texture); texture=null; }
        }
        private void OnDestroy()
        {
            CleanupMedia();
            if(!string.IsNullOrEmpty(loadedScene)) {
                var scene=SceneManager.GetSceneByName(loadedScene);
                if(scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            }
        }
    }
}
