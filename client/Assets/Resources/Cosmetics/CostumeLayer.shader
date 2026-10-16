Shader "Hidden/CivilizationReset/CostumeLayer" {
 Properties { _MainTex ("Texture", 2D) = "white" {} }
 SubShader { Cull Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
  Pass { CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
   sampler2D _MainTex;
   output vert(input v){output o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
   fixed4 frag(output i):SV_Target{return tex2D(_MainTex,i.uv);}
   ENDCG }
 }
}
