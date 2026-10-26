Shader "Taller/Glass"
{
    // Glass and ice: mostly clear in the middle, opaque and bright at the edges, with reflections of the environment
    // and a sharp highlight from the main light.
    Properties
    {
        _Tint ("Tint", Color) = (0.92, 0.97, 1, 0.08)
        _Fresnel ("Fresnel Power", Range(0.5, 6)) = 2.5
        _EdgeAlpha ("Edge Alpha", Range(0, 1)) = 0.6
        _Roughness ("Roughness", Range(0, 1)) = 0.04
        _Highlight ("Highlight", Range(0, 4)) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+100" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Fresnel;
                half _EdgeAlpha;
                half _Roughness;
                half _Highlight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                Light light = GetMainLight();

                half fres = pow(1.0h - saturate(dot(N, V)), _Fresnel);
                half3 env = GlossyEnvironmentReflection(reflect(-V, N), _Roughness, 1.0h);
                half3 H = normalize(light.direction + V);
                half spec = pow(saturate(dot(N, H)), 180.0h) * _Highlight;

                half3 color = _Tint.rgb * (0.55h + 0.45h * SampleSH(N)) + env * (0.06h + fres * 0.9h) + light.color * spec;
                half alpha = saturate(_Tint.a + fres * _EdgeAlpha + spec);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
