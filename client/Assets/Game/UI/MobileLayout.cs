using UnityEngine;
namespace CivilizationReset {
    // Use safe logical pixels for touch UI, including devices that do not report DPI.
    public static class MobileLayout {
        public static float Density=>DensityFor(Screen.safeArea.height,Screen.dpi,Application.isMobilePlatform);
        public static float DensityFor(float safeHeight,float dpi,bool mobile){
            if(!mobile)return 1;
            float maximum=Mathf.Max(1,safeHeight/360f);
            return Mathf.Clamp(dpi>0?dpi/160f:safeHeight/390f,1,maximum);
        }
    }
}
