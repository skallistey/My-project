Shader "MyProject/Ground/Procedural Natural Ground"
{
    Properties
    {
        _GrassColor ("Grass", Color) = (0.19, 0.31, 0.12, 1)
        _GrassLight ("Grass Highlights", Color) = (0.31, 0.43, 0.18, 1)
        _SoilColor ("Exposed Soil", Color) = (0.25, 0.16, 0.085, 1)
        _PathColor ("Dirt Path", Color) = (0.38, 0.27, 0.16, 1)
        _StoneColor ("Small Stones", Color) = (0.43, 0.40, 0.33, 1)
        _DetailScale ("Ground Detail Scale", Range(0.2, 8)) = 2.2
        _PathWidth ("Path Width", Range(0.5, 5)) = 2.2
        _PatchAmount ("Soil Patch Amount", Range(0, 1)) = 0.34
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }
        Pass
        {
            Name "GroundForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_WorldSurfaceMap);
            SAMPLER(sampler_WorldSurfaceMap);
            float4 _WorldSurfaceOrigin;
            float4 _WorldSurfaceSize;
            float _WorldSurfaceMapEnabled;

            CBUFFER_START(UnityPerMaterial)
                half4 _GrassColor;
                half4 _GrassLight;
                half4 _SoilColor;
                half4 _PathColor;
                half4 _StoneColor;
                float _DetailScale;
                float _PathWidth;
                float _PatchAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                output.positionHCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 world = input.positionWS.xz;
                float broad = Noise(world * 0.075);
                float medium = Noise(world * 0.42);
                float fine = Noise(world * (_DetailScale * 2.7));
                float grain = Noise(world * (_DetailScale * 9.0));

                // Organic worn-earth patches break up the uniform green base.
                float patchField = Noise(world * 0.105 + float2(31.7, 8.3));
                float soilMask = smoothstep(0.48, 0.72, patchField) * _PatchAmount;
                soilMask *= smoothstep(0.28, 0.62, medium);

                // A winding main footpath and a thinner branch use absolute world
                // coordinates, so their edges remain continuous between 50 m tiles.
                float mainPathZ = 122.0 + sin(world.x * 0.018) * 18.0
                                       + sin(world.x * 0.051) * 4.5;
                float mainPathDistance = abs(world.y - mainPathZ);
                float mainPathWidth = _PathWidth * (0.82 + Noise(float2(world.x * 0.11, 4.7)) * 0.34);
                float mainPath = 1.0 - smoothstep(mainPathWidth - 0.25, mainPathWidth + 0.55, mainPathDistance);

                float branchX = 238.0 + sin((world.y - 104.0) * 0.024) * 13.0
                                      + sin(world.y * 0.071) * 3.0;
                float branchDistance = abs(world.x - branchX);
                float branchWidth = _PathWidth * 0.58;
                float branch = (1.0 - smoothstep(branchWidth - 0.2, branchWidth + 0.45, branchDistance))
                             * smoothstep(55.0, 82.0, world.y)
                             * (1.0 - smoothstep(170.0, 195.0, world.y));
                float pathMask = saturate(max(mainPath, branch));

                half3 grass = lerp(_GrassColor.rgb, _GrassLight.rgb, saturate((broad * 0.42 + medium * 0.38 + fine * 0.2) * 0.9));
                grass *= 0.88 + fine * 0.18;
                half3 soil = _SoilColor.rgb * (0.78 + medium * 0.25 + grain * 0.12);
                half3 color = lerp(grass, soil, soilMask);
                half3 path = _PathColor.rgb * (0.82 + medium * 0.22 + grain * 0.12);

                // Pebbles and dry-grass flecks are tiny and low contrast.
                float pebbleNoise = Noise(world * 3.4);
                float pebbleMask = smoothstep(0.79, 0.91, pebbleNoise) * (1.0 - pathMask) * 0.34;
                color = lerp(color, _StoneColor.rgb, pebbleMask);
                float grassFleck = smoothstep(0.76, 0.9, Noise(world * 7.2 + 17.0));
                color = lerp(color, _GrassLight.rgb, grassFleck * (1.0 - pathMask) * 0.13);
                color = lerp(color, path, pathMask);

                // Authored cell painting is sampled in absolute world coordinates.
                // The same map therefore lines up across every parked/active 50 m tile.
                float2 surfaceUv = (world - _WorldSurfaceOrigin.xy) / max(_WorldSurfaceSize.xy, float2(0.001, 0.001));
                half4 paintedSurface = SAMPLE_TEXTURE2D(_WorldSurfaceMap, sampler_WorldSurfaceMap, surfaceUv);
                float paintedMask = saturate(paintedSurface.a * _WorldSurfaceMapEnabled);
                half3 paintedColor = paintedSurface.rgb * (0.94 + medium * 0.08 + fine * 0.05);
                color = lerp(color, paintedColor, paintedMask);

                float3 normalWS = normalize(input.normalWS);
                float lighting = 0.84 + 0.16 * saturate(dot(normalWS, normalize(float3(-0.35, 1.0, 0.28))));
                return half4(color * lighting, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
