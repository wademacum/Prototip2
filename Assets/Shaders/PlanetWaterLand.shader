Shader "Custom/PlanetWaterLand"
{
    Properties
    {
        _WaveNormalA ("Wave Normal A", 2D) = "bump" {}
        _WaveNormalB ("Wave Normal B", 2D) = "bump" {}

        _WaveStrength    ("Wave Strength", Range(0,1)) = 0.6
        _WaveSpeed       ("Wave Speed",    Range(0,5)) = 1.0
        _WaveScale       ("Wave Scale",    Range(0.1,10)) = 2.0

        _LandTint   ("Land Tint", Color)  = (1,1,1,1)
        _WaterTint  ("Water Tint", Color) = (1,1,1,1)

        _SpecColor  ("Water Specular Color", Color) = (1,1,1,1)
        _WaterSmoothness ("Water Smoothness", Range(0,1)) = 0.7
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            Cull Back
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase

            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color  : COLOR;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos         : SV_POSITION;
                float3 worldPos    : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float4 color       : COLOR;
            };

            sampler2D _WaveNormalA;
            sampler2D _WaveNormalB;

            float _WaveStrength;
            float _WaveSpeed;
            float _WaveScale;

            float4 _LandTint;
            float4 _WaterTint;
            
            float  _WaterSmoothness;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos         = UnityObjectToClipPos(v.vertex);
                o.worldPos    = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.color       = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);

                float3 baseColor = i.color.rgb;

                // --- SU MASKESİ ---
                float maxRG = max(baseColor.r, baseColor.g);
                float blueDominance = baseColor.b - maxRG;
                float waterMask = saturate(step(0.1, blueDominance));

                // --- DALGA NORMALİ ---
                float3 finalNormal = N;

                if (waterMask > 0.0)
                {
                    float2 uv1 = i.worldPos.xz * _WaveScale + _Time.y * _WaveSpeed;
                    float2 uv2 = i.worldPos.zx * (_WaveScale * 1.3) - _Time.y * (_WaveSpeed * 1.2);

                    float3 n1 = UnpackNormal(tex2D(_WaveNormalA, uv1));
                    float3 n2 = UnpackNormal(tex2D(_WaveNormalB, uv2));

                    float3 waveN = normalize(n1 + n2);
                    finalNormal  = normalize(lerp(N, waveN, _WaveStrength));
                }

                float3 landCol  = baseColor * _LandTint.rgb;
                float3 waterCol = baseColor * _WaterTint.rgb;
                float3 albedo   = lerp(landCol, waterCol, waterMask);

                float NdotL = saturate(dot(finalNormal, L));

                float3 diffuse = albedo * NdotL * _LightColor0.rgb;

                // Specular reflection (sadece suya)
                float3 specular = 0;
                if (waterMask > 0.0)
                {
                    float3 H = normalize(L + V);
                    float specPow = lerp(16.0, 128.0, _WaterSmoothness);
                    float s = pow(saturate(dot(finalNormal, H)), specPow);
                    specular = s * _SpecColor.rgb * _LightColor0.rgb;
                }

                float3 color = diffuse + specular;

                // Ambient
                color += albedo * 0.05;

                return float4(color, 1.0);
            }

            ENDCG
        }
    }

    FallBack "Diffuse"
}
