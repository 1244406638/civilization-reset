using System;
using System.Collections;
using CivilizationReset;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
[InitializeOnLoad] public static class AudioPlaybackChecks {
 static AudioPlaybackChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("AudioPlaybackChecks",false)){SessionState.SetBool("AudioPlaybackChecks",false);new GameObject("Audio test").AddComponent<AudioPlaybackRunner>();}};}
 public static void Run(){if(!Application.dataPath.Replace('\\','/').Contains("/.artifacts/"))throw new Exception("Isolated only");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool("AudioPlaybackChecks",true);EditorApplication.isPlaying=true;}
}
public sealed class AudioPlaybackRunner:MonoBehaviour {
 IEnumerator Start(){yield return new WaitForSecondsRealtime(1);var audio=FindObjectOfType<GameAudio>();if(!audio)throw new Exception("audio boot missing");var source=audio.transform.Find("Music").GetComponent<AudioSource>();if(!source.isPlaying||!source.loop||source.clip.name!="gallery")throw new Exception("music not playing");SettingsRuntime.Apply("music_volume",0f);if(source.volume!=0)throw new Exception("music not muted");SettingsRuntime.Apply("music_volume",.5f);if(Mathf.Abs(source.volume-.175f)>.001f)throw new Exception("music gain wrong");audio.SendMessage("OnApplicationFocus",false);if(source.isPlaying)throw new Exception("background playback");audio.SendMessage("OnApplicationFocus",true);if(!source.isPlaying)throw new Exception("resume missing");GameAudio.Cue("pickup");if(!audio.transform.Find("Effects").GetComponent<AudioSource>().isPlaying)throw new Exception("cue missing");SettingsRuntime.Apply("effects_volume",0f);if(audio.transform.Find("Effects").GetComponent<AudioSource>().volume!=0)throw new Exception("effects not muted");Debug.Log("AUDIO PLAYBACK PASS: startup loop, independent volumes, focus pause/resume, cue playback; not a human listening review");EditorApplication.Exit(0);}
}
