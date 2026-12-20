Shader "MolecularLab/Menu Molecule"
{
    Properties
    {
        [NoScaleOffset] _SphereAtlas ("Sphere Atlas", 2D) = "white" {}
        _AtlasRegion ("Atlas Center and Radii", Vector) = (0, 0, 0, 0)
        _BaseColor ("Atom Color", Color) = (1, 1, 1, 1)
        _IsBond ("Bond Surface", Float) = 0
        _ProjectorLight ("Level Preview Lighting", Float) = 0
        _BondContact ("Bond Contact Fade", Vector) = (-0.22, -0.17, -0.05, 0.027)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }

        Pass
        {
            Name "MenuMolecule"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SphereAtlas);
            SAMPLER(sampler_SphereAtlas);

            CBUFFER_START(UnityPerMaterial)
                float4 _AtlasRegion;
                float4 _BondContact;
                half4 _BaseColor;
                half _IsBond;
                half _ProjectorLight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalOS : TEXCOORD0;
                float bondHeight : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalOS = input.normalOS;
                output.bondHeight = input.positionOS.y;
                return output;
            }

            half3 SilverBond(float3 normalOS, float height)
            {
                // Long highlights suggest a satin metal finish and the teal light from the bench.
                float across = normalOS.x;
                float upperRim = exp2(-95.0 * (across + 0.89) * (across + 0.89));
                float satinHighlight = exp2(-23.0 * (across + 0.28) * (across + 0.28));
                float lowerRim = smoothstep(0.60, 0.98, across);
                // The asymmetric contact shadows follow the two different atom radii.
                float contact = smoothstep(_BondContact.x, _BondContact.y, height)
                    * (1 - smoothstep(_BondContact.z, _BondContact.w, height));
                return (0.35 + 0.65 * contact) * (half3(0.11, 0.12, 0.13)
                    + upperRim * half3(0.70, 0.77, 0.82)
                    + satinHighlight * half3(0.66, 0.68, 0.72)
                    + lowerRim * half3(0.11, 0.61, 0.59));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalOS = normalize(input.normalOS);
                if (_IsBond > 0.5)
                {
                    return half4(SilverBond(normalOS, input.bondHeight), 1.0);
                }

                float diffuse = saturate(dot(normalOS, float3(-0.40, 0.62, -0.67)));
                float shine = pow(saturate(dot(normalOS, float3(-0.26, 0.58, -0.77))), 22.0);
                float bounce = smoothstep(0.45, 1.0, -normalOS.y);
                half3 baseColor = _BaseColor.rgb * (0.38 + 0.54 * diffuse)
                    + shine * 0.30 + bounce * half3(0.02, 0.18, 0.21);

                if (_ProjectorLight > 0.5)
                {
                    // Curved window reflections and light spilling up from the projector.
                    float rim = smoothstep(0.52, 0.99, length(normalOS.xy));
                    float edge = smoothstep(0.94, 1.0, length(normalOS.xy));
                    float2 pane = float2(dot(normalOS.xy, float2(0.83, 0.56)),
                                         dot(normalOS.xy, float2(-0.56, 0.83)));
                    float reflection = smoothstep(0.70, 0.75, pane.x) * (1 - smoothstep(0.9, 0.93, pane.x))
                        * (1 - smoothstep(0.15, 0.18, abs(pane.y))) * smoothstep(0.005, 0.025, abs(pane.y));
                    baseColor += _BaseColor.rgb * 0.17 + rim * half3(0.025,0.11,0.15)
                        + edge * half3(0.64,0.94,1.0) + reflection * 0.86
                        + bounce * rim * half3(0.01,0.52,0.42);
                }

                // The camera faces +Z. The projected artwork follows the mesh as it turns.
                float2 atlasUV = _AtlasRegion.xy + normalOS.xy * _AtlasRegion.zw * 0.996;
                half4 artwork = SAMPLE_TEXTURE2D(_SphereAtlas, sampler_SphereAtlas, atlasUV);
                float facing = 1.0 - smoothstep(0.10, 0.33, normalOS.z);
                float hasArtwork = step(0.0001, _AtlasRegion.z);
                return half4(lerp(baseColor, artwork.rgb, artwork.a * facing * hasArtwork), 1.0);
            }
            ENDHLSL
        }
    }
}
