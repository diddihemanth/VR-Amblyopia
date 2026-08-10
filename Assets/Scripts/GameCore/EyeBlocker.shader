Shader "Custom/EyeBlocker"
{
    Properties
    {
        _TargetEye ("Target Eye (0=Left, 1=Right, 2=Both)", Int) = 2
    }
    SubShader
    {
        Tags { "Queue"="Overlay+100" "IgnoreProjector"="True" "RenderType"="Transparent" }
        ZTest Always
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata_t {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f {
                float4 vertex : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            int _TargetEye;

            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                
                // _TargetEye: 0 = Left, 1 = Right, 2 = Both
                if (_TargetEye == 2) return fixed4(0, 0, 0, 0); // Both eyes see normal (transparent)
                
                if (unity_StereoEyeIndex == _TargetEye) {
                    return fixed4(0, 0, 0, 1); // Blackout
                } else {
                    return fixed4(0, 0, 0, 0); // Transparent
                }
            }
            ENDCG
        }
    }
}
