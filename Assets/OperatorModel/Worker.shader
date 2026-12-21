Shader "Warehouse/Worker" {
    Properties {
        [MainTexture] _BaseMap("Uniform", 2D) = "white" {}
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Attr {
                float3 pos:POSITION;
                float3 normal:NORMAL;
                float2 uv:TEXCOORD0;
                half4 color:COLOR;
            };
            struct Data {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                half4 color:COLOR;
            };
            Data vert(Attr v) {
                Data o;
                o.world=TransformObjectToWorld(v.pos);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                o.color=half4(SRGBToLinear(v.color.rgb),v.color.a);
                return o;
            }
            half4 frag(Data i):SV_Target {
                half3 n=normalize(i.normal);
                half3 v=GetWorldSpaceNormalizeViewDir(i.world);
                half3 baseColor=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*i.color.rgb;
                Light l=GetMainLight(TransformWorldToShadowCoord(i.world));

                half3 ambient=lerp(half3(.24,.205,.19),half3(.59,.66,.76),n.y*.5+.5);
                half direct=saturate((dot(n,l.direction)+.16h)*.86h);
                half3 lighting=ambient+direct*l.color*l.shadowAttenuation;
                half back=saturate(dot(n,half3(-.69,.67,.26)));
                half rim=pow(1-saturate(dot(v,n)),3)*(.17+.83*back);
                half gloss=i.color.a;
                half spec=pow(saturate(dot(n,SafeNormalize(v+l.direction))),18+gloss*160);
                half3 c=baseColor*lighting+(.009+gloss*.43)*l.shadowAttenuation*spec;
                c+=half3(.55,.73,.96)*rim*(.045+gloss*.15);
                return half4(c,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
