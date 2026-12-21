Shader "Warehouse/Labels" {
 Properties { _MainTex ("Font", 2D) = "white" {} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
 sampler2D _MainTex;
 v2f vert(appdata_full v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.color=v.color;return o;}
 fixed4 frag(v2f i):SV_Target {return fixed4(i.color.rgb,i.color.a*tex2D(_MainTex,i.uv).a);}
 ENDCG
 }
 }
}
