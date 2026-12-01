Shader "CORE SHIFT/Cyberpunk/Sprite Emissive"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [MainColor] _Color ("Tint", Color) = (1,1,1,1)
        [HDR] _GlowColor ("Team Glow", Color) = (0.12,0.92,1,1)
        [HDR] _SpawnColor ("Spawn Reveal Edge", Color) = (0.12,0.92,1,1)
        _EmissionStrength ("Emission Strength", Range(0,3)) = 1.25
        _PulseSpeed ("Pulse Speed", Range(0,8)) = 2.4
        _PulseAmount ("Pulse Amount", Range(0,0.3)) = 0.1
        _HitFlash ("Hit Flash", Range(0,1)) = 0
        _SpawnReveal ("Spawn Reveal", Range(0,1)) = 1
        _SpawnFlash ("Spawn Flash", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
        }

        Pass
        {
            Name "CyberpunkSprite"
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _GlowColor;
                half4 _SpawnColor;
                half _EmissionStrength;
                half _PulseSpeed;
                half _PulseAmount;
                half _HitFlash;
                half _SpawnReveal;
                half _SpawnFlash;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half2 centeredUv = (input.uv - half2(0.5h, 0.5h)) * 2.0h;
                half radialDistance = length(centeredUv);
                half revealRadius = saturate(_SpawnReveal) * 1.48h;
                clip(revealRadius - radialDistance);

                half4 textureColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 baseColor = textureColor * input.color * _Color;
                half luminance = dot(textureColor.rgb, half3(0.2126h, 0.7152h, 0.0722h));
                half glowMask = saturate((luminance - 0.2h) * 1.8h) * textureColor.a;
                half wave = 0.5h + 0.5h * sin(_Time.y * _PulseSpeed);
                half pulse = lerp(1.0h - _PulseAmount, 1.0h + _PulseAmount, wave);
                half3 emission = textureColor.rgb * _GlowColor.rgb * glowMask * (_EmissionStrength * pulse);
                half revealEdge = (1.0h - smoothstep(0.015h, 0.075h, abs(radialDistance - revealRadius))) * saturate(1.0h - _SpawnReveal);
                half3 spawnEmission = _SpawnColor.rgb * revealEdge * _SpawnFlash * textureColor.a * 2.25h;
                half3 flashed = lerp(baseColor.rgb, half3(1.0h, 0.96h, 1.0h), saturate(_HitFlash) * 0.72h);
                return half4(flashed + emission + spawnEmission, baseColor.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
