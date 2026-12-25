Shader "Abyssal/RetroParticle"
{
    // Partículas, feixes e cones de luz. _Lit = 0 emite a própria cor; 1 recebe a luz da cena.
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [HDR] _Color ("Cor", Color) = (1,1,1,1)
        _Lit ("Iluminado", Range(0,1)) = 0
        _Steps ("Degraus de alfa", Float) = 5
        _FogFade ("Some na névoa", Range(0,1)) = 1
        [Toggle] _ViewModel ("View model", Float) = 0
        [Toggle] _Cone ("Cone de luz", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Origem", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destino", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _Color; float _Lit, _Steps, _FogFade, _ViewModel, _Cone, _SrcBlend, _DstBlend;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 c : COLOR; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.cs = AbyssClip(o.ws, _ViewModel); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.c = i.c;
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * i.c * _Color;
                float3 col = t.rgb;
                if (_Lit > 0.01)
                {
                    AbyssSurface s; s.position = i.ws; s.view = normalize(_WorldSpaceCameraPos - i.ws); s.normal = s.view; s.screenUV = GetNormalizedScreenSpaceUV(i.cs); s.wrap = 1.0; s.gloss = 1; s.specular = 0;
                    float3 d, sp; AbyssLighting(s, d, sp);
                    col *= lerp(1.0, min(d, 1.1) + SampleSH(float3(0,1,0)) + 0.03, _Lit);
                }
                if (_Cone > 0.5)
                {
                    // Some nas bordas da silhueta para parecer volume.
                    float e = abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.ws)));
                    e = smoothstep(0.05, 1.0, e); float fall = saturate(1.0 - i.uv.y);
                    t.a *= e * e * fall * fall * smoothstep(1.5, 9.0, distance(_WorldSpaceCameraPos, i.ws));
                    t.a *= 0.75 + 0.5 * AbyssNoise(i.ws * 1.6 + float3(0, _Time.y * 0.15, 0));
                }
                else if (_Steps > 0.5) t.a = floor(t.a * _Steps + 0.5) / _Steps;
                float f = AbyssFogFactor(i.ws);
                if (_ViewModel < 0.5) { if (_Lit > 0.5) col = lerp(unity_FogColor.rgb, col, f); else t.a *= lerp(1.0, f, _FogFade); }
                return float4(col, t.a);
            }
            ENDHLSL
        }
    }
}
