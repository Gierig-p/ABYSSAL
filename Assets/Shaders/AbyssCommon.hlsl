#ifndef ABYSS_COMMON_INCLUDED
#define ABYSS_COMMON_INCLUDED
// Requer Core.hlsl e Lighting.hlsl incluídos antes.

float4 _AbyssVMScale;   // x: 1/(tan(fov/2)*aspecto)  y: 1/tan(fov/2)
float _AbyssVMOn;

float AbyssHash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float AbyssNoise(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(AbyssHash(i), AbyssHash(i + float3(1,0,0)), f.x), lerp(AbyssHash(i + float3(0,1,0)), AbyssHash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(AbyssHash(i + float3(0,0,1)), AbyssHash(i + float3(1,0,1)), f.x), lerp(AbyssHash(i + float3(0,1,1)), AbyssHash(i + float3(1,1,1)), f.x), f.y), f.z);
}

/// Projeção do view model: FOV próprio e profundidade comprimida junto à câmera.
float4 AbyssClip(float3 positionWS, float viewModel)
{
    if (viewModel < 0.5 || _AbyssVMOn < 0.5) return TransformWorldToHClip(positionWS);
    float3 v = TransformWorldToView(positionWS);
    float4x4 p = UNITY_MATRIX_P;
    p._m00 = _AbyssVMScale.x;
    p._m11 = p._m11 < 0 ? -_AbyssVMScale.y : _AbyssVMScale.y;
    p._m02 = 0; p._m12 = 0;
    float4 c = mul(p, float4(v, 1.0));
#if UNITY_REVERSED_Z
    c.z = c.z * 0.1 + 0.9 * c.w;
#else
    c.z = c.z * 0.1 - 0.9 * c.w;
#endif
    return c;
}

/// Névoa exponencial com acúmulo extra junto ao piso.
float3 AbyssFog(float3 color, float3 positionWS)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    float f = unity_FogParams.x * d;
    float k = saturate(exp2(-f * f));
    return lerp(unity_FogColor.rgb, color, k);
}
float AbyssFogFactor(float3 positionWS)
{
    float f = unity_FogParams.x * distance(positionWS, _WorldSpaceCameraPos);
    return saturate(exp2(-f * f));
}

struct AbyssSurface { float3 position; float3 normal; float3 view; float2 screenUV; float wrap; float gloss; float specular; };

void AbyssLighting(AbyssSurface s, out float3 diffuse, out float3 spec)
{
    diffuse = 0; spec = 0;
    InputData inputData = (InputData)0;
    inputData.positionWS = s.position; inputData.normalWS = s.normal; inputData.normalizedScreenSpaceUV = s.screenUV; inputData.viewDirectionWS = s.view;
    Light m = GetMainLight();
    float3 mc = m.color * m.distanceAttenuation;
    diffuse += mc * saturate((dot(s.normal, m.direction) + s.wrap) / (1.0 + s.wrap));
#if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, s.position, half4(1,1,1,1));
        float atten = min(l.distanceAttenuation, 4.0) * l.shadowAttenuation;
        float nl = saturate((dot(s.normal, l.direction) + s.wrap) / (1.0 + s.wrap));
        float3 c = l.color * atten;
        diffuse += c * nl;
        if (s.specular > 0.001)
        {
            // Reflexo alongado na vertical, como luz em piso molhado.
            float3 r = reflect(-s.view, s.normal);
            float3 rs = normalize(r * float3(1.0, 0.72, 1.0)), ls = normalize(l.direction * float3(1.0, 0.72, 1.0));
            spec += c * pow(saturate(dot(rs, ls)), s.gloss) * s.specular * saturate(dot(s.normal, l.direction) * 4.0);
        }
    LIGHT_LOOP_END
#endif
}
#endif
