Shader "MolecularLab/Laboratory Bench"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Assembly", 2D) = "white" {}
        [NoScaleOffset] _Result ("Products", 2D) = "white" {}
        _Reveal ("Reaction reveal", Range(0,1)) = 0
        _Target ("Active projector", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Result); SAMPLER(sampler_Result);
            CBUFFER_START(UnityPerMaterial)
                float _Reveal, _Target;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.uv = world.xy / float2(1672,941) + 0.5;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float2 margin = abs(uv - 0.5) - 0.5;
                float outside = smoothstep(0,0.06,max(margin.x,margin.y));
                half3 col = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, uv, outside * 6).rgb;
                float2 xy = float2(uv.x,1-uv.y) * float2(1672,941);
                float3 pad = _Target > 1.5 ? float3(1380,545,161) : float3(784,572,240);
                float2 p = xy - pad.xy;
                float r = length(p / float2(pad.z, pad.z * 0.135));
                float pulse = 0.84 + 0.16 * sin(_Time.y * 4);
                float beam = saturate(1 - abs(p.x) / max(1, pad.z * 0.8 - p.y * 0.38));
                beam *= saturate(1 + p.y / 380) * (1 - smoothstep(-12,12,p.y));
                beam *= 0.72 + 0.2 * sin(p.x * 0.09 + p.y * 0.03 + _Time.y * 2);
                if (_Target > 0.5)
                {
                    float power = exp2(-30 * (r-1)*(r-1)) + 0.36 * beam;
                    col = lerp(col, half3(0.32,1,0.01), saturate(power * pulse));
                    col += half3(0.47,1,0.12) * (beam * beam + exp2(-300*(r-1)*(r-1))) * pulse;
                    // One fading fleck per cell, drifting up through the active light.
                    float2 cells = (p + float2(0, _Time.y * 38)) / 57;
                    float seed = frac(sin(dot(floor(cells),float2(31.27,17.94))) * 817.73);
                    float2 offset = frac(cells) - 0.29 - 0.42 * float2(seed, frac(seed * 13));
                    float d = dot(offset,offset);
                    float dust = saturate(1 - abs(p.x) / pad.z) * saturate(-p.y / 70)
                        * saturate(4 + p.y / 75) * step(0.38, seed);
                    col += half3(1,1,0.52) * dust * (7 * exp2(-560*d) + 0.46 * exp2(-52*d));
                }
                half3 result = SAMPLE_TEXTURE2D_BIAS(_Result, sampler_Result, uv, outside * 6).rgb;
                col = lerp(col, result, _Reveal);
                col += half3(0.3,0.85,0.74) * (4 * _Reveal * (1 - _Reveal));
                return half4(col * (1 - outside * 0.65), 1);
            }
            ENDHLSL
        }
    }
}
