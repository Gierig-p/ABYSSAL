Shader "Hidden/Abyssal/PixelPost"
{
    // Roda na resolução interna, antes da ampliação Point: reduz cores com matriz de Bayer 4x4.
    Properties { _Levels ("Níveis por canal", Float) = 26 _Vignette ("Vinheta", Range(0,1)) = 0.42 _Grain ("Granulado", Range(0,0.1)) = 0.018 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "PixelPost"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _Levels, _Vignette, _Grain, _AbyssDither, _AbyssBrightness;
            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord; uint2 px = uint2(i.positionCS.xy);
                float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                c *= max(_AbyssBrightness, 0.3);
                float2 q = uv - 0.5; c *= 1.0 - _Vignette * smoothstep(0.18, 0.78, dot(q, q) * 1.9);
                float3 g = pow(saturate(c), 1.0 / 2.2);
                // Sombras puxam para o azul-petróleo e luzes para o amarelo envelhecido.
                float l = dot(g, float3(0.3, 0.59, 0.11));
                g = lerp(g, g * lerp(float3(0.88, 1.03, 1.08), float3(1.05, 1.01, 0.92), smoothstep(0.08, 0.7, l)), 0.7);
                g = saturate((g - 0.5) * 1.07 + 0.5);
                g += (hash(px + floor(_Time.y * 24.0) * 7.3) - 0.5) * _Grain;
                if (_AbyssDither > 0.5)
                {
                    float d = (bayer[(px.x & 3) + (px.y & 3) * 4] + 0.5) / 16.0 - 0.5;
                    g = floor(g * _Levels + 0.5 + d * 0.9) / _Levels;
                }
                return float4(pow(saturate(g), 2.2), 1.0);
            }
            ENDHLSL
        }
    }
}
