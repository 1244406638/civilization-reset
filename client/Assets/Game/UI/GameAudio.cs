using UnityEngine;
namespace CivilizationReset {
 // Presentation only. Never interprets an input as a successful attack or reward.
 public sealed class GameAudio : MonoBehaviour {
  static GameAudio instance; AudioSource music,effects; string theme; float nextPoll,nextEffect; bool focused=true,appPaused;AudioListener listener;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics(){instance=null;}
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){Ensure();}
  static GameAudio Ensure(){if(!Application.isPlaying)return null;if(!instance){var go=new GameObject("Original game audio");instance=go.AddComponent<GameAudio>();DontDestroyOnLoad(go);}return instance;}
  void Awake(){listener=gameObject.AddComponent<AudioListener>();music=Channel("Music",true,.35f);effects=Channel("Effects",false,.65f);}
  AudioSource Channel(string name,bool isMusic,float gain){var go=new GameObject(name);go.transform.SetParent(transform);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=isMusic;source.spatialBlend=0;source.volume=gain;var settings=go.AddComponent<SettingsAudioChannel>();settings.music=isMusic;settings.Refresh();return source;}
  void Update(){if(Time.unscaledTime<nextPoll)return;nextPoll=Time.unscaledTime+.5f;bool otherListener=false;foreach(var candidate in FindObjectsOfType<AudioListener>())if(candidate!=listener&&candidate.enabled){otherListener=true;break;}listener.enabled=!otherListener;var desired=FindObjectOfType<RoomPreviewPage>()||FindObjectOfType<TrainingPage>()?"exploration":"gallery";if(desired==theme)return;theme=desired;music.Stop();music.clip=Resources.Load<AudioClip>("OriginalAudio/"+theme);if(music.clip&&focused&&!appPaused)music.Play();}
  void RefreshPlayback(){if(!focused||appPaused){music.Pause();effects.Stop();}else if(music.clip){music.UnPause();if(!music.isPlaying)music.Play();}}
  void OnApplicationFocus(bool value){focused=value;RefreshPlayback();}
  void OnApplicationPause(bool value){appPaused=value;RefreshPlayback();}
  void OnDestroy(){if(instance==this)instance=null;}
  public static void Cue(string id){if(id!="pickup"&&id!="confirm"&&id!="warning"&&id!="hit"&&id!="victory")return;var audio=Ensure();if(!audio||!audio.focused||audio.appPaused||Time.unscaledTime<audio.nextEffect)return;var clip=Resources.Load<AudioClip>("OriginalAudio/"+id);if(!clip)return;audio.nextEffect=Time.unscaledTime+.08f;audio.effects.PlayOneShot(clip);}
 }
}
