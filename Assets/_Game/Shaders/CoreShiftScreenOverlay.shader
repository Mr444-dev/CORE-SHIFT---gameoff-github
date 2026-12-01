Shader "CORE SHIFT/Cyberpunk/Screen Overlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        [MainColor] _Tint ("Neon Tint", Color) = (0.12, 0.72, 1, 1)
        _ScanlineDensity ("Scanline Density", Range(180, 900)) = 320
        _ScanlineStrength ("Scanline Strength", Range(0, 0.12)) = 0.012
        _SweepStrength ("Sweep Strength", Range(0, 0.12)) = 0.02
        _SweepWidth ("Sweep Width", Range(0.004, 0.08)) = 0.024
        _SweepSpeed ("Sweep Speed", Range(0, 0.5)) = 0.12
        _GlitchStrength ("Glitch Strength", Range(0, 0.05)) = 0.0015
        _ImpactPulse ("Impact Pulse", Range(0, 1)) = 0
        [HDR] _ImpactColor ("Impact Signal", Color) = (0.12, 0.92, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Overlay"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Pass
        {
            Name "CyberpunkScreenOverlay"
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _ScanlineDensity;
                half _ScanlineStrength;
                half _SweepStrength;
                float _SweepWidth;
                float _SweepSpeed;
                half _GlitchStrength;
                half _ImpactPulse;
                half4 _ImpactColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float scanPhase = frac(input.uv.y * _ScanlineDensity);
                half scanline = 1.0h - smoothstep(0.42, 0.58, scanPhase);
                float sweepCenter = frac(_Time.y * _SweepSpeed);
                float sweepDistance = abs(input.uv.y - sweepCenter);
                half sweep = 1.0h - smoothstep(0.0, _SweepWidth, sweepDistance);

                float lineIndex = floor(input.uv.y * _ScanlineDensity);
                float timeCell = floor(_Time.y * 1.4);
                float noise = frac(sin(lineIndex * 12.9898 + timeCell * 78.233) * 43758.5453);
                half glitch = step(0.997, noise) * _GlitchStrength;
                float2 centeredUv = input.uv * 2.0 - 1.0;
                float edgeDistance = length(centeredUv * float2(0.82, 1.0));
                half impactEdge = smoothstep(0.22, 0.92, edgeDistance) * _ImpactPulse;
                half impactCore = (1.0h - smoothstep(0.06, 0.86, edgeDistance)) * _ImpactPulse;
                float tearNoise = frac(sin(floor(input.uv.y * 21.0) * 43.17 + timeCell * 8.31) * 15731.743);
                half tear = step(0.996, tearNoise) * step(0.2, frac(input.uv.x * 7.0 + timeCell)) * _GlitchStrength * 2.0;
                half alpha = saturate(scanline * _ScanlineStrength + sweep * _SweepStrength + glitch + tear + impactEdge * 0.5 + impactCore * 0.12);
                half3 tint = lerp(_Tint.rgb, _ImpactColor.rgb, saturate(_ImpactPulse * 0.72));
                return half4(input.color.rgb * tint, alpha * input.color.a * _Tint.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
