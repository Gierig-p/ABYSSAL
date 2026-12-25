Shader "Abyssal/RetroWater"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ondas", 2D) = "gray" {}
        _BaseColor ("Cor", Color) = (0.03,0.12,0.13,0.72)
        _Electrify ("Eletricidade", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float _Electrify;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.cs = TransformWorldToHClip(o.ws); return o; }
            float Wave(float2 p) { return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p * 0.34 + _Time.y * float2(0.021, 0.013)).r + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p * 0.21 - _Time.y * float2(0.017, 0.024)).r; }
            float4 frag(V i) : SV_Target
            {
                // Coordenadas em blocos de 1/28 m: a superfície também é pixelada.
                float2 q = floor(i.ws.xz * 28.0) / 28.0;
                float w = Wave(q), wx = Wave(q + float2(0.09, 0)), wz = Wave(q + float2(0, 0.09));
                AbyssSurface s;
                s.position = i.ws; s.view = normalize(_WorldSpaceCameraPos - i.ws); s.normal = normalize(i.n + float3(w - wx, 0, w - wz) * 0.42);
                s.screenUV = GetNormalizedScreenSpaceUV(i.cs); s.wrap = 0.3; s.gloss = 60; s.specular = 1.9;
                float3 d, sp; AbyssLighting(s, d, sp);
                float fres = pow(1.0 - saturate(dot(s.normal, s.view)), 3.0);
                float3 amb = SampleSH(float3(0, 1, 0));
                float crest = smoothstep(1.16, 1.3, w);
                float3 col = _BaseColor.rgb * (d + amb) * 1.6 + sp + (d * 0.10 + amb * 0.4) * fres * float3(0.35, 0.85, 0.95) + crest * (d + amb) * 0.12 * float3(0.6, 1.0, 1.0);
                float a = saturate(_BaseColor.a + fres * 0.25 + dot(sp, 0.33));
                if (_Electrify > 0.001)
                {
                    float e = abs(AbyssNoise(float3(q * 2.2, floor(_Time.y * 14.0) * 1.7)) - 0.5), e2 = abs(AbyssNoise(float3(q * 5.1, floor(_Time.y * 19.0) * 2.3)) - 0.5);
                    float g = smoothstep(0.03, 0.0, e) + smoothstep(0.022, 0.0, e2) * 0.6;
                    col += (float3(0.3, 0.8, 1.0) * g * 2.6 + float3(0.03, 0.14, 0.2)) * _Electrify; a = saturate(a + g * _Electrify);
                }
                return float4(AbyssFog(col, i.ws), a);
            }
            ENDHLSL
        }
    }
}
