using UnityEngine;
namespace CivilizationReset {
 [RequireComponent(typeof(AudioSource))] public sealed class SettingsAudioChannel:MonoBehaviour {
  public bool music;AudioSource source;float gain;
  void Awake(){source=GetComponent<AudioSource>();gain=source.volume;Refresh();}
  void OnEnable(){Refresh();}
  public void Refresh(){if(source)source.volume=gain*(music?SettingsRuntime.Music:SettingsRuntime.Effects);}
 }
}
