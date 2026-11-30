Shader "Dollwright/Workshop Paper"
{
    Properties
    {
        _BaseMap ("Cardstock albedo", 2D) = "white" {}
        _BumpMap ("Paper fibers", 2D) = "bump" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Paper"
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex PaperVertex
            #pragma fragment PaperFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 tangentWS : TEXCOORD2;
                half3 bitangentWS : TEXCOORD3;
            };

            Varyings PaperVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                VertexNormalInputs basis = GetVertexNormalInputs(input.normalOS,input.tangentOS);
                output.normalWS = basis.normalWS;
                output.tangentWS = basis.tangentWS;
                output.bitangentWS = basis.bitangentWS;
                return output;
            }

            half4 PaperFragment(Varyings input) : SV_Target
            {
                half3 ink = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,input.uv).rgb * _Tint.rgb;
                half3 fibers = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,input.uv),.43h);
                half3 n = normalize(input.normalWS*fibers.z + input.tangentWS*fibers.x + input.bitangentWS*fibers.y);
                // Match the painted daylight at upper left, independently of the workbench lights.
                half key = saturate(dot(n,half3(-.52h,.65h,-.55h)));
                half sky = saturate(dot(n,half3(.25h,.80h,-.54h)));
                half3 light = half3(.69h,.70h,.72h) + key*half3(.49h,.44h,.34h) + sky*.075h;
                return half4(ink * light,1);
            }
            ENDHLSL
        }
    }
}
