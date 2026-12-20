Shader "MolecularLab/Level Controls"
{
    Properties
    {
        [PerRendererData] _MainTex ("Controls", 2D) = "white" {}
        [Toggle] _Silhouette ("Solid focus outline", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half _Silhouette;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 icon = SAMPLE_TEXTURE2D_BIAS(_MainTex, sampler_MainTex, input.uv, -0.5);
                // Cut the faint background haze from each atlas region, retaining antialiased edges.
                icon.a = smoothstep(0.09, 0.94, icon.a);
                icon.rgb = lerp(icon.rgb, half3(1,1,1), _Silhouette);
                return icon * input.color;
            }
            ENDHLSL
        }
    }
}
