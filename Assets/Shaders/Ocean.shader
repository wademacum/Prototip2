Shader "Hidden/Ocean"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}

        // Dalga normal haritaları
        _WaveNormalA ("Wave Normal A", 2D) = "bump" {}
        _WaveNormalB ("Wave Normal B", 2D) = "bump" {}

        _WaveStrength ("Wave Strength", Range(0,1)) = 0.6
        _WaveSpeed    ("Wave Speed",    Range(0,5)) = 1.0
        _WaveScale    ("Wave Scale",    Range(0.1,10)) = 2.0

        // Su renkleri
        _ColorA ("Shallow Color", Color) = (0.1, 0.4, 0.6, 1)
        _ColorB ("Deep Color",    Color) = (0.0, 0.05, 0.15, 1)

        // Specular / fresnel / foam
        _SpecColor    ("Specular Color", Color) = (1,1,1,1)
        _Smoothness   ("Smoothness", Range(0,1)) = 0.7
        _FresnelPower ("Fresnel Power", Range(1,8)) = 4
        _FresnelStrength ("Fresnel Strength", Range(0,2)) = 1

        _FoamColor        ("Foam Color", Color) = (1,1,1,1)
        _FoamDepthFactor  ("Foam Depth Factor", Range(0,5)) = 1.5
        _FoamSlopeFactor  ("Foam Slope Factor", Range(0,5)) = 2.0
        _FoamIntensity    ("Foam Intensity", Range(0,2)) = 1.0

        // Derinlik / alpha
        _DepthMultiplier ("Depth Multiplier", Float) = 3
        _AlphaMultiplier ("Alpha Multiplier", Float) = 4

        // Gezegen parametreleri
        _OceanCenter ("Ocean Center", Vector) = (0, 0, 0, 0)
        _OceanRadius ("Ocean Radius", Float) = 1
        _SunDirection ("Sun Direction", Vector) = (0.4, 0.8, 0.3, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos    : SV_POSITION;
                float2 uv     : TEXCOORD0;
                float3 rayDir : TEXCOORD1;
            };

            sampler2D _MainTex;
            sampler2D _CameraDepthTexture;

            sampler2D _WaveNormalA;
            sampler2D _WaveNormalB;

            float4 _ColorA;
            float4 _ColorB;
            float4 _SpecColor;

            float _WaveStrength;
            float _WaveSpeed;
            float _WaveScale;

            float _DepthMultiplier;
            float _AlphaMultiplier;
            float _Smoothness;

            float  _OceanRadius;
            float4 _OceanCenter;
            float4 _SunDirection;

            float  _FresnelPower;
            float  _FresnelStrength;

            float4 _FoamColor;
            float  _FoamDepthFactor;
            float  _FoamSlopeFactor;
            float  _FoamIntensity;

            // Planet worldToLocalMatrix (PlanetGPU'den geliyor)
            float4x4 _WorldToPlanet;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;

                float3 viewVec = mul(unity_CameraInvProjection, float4(v.uv * 2.0 - 1.0, 0.0, -1.0));
                o.rayDir = mul(unity_CameraToWorld, float4(viewVec, 0.0));
                return o;
            }

            // Küre-ray kesişimi
            float2 RaySphere(float3 ro, float3 rd, float3 center, float radius)
            {
                float3 oc = ro - center;
                float b = dot(oc, rd);
                float c = dot(oc, oc) - radius * radius;
                float h = b * b - c;
                if (h < 0.0) return float2(-1.0, 0.0);
                h = sqrt(h);
                float t1 = -b - h;
                float t2 = -b + h;
                return float2((t1 > 0.0 ? t1 : t2), 2.0 * h);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 sceneCol = tex2D(_MainTex, i.uv);

                float3 rayPos = _WorldSpaceCameraPos;
                float3 rayDir = normalize(i.rayDir);

                float rawDepth  = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
                float sceneDepth = LinearEyeDepth(rawDepth);

                float3 oceanCenter = _OceanCenter.xyz;
                float2 hit = RaySphere(rayPos, rayDir, oceanCenter, _OceanRadius);
                float dstToOcean = hit.x;
                float thickness  = hit.y;

                // Kamera küreyi ıskalıyorsa
                if (dstToOcean < 0.0 || thickness <= 0.0 || _OceanRadius <= 0.0)
                    return sceneCol;

                // Daha önce sahnede bir şey varsa, onu geçmesin
                if (dstToOcean > sceneDepth)
                    return sceneCol;

                float waterDepth = min(sceneDepth - dstToOcean, thickness);
                if (waterDepth <= 0.0)
                    return sceneCol;

                // Derinliğe göre renk ve alpha
                float depthT = 1.0 - exp(-waterDepth * _DepthMultiplier / _OceanRadius);
                float alpha  = 1.0 - exp(-waterDepth * _AlphaMultiplier / _OceanRadius);
                alpha = saturate(alpha);

                float4 baseWaterCol = lerp(_ColorA, _ColorB, saturate(depthT));

                // ---------- DALGA & AYDINLATMA ----------
                // Dünya uzayında kesişim noktası
                float3 hitWorld  = rayPos + rayDir * dstToOcean;
                float3 normalWorld = normalize(hitWorld - oceanCenter);

                // Planet local space’e dön (planet dönünce pattern beraber dönsün)
                float3 hitLocal = mul(_WorldToPlanet, float4(hitWorld, 1)).xyz;

                // Dalga UV’leri (Crest benzeri iki normal map layer)
                float time = _Time.y * _WaveSpeed;

                float2 uvA = hitLocal.xz * _WaveScale + float2(time, time * 0.8);
                float2 uvB = hitLocal.zx * (_WaveScale * 1.3) - float2(time * 0.7, time * 0.3);

                float3 nA = UnpackNormal(tex2D(_WaveNormalA, uvA));
                float3 nB = UnpackNormal(tex2D(_WaveNormalB, uvB));
                float3 nWavesLocal = normalize(nA + nB);

                // Local normal → yaklaşık world tangent frame’e projeksiyon
                float3 up = float3(0,1,0);
                float3 tangent   = normalize(cross(up, normalWorld));
                float3 bitangent = normalize(cross(normalWorld, tangent));

                // nWavesLocal.x → tangent, y → bitangent, z → normal
                float3 waveWorld =
                    nWavesLocal.x * tangent +
                    nWavesLocal.y * bitangent +
                    nWavesLocal.z * normalWorld;

                float3 waveNormal = normalize(lerp(normalWorld, waveWorld, _WaveStrength));

                float3 sunDir = normalize(_SunDirection.xyz);
                float3 viewDir = normalize(-rayDir);

                // Diffuse
                float NdotL = saturate(dot(waveNormal, sunDir));
                float3 diffuse = baseWaterCol.rgb * (NdotL + 0.05); // hafif ambient

                // Specular (Blinn-Phong)
                float3 halfDir = normalize(sunDir + viewDir);
                float specPow = lerp(32.0, 256.0, _Smoothness);
                float spec = pow(saturate(dot(waveNormal, halfDir)), specPow);
                float3 specular = spec * _SpecColor.rgb;

                // Fresnel
                float cosTheta = saturate(dot(viewDir, waveNormal));
                float fresnel  = pow(1.0 - cosTheta, _FresnelPower) * _FresnelStrength;

                // Foam: derinlik + eğim (shore & crest hissi)
                float depthNorm = saturate(1.0 - waterDepth / (_OceanRadius * _FoamDepthFactor));
                float slope     = saturate(1.0 - dot(waveNormal, normalWorld)); // kenarlarda artar
                float foamMask  = saturate((depthNorm * _FoamDepthFactor + slope * _FoamSlopeFactor) * _FoamIntensity);
                float3 foamCol  = _FoamColor.rgb;

                float3 litWater = diffuse + specular;

                // Foam’u üstüne bindir
                litWater = lerp(litWater, foamCol, foamMask);

                // Fresnel ile kenarlarda ekstra parlaklık
                litWater += fresnel * baseWaterCol.rgb;

                // Sahne ile karıştır
                float3 finalCol = lerp(sceneCol.rgb, litWater, alpha);

                return float4(finalCol, 1.0);
            }

            ENDCG
        }
    }

    Fallback Off
}
