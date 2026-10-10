using UnityEngine;
namespace CivilizationReset {
 public static class ControlLayout {
  // Change positions only: rendering and input retain the same coordinate directions.
  public static Rect Mirror(Rect rect,float width){rect.x=width-rect.x-rect.width;return rect;}
  public static void Mirror(RectTransform rect,float width){if(!rect)return;var p=rect.anchoredPosition;p.x=width-p.x-(1-2*rect.pivot.x)*rect.rect.width*rect.localScale.x;rect.anchoredPosition=p;}
 }
}
