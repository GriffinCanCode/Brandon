Shader "Brandon/HorrorVertexLit"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        
        [Header(Horror Lighting)]
        _DarknessBias ("Darkness Bias", Range(0, 1)) = 0.3
        _ShadowHardness ("Shadow Hardness", Range(0, 1)) = 0.7
        _AmbientMin ("Minimum Ambient", Range(0, 0.2)) = 0.02
        _FearTint ("Fear Tint", Color) = (0.2, 0.05, 0.05, 1)
        _FearAmount ("Fear Amount", Range(0, 1)) = 0
        
        [Header(Rim Light)]
        _RimColor ("Rim Color", Color) = (0.1, 0.15, 0.3, 1)
        _RimPower ("Rim Power", Range(1, 10)) = 4
        _RimIntensity ("Rim Intensity", Range(0, 2)) = 0.5
        
        [Header(Fog Integration)]
        _FogInfluence ("Fog Influence", Range(0, 2)) = 1
        
        [Header(Vertex Animation)]
        _WindStrength ("Wind Strength", Range(0, 0.5)) = 0.05
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1
        _WindDirection ("Wind Direction", Vector) = (1, 0, 0.5, 0)
    }
    
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        
        Pass
        {
            Name "HorrorForward"
            Tags { "LightMode"="UniversalForward" }
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float3 viewDirWS : TEXCOORD5;
                float fogFactor : TEXCOORD6;
                float4 vertexLight : TEXCOORD7;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 8);
            };
            
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _NormalStrength;
                float _DarknessBias;
                float _ShadowHardness;
                float _AmbientMin;
                float4 _FearTint;
                float _FearAmount;
                float4 _RimColor;
                float _RimPower;
                float _RimIntensity;
                float _FogInfluence;
                float _WindStrength;
                float _WindSpeed;
                float4 _WindDirection;
            CBUFFER_END
            
            // Horror-optimized vertex lighting calculation
            float4 CalculateVertexLighting(float3 positionWS, float3 normalWS)
            {
                float4 vertexLight = float4(0, 0, 0, 1);
                
                #ifdef _ADDITIONAL_LIGHTS
                uint lightsCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightsCount; ++i)
                {
                    Light light = GetAdditionalLight(i, positionWS);
                    float NdotL = saturate(dot(normalWS, light.direction));
                    
                    // Apply shadow hardness for dramatic shadows
                    NdotL = lerp(NdotL, step(0.5 - _ShadowHardness * 0.5, NdotL), _ShadowHardness);
                    
                    // Apply darkness bias
                    NdotL = NdotL * (1 - _DarknessBias) + _AmbientMin;
                    
                    vertexLight.rgb += light.color * light.distanceAttenuation * NdotL;
                }
                #endif
                
                return vertexLight;
            }
            
            // Wind animation for foliage
            float3 ApplyWind(float3 positionOS, float4 vertexColor)
            {
                float windPhase = _Time.y * _WindSpeed;
                float3 windDir = normalize(_WindDirection.xyz);
                
                // Use vertex color alpha as wind influence mask
                float windMask = vertexColor.a;
                
                float windNoise = sin(windPhase + positionOS.x * 2) * 
                                  cos(windPhase * 0.7 + positionOS.z * 1.5);
                
                return positionOS + windDir * windNoise * _WindStrength * windMask;
            }
            
            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                
                // Apply wind animation
                float3 animatedPos = ApplyWind(input.positionOS.xyz, input.color);
                
                VertexPositionInputs posInputs = GetVertexPositionInputs(animatedPos);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                
                output.normalWS = normInputs.normalWS;
                output.tangentWS = normInputs.tangentWS;
                output.bitangentWS = normInputs.bitangentWS;
                
                output.viewDirWS = GetWorldSpaceViewDir(posInputs.positionWS);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                
                // Pre-calculate vertex lighting for performance
                output.vertexLight = CalculateVertexLighting(output.positionWS, output.normalWS);
                
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(output.normalWS, output.vertexSH);
                
                return output;
            }
            
            float4 frag(Varyings input) : SV_Target
            {
                // Sample textures
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;
                float3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv), _NormalStrength);
                
                // Transform normal to world space
                float3x3 TBN = float3x3(input.tangentWS, input.bitangentWS, input.normalWS);
                float3 normalWS = normalize(mul(normalTS, TBN));
                
                // Main light with horror-style shadows
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                
                // Hard shadow edges for dramatic effect
                NdotL = lerp(NdotL, step(0.5 - _ShadowHardness * 0.5, NdotL), _ShadowHardness);
                NdotL = NdotL * (1 - _DarknessBias);
                
                // Apply shadow attenuation
                float shadow = mainLight.shadowAttenuation;
                shadow = lerp(shadow, step(0.5, shadow), _ShadowHardness * 0.5);
                
                float3 mainLighting = mainLight.color * NdotL * shadow;
                
                // Ambient lighting with darkness bias
                float3 ambient = SampleSH(normalWS);
                ambient = max(ambient, _AmbientMin);
                ambient *= (1 - _DarknessBias);
                
                // Combine main light + vertex lights + ambient
                float3 lighting = mainLighting + input.vertexLight.rgb + ambient;
                
                // Rim light for creepy silhouettes
                float3 viewDir = normalize(input.viewDirWS);
                float rim = 1.0 - saturate(dot(viewDir, normalWS));
                rim = pow(rim, _RimPower);
                float3 rimLight = _RimColor.rgb * rim * _RimIntensity;
                
                // Fear tint application
                float3 finalColor = albedo.rgb * lighting + rimLight;
                finalColor = lerp(finalColor, finalColor * _FearTint.rgb, _FearAmount);
                
                // Desaturate slightly during fear
                float luma = dot(finalColor, float3(0.299, 0.587, 0.114));
                finalColor = lerp(finalColor, float3(luma, luma, luma) * _FearTint.rgb, _FearAmount * 0.3);
                
                // Apply fog with enhanced influence
                finalColor = MixFog(finalColor, input.fogFactor * _FogInfluence);
                
                return float4(finalColor, albedo.a);
            }
            ENDHLSL
        }
        
        // Shadow caster pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            
            ZWrite On
            ZTest LEqual
            ColorMask 0
            
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };
            
            float3 _LightDirection;
            
            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return output;
            }
            
            float4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
        
        // Depth pass
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            
            ZWrite On
            ColorMask 0
            
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            
            struct Attributes
            {
                float4 positionOS : POSITION;
            };
            
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };
            
            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            
            float4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    
    FallBack "Universal Render Pipeline/Lit"
}
