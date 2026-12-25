Shader "Abyssal/RetroLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor", Color) = (1,1,1,1)
        [NoScaleOffset] _EmissionMap ("Mapa emissivo", 2D) = "white" {}
        [HDR] _EmissionColor ("Emissão", Color) = (0,0,0,0)
        _Cutoff ("Recorte alfa", Range(0,1)) = 0
        _Wet ("Molhado", Range(0,1)) = 0
        _Specular ("Especular", Range(0,3)) = 0.12
        _Gloss ("Brilho", Range(2,200)) = 22
        _Frost ("Gelo", Range(0,1)) = 0
        _Electrify ("Eletricidade", Range(0,1)) = 0
        _Flash ("Clarão de dano", Range(0,1)) = 0
        [Toggle] _ViewModel ("View model", Float) = 0
        _Translucent ("Luz atravessada", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Origem", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destino", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Offset ("Offset", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseColor; float4 _EmissionColor;
            float _Cutoff, _Wet, _Specular, _Gloss, _Frost, _Electrify, _Flash, _ViewModel, _Translucent, _SrcBlend, _DstBlend, _ZWrite, _Cull, _Offset;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            Offset [_Offset], [_Offset]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssCommon.hlsl"

            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 c : COLOR; float3 os : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n);
                o.cs = AbyssClip(o.ws, _ViewModel); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.c = i.c; o.os = i.p.xyz;
                return o;
            }

            float4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                if (_Cutoff > 0.001) clip(t.a - _Cutoff);
                float3 albedo = t.rgb * i.c.rgb;
                float3 n = normalize(i.n) * (front ? 1.0 : -1.0);
                float3 v = normalize(_WorldSpaceCameraPos - i.ws);
                float lum = dot(t.rgb, float3(0.3, 0.59, 0.11));

                // Gelo: cobertura azulada que segue a textura, com cristais nas bordas.
                float ice = 0;
                if (_Frost > 0.001)
                {
                    float grain = AbyssNoise(i.os * 19.0) * 0.6 + AbyssNoise(i.os * 47.0) * 0.4;
                    ice = saturate((_Frost * 1.35 - grain) * 4.0);
                    albedo = lerp(albedo, lerp(float3(0.36, 0.62, 0.78), float3(0.86, 0.97, 1.0), grain) * (0.55 + lum), ice);
                }

                AbyssSurface s;
                s.position = i.ws; s.normal = n; s.view = v; s.screenUV = GetNormalizedScreenSpaceUV(i.cs); s.wrap = lerp(0.12, 0.7, _Translucent);
                float puddle = 0;
                s.specular = _Specular * (0.35 + lum) ; s.gloss = _Gloss;
                if (_Wet > 0.001)
                {
                    puddle = smoothstep(0.42, 0.6, AbyssNoise(i.ws * float3(0.55, 0.3, 0.55)) * 0.7 + AbyssNoise(i.ws * 1.7) * 0.3) * _Wet * saturate(n.y);
                    float3 rip = float3(AbyssNoise(i.ws * 6.0 + _Time.y * 0.3) - 0.5, 0, AbyssNoise(i.ws * 6.0 + 31.0 - _Time.y * 0.3) - 0.5);
                    s.normal = normalize(n + rip * 0.05 * puddle);
                    albedo *= lerp(1.0, 0.5, puddle);
                    s.specular = lerp(s.specular, 1.5, puddle); s.gloss = lerp(s.gloss, 46.0, puddle);
                }
                s.specular += ice * 0.7; s.gloss = lerp(s.gloss, 34.0, ice);

                float3 diff, spec; AbyssLighting(s, diff, spec);
                // O clarão do cano fica colado nas mãos: sem teto, elas viram uma mancha branca.
                if (_ViewModel > 0.5) { diff = min(diff, 1.5); spec = min(spec, 0.8); }
                float3 ambient = SampleSH(n);
                float fres = pow(1.0 - saturate(dot(n, v)), 4.0);
                float3 col = albedo * (diff + ambient) + spec;
                col += ambient * puddle * fres * float3(0.12, 0.34, 0.42);
                col += float3(0.25, 0.6, 0.85) * ice * fres * (0.25 + dot(diff, 0.33));
                col += SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
                if (_Electrify > 0.001)
                {
                    float e = abs(AbyssNoise(i.os * 9.0 + float3(0, _Time.y * 7.0, floor(_Time.y * 18.0))) - 0.5);
                    col += float3(0.25, 0.75, 1.0) * smoothstep(0.045, 0.0, e) * 2.4 * _Electrify + float3(0.02, 0.09, 0.14) * _Electrify;
                }
                col = lerp(col, float3(1.0, 0.82, 0.74) * (0.4 + lum), _Flash * 0.5);
                return float4(_ViewModel > 0.5 ? col : AbyssFog(col, i.ws), t.a * i.c.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 d = normalize(_LightPosition - ws);
            #else
                float3 d = _LightDirection;
            #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, d)));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            float4 frag(V i) : SV_Target { if (_Cutoff > 0.001) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "AbyssCommon.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = AbyssClip(TransformObjectToWorld(i.p.xyz), _ViewModel); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); return o; }
            float4 frag(V i) : SV_Target { if (_Cutoff > 0.001) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return i.cs.z; }
            ENDHLSL
        }
    }
}
