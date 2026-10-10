using System.Runtime.InteropServices;
using UnityEngine;
namespace CivilizationReset.Content {
    public sealed class PlatformCodeUpdate:MonoBehaviour {
        public string Status {get;private set;}="idle";
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void CR_UpdateCheck(string target);
        [DllImport("__Internal")] static extern void CR_UpdateApply();
#endif
        public void OnPlatformStatus(string status){if(status=="ready"||status=="failed"||status=="current"||status=="downloading"||status=="unsupported")Status=status;}
        public string Request(){
#if UNITY_WEBGL && !UNITY_EDITOR
            if(Status=="ready"){
                if(ContentRuntime.Instance.HasPinnedMatch)return "仍有对局资源引用，请先完成或退出原对局。";
                CR_UpdateApply();return "正在由平台重启并应用代码更新。";
            }
            CR_UpdateCheck(gameObject.name);return Status=="failed"?"平台更新下载失败，请重启游戏重试。":Status=="unsupported"?"当前平台不支持此更新入口，请安装新版本。":Status=="current"?"平台尚未提供所需新版本，请稍后重试。":"正在等待平台更新；准备完成后再次点击更新。";
#else
            return "当前桌面版本请安装新构建；资源更新不会替换程序代码。";
#endif
        }
    }
}
