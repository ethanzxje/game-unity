// TextMeshPro SDF text for the world-space UI (06-ui-ux.md): same draw rules as MyVrGame/UIPanel (ZTest Always,
// Overlay+20) so labels never sink behind the panel or the world. Minimal SDF: face only (no outline, underlay or
// glow); edge width from screen-space derivatives so text stays crisp at any distance. Bold comes from TMP's sign
// bit in uv0.w (weight from _WeightNormal / _WeightBold, as in TMP's own shaders).
Shader "MyVrGame/UIText"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1, 1, 1, 1)
        _FaceDilate ("Face Dilate", Range(-1, 1)) = 0
        _GradientScale ("Gradient Scale", Float) = 5
        _TextureWidth ("Texture Width", Float) = 512
        _TextureHeight ("Texture Height", Float) = 512
        _WeightNormal ("Weight Normal", Float) = 0
        _WeightBold ("Weight Bold", Float) = 0.5
        _ScaleRatioA ("Scale Ratio A", Float) = 1
        _ScaleRatioB ("Scale Ratio B", Float) = 1
        _ScaleRatioC ("Scale Ratio C", Float) = 1
        _OutlineWidth ("Outline Width", Range(0, 1)) = 0
        _OutlineSoftness ("Outline Softness", Range(0, 1)) = 0
        _Sharpness ("Sharpness", Range(-1, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Overlay+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "UIText"
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _FaceColor;
                float _FaceDilate;
                float _GradientScale;
                float _TextureWidth;
                float _TextureHeight;
                float _WeightNormal;
                float _WeightBold;
                float _ScaleRatioA;
                float _ScaleRatioB;
                float _ScaleRatioC;
                float _OutlineWidth;
                float _OutlineSoftness;
                float _Sharpness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float threshold : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color * _FaceColor;
                output.uv = input.uv0.xy;
                float bold = input.uv0.w < 0.0 ? 1.0 : 0.0;
                float weight = lerp(_WeightNormal, _WeightBold, bold) / 4.0;
                weight = (weight + _FaceDilate) * _ScaleRatioA * 0.5;
                output.threshold = 0.5 - weight;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float sdf = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float w = max(fwidth(sdf) * 0.75, 1e-4);
                float a = smoothstep(input.threshold - w, input.threshold + w, sdf);
                return half4(input.color.rgb, input.color.a * a);
            }
            ENDHLSL
        }
    }
}
