Shader "VFX Lab/Poison Bubble Shell"
{
    Properties
    {
        _Tint ("Reflected Tint", Color) = (0.58, 0.84, 0.43, 1)
        _BodyOpacity ("Body Opacity", Range(0, 1)) = 0.055
        _RimOpacity ("Rim Opacity", Range(0, 1)) = 0.48
        _RimFalloff ("Rim Falloff", Range(1, 8)) = 3.4
        _HighlightOpacity ("Highlight Opacity", Range(0, 1)) = 0.68
        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12" }

        Pass
        {
            Name "BubbleShell"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _BodyOpacity;
                half _RimOpacity;
                half _RimFalloff;
                half _HighlightOpacity;
                half _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight();
                half angle = saturate(dot(normal, view));
                half towardLight = saturate(dot(normal, light.direction));
                half3 reflection = SafeNormalize(view + light.direction);
                half specular = pow(saturate(dot(normal, reflection)), 88.0h);
                half broadReflection = pow(saturate(dot(normal, reflection)), 17.0h);
                half rim = pow(1.0h - angle, _RimFalloff) * lerp(0.46h, 1.0h, towardLight);
                half highlight = saturate(specular + 0.17h * broadReflection) * _HighlightOpacity;
                half alpha = saturate(_BodyOpacity + rim * _RimOpacity + highlight) * input.color.a * _Opacity;
                half3 tint = lerp(_Tint.rgb * input.color.rgb, half3(0.95h, 1.0h, 0.90h), saturate(0.24h * rim + 1.35h * highlight));
                return half4(tint, alpha);
            }
            ENDHLSL
        }
    }
}
