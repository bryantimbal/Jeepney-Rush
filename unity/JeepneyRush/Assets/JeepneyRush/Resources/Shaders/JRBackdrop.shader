// Distant backdrop (Mayon Volcano): palette colours with simple sun shading and its own
// height-based haze instead of the scene's distance fog, so a mountain far beyond the fog
// range still reads clearly on the horizon. Kept in Resources so builds always include it.
Shader "JeepneyRush/Backdrop"
{
    Properties
    {
        _BaseMap ("Palette", 2D) = "white" {}
        _HazeColor ("Haze colour", Color) = (0.76, 0.88, 0.95, 1)
        _HazeBottom ("Haze at the foot", Range(0, 1)) = 0.6
        _HazeTop ("Haze at the summit", Range(0, 1)) = 0.25
        _Height ("Height (m)", Float) = 70
        _LightDir ("Sun direction", Vector) = (0.4, 0.8, -0.45, 0)
        _Tint ("Light tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _HazeColor;
                half _HazeBottom;
                half _HazeTop;
                float _Height;
                float4 _LightDir;
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half shade : TEXCOORD1;
                half haze : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                float3 n = normalize(TransformObjectToWorldNormal(i.normalOS));
                o.shade = (half)(0.55 + 0.45 * saturate(dot(n, normalize(_LightDir.xyz))));
                o.haze = (half)lerp(_HazeBottom, _HazeTop, saturate(i.positionOS.y / max(1.0, _Height)));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * i.shade * _Tint.rgb;
                return half4(lerp(c, _HazeColor.rgb, i.haze), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _HazeColor;
                half _HazeBottom;
                half _HazeTop;
                float _Height;
                float4 _LightDir;
                half4 _Tint;
            CBUFFER_END

            float4 vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
