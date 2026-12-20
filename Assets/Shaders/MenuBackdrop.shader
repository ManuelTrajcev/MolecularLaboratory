Shader "MolecularLab/Menu Backdrop"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Bench and logo", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }
        Pass
        {
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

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
                output.uv = world.xy / float2(1920, 1080) + 0.5;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Extend the edges with soft, darkened colour on taller and ultrawide displays.
                float2 margin = abs(input.uv - 0.5) - 0.5;
                float blend = smoothstep(0, 0.055, max(margin.x, margin.y));
                half3 color = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, input.uv, blend * 6).rgb;
                return half4(lerp(color, color * 0.38 + half3(0.001,0.009,0.012), blend), 1);
            }
            ENDHLSL
        }
    }
}
