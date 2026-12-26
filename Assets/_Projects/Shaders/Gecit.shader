Shader "Tamu/Gecit"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 0.8, 0.3, 1)
        _Alpha ("Saydamlik", Range(0, 1)) = 0.5
        _Parlaklik ("Parlaklik", Float) = 2.5
        _Hiz ("Hiz", Float) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Gecit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Alpha;
                half _Parlaklik;
                half _Hiz;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Hiz;
                float2 uv = i.uv;
                float w1 = sin(uv.y * 11.0 + t * 2.0 + sin(uv.x * 6.0 + t) * 1.6) * 0.5 + 0.5;
                float w2 = sin(uv.x * 8.0 - t * 1.3 + uv.y * 5.0) * 0.5 + 0.5;
                float w3 = sin((uv.x + uv.y) * 15.0 + t * 3.1) * 0.5 + 0.5;
                float dalga = saturate(w1 * w2 * 0.8 + w3 * 0.25);
                float ic = smoothstep(0.0, 0.22, uv.x) * smoothstep(1.0, 0.78, uv.x) * smoothstep(0.0, 0.08, uv.y) * smoothstep(1.0, 0.85, uv.y);
                float kenar = 1.0 - ic;
                half3 renk = _BaseColor.rgb * _Parlaklik * (lerp(0.25, 1.0, dalga) * 0.75 + kenar * 0.9);
                half a = saturate(_Alpha * lerp(0.35, 1.0, dalga) + kenar * 0.45);
                return half4(renk, a);
            }
            ENDHLSL
        }
    }
}
