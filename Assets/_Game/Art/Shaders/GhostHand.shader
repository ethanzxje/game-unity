Shader "MyVrGame/GhostHand"
{
    // Ghost hand (07-comfort.md "Hands"): the tracked hand drawn faintly where it really is while the hand visual is
    // held back by a surface. Drawn by a second SkinnedMeshRenderer that shares the hand's bones, so the skinned mesh
    // stands at the held-back visual; _GhostOffset (world, set per renderer by HandVisualClamp) moves it back onto the
    // tracked hand. Unlit rim, no depth test (the tracked hand is usually inside the table or wall), no depth write.
    Properties
    {
        _Color ("Color", Color) = (0.82, 0.9, 1.0, 1)
        _Rim ("Rim: x = fill opacity share, y = rim power", Vector) = (0.25, 2.0, 0, 0)
        _GhostAlpha ("Opacity (set per renderer)", Range(0, 1)) = 0.35
        _GhostOffset ("World offset (set per renderer)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Rim;
                half _GhostAlpha;
                float4 _GhostOffset;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 viewWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 ws = TransformObjectToWorld(IN.positionOS.xyz) + _GhostOffset.xyz;
                OUT.positionCS = TransformWorldToHClip(ws);
                OUT.normalWS = half3(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewWS = half3(GetWorldSpaceNormalizeViewDir(ws));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                half facing = saturate(dot(normalize(IN.normalWS), normalize(IN.viewWS)));
                half rim = pow(1.0h - facing, max(_Rim.y, 0.1h));
                half alpha = _GhostAlpha * lerp(_Rim.x, 1.0h, rim);
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
