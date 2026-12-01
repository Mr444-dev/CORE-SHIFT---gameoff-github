Shader "CORE SHIFT/Cyberpunk/Neon Line"
{
    Properties
    {
        [MainColor][HDR] _BaseColor ("Neon Tint", Color) = (0.18, 0.9, 1, 1)
        _EmissionStrength ("Emission Strength", Range(0, 4)) = 2.2
        _PulseSpeed ("Pulse Speed", Range(0, 6)) = 1.5
        _PulseAmount ("Pulse Amount", Range(0, 0.25)) = 0.08
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "NeonLine"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _EmissionStrength;
                half _PulseSpeed;
                half _PulseAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half wave = 0.5h + 0.5h * sin(_Time.y * _PulseSpeed + input.uv.x * 6.28318h);
                half pulse = lerp(1.0h - _PulseAmount, 1.0h + _PulseAmount, wave);
                half3 emission = input.color.rgb * _BaseColor.rgb * (_EmissionStrength * pulse);
                half alpha = saturate(input.color.a * _BaseColor.a);
                return half4(emission, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
