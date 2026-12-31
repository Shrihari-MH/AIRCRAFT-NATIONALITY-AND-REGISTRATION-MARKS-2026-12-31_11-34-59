Shader "Custom/GhostMaterial"
{
    Properties
    {
        _Color ("Ghost Color", Color) = (0.6, 1, 1, 1)
        _Alpha ("Transparency", Range(0,1)) = 0.4

        _GlowStrength ("Glow Strength", Range(0,5)) = 2
        _FresnelPower ("Fresnel Power", Range(0.5,8)) = 3

        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _NoiseStrength ("Noise Strength", Range(0,1)) = 0.3
        _NoiseSpeed ("Noise Speed", Vector) = (0,1,0,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv     : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDir  : TEXCOORD1;
                float2 uv       : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float _Alpha;
            float _GlowStrength;
            float _FresnelPower;

            sampler2D _NoiseTex;
            float _NoiseStrength;
            float4 _NoiseSpeed;

            v2f vert (appdata v)
            {
                v2f o;

                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normalWS = UnityObjectToWorldNormal(v.normal);

                float3 viewPos = UnityWorldSpaceViewDir(worldPos);
                o.viewDir = normalize(viewPos);

                o.uv = v.uv + _Time.y * _NoiseSpeed.xy;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float fresnel =
                    pow(1 - saturate(dot(i.viewDir, normalize(i.normalWS))),
                    _FresnelPower);

                float noise = tex2D(_NoiseTex, i.uv).r;
                noise = lerp(1, noise, _NoiseStrength);

                fixed4 col = _Color;
                col.rgb += fresnel * _GlowStrength;
                col.a = _Alpha * fresnel * noise;

                return col;
            }
            ENDCG
        }
    }
}
