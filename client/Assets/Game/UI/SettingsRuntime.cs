using System;
using System.Collections.Generic;
using UnityEngine;
namespace CivilizationReset {
 public static class SettingsRuntime {
  public static float Music=1,Effects=1;public static bool LargeText,LeftHanded;static int originalQuality=-1;
  public static void Apply(string key,object value){if(originalQuality<0)originalQuality=QualitySettings.GetQualityLevel();if(key=="music_volume")Music=Convert.ToSingle(value);if(key=="effects_volume")Effects=Convert.ToSingle(value);if(key=="text_size")LargeText=(string)value=="large";if(key=="control_layout")LeftHanded=(string)value=="left_handed";if(key=="quality"){int last=QualitySettings.names.Length-1;if(last>=0)QualitySettings.SetQualityLevel((string)value=="low"?0:(string)value=="high"?last:last/2,true);}foreach(var channel in UnityEngine.Object.FindObjectsOfType<SettingsAudioChannel>())channel.Refresh();}
  public static void Reset(){Music=Effects=1;LargeText=LeftHanded=false;if(originalQuality>=0)QualitySettings.SetQualityLevel(originalQuality,true);originalQuality=-1;foreach(var channel in UnityEngine.Object.FindObjectsOfType<SettingsAudioChannel>())channel.Refresh();}
 }
}
