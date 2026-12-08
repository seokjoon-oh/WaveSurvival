Shader "WaveSurvival/HitFlash" {
 Properties { [PerRendererData] _MainTex("Sprite",2D)="white"{} }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" "CanUseSpriteAtlas"="True" } Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct app {float4 vertex:POSITION;float2 uv:TEXCOORD0;}; struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 sampler2D _MainTex;
 v2f vert(app v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 fixed4 frag(v2f v):SV_Target{return fixed4(1,.97,.83,tex2D(_MainTex,v.uv).a);}
 ENDCG }
 } }

