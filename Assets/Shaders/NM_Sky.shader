// Neon Marimba Selva sky dome (PRD GM-20, TECH-10), drawn on an inside-out sphere around the origin: the palette
// night gradient (horizon to top), the demo's sky over it (_SkyMap, an equirectangular colour map from
// kit/Selva/SelvaSky.py: the warm horizon haze, faint tints; u = 0.5 straight ahead (+Z), v = 0.5 at the horizon),
// a haze band in the fog colour, hashed stars, and the palette ground colour below the horizon. No fog. A large-area
// element: it reads only the palette and one flash-limited channel × SafeMaxBoost (GM-15). Static: nothing scrolls
// or rotates (XR-06). Drawn after the opaque scenery.
Shader "NeonMarimba/NM_Sky"
{
    Properties
    {
        _SkyMap ("Sky Map (equirectangular, sRGB)", 2D) = "black" {}
        _SkyMapWeight ("Sky Map Weight", Range(0, 1)) = 0.85
        _GradientPower ("Gradient Power", Float) = 0.5
        _HazeHeight ("Haze Height (sin elevation)", Range(0.01, 1)) = 0.12
        _HazeBoost ("Haze Brightness", Float) = 1.6
        _BelowFade ("Below-Horizon Fade (sin elevation)", Range(0.01, 1)) = 0.05
        _StarDensity ("Star Density", Range(0, 1)) = 0.25
        _StarGrid ("Star Grid Cells", Float) = 220
        _StarSize ("Star Size (cell fraction)", Range(0.01, 0.5)) = 0.05
        _StarBrightness ("Star Brightness", Float) = 0.7
        _SafeChannel ("Safe Channel (_NM_ChannelsSafe index, -1 = none)", Float) = 6
        _SafeGain ("Safe Gain", Float) = 0.15
        [Toggle] _StarLayers ("Layered Stars (three layers by the map's alpha)", Float) = 0
        _StarRadius ("Layered Star Radius (degrees)", Float) = 0.03
        _StarRadiusBright ("Layered Star Extra Radius, Brightest (degrees)", Float) = 0.045
        _StarLayerDensity ("Layered Star Density", Float) = 1
        _StarColorSpread ("Layered Star Colour Spread", Range(0, 1)) = 0.6
        _MapStarGain ("Map Alpha to Star Density", Float) = 2.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+400" }

        Pass
        {
            Name "NM_Sky"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "NM_Common.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _SkyMapWeight;
                float _GradientPower;
                float _HazeHeight;
                float _HazeBoost;
                float _BelowFade;
                float _StarDensity;
                float _StarGrid;
                float _StarSize;
                float _StarBrightness;
                float _SafeChannel;
                float _SafeGain;
                float _StarLayers;
                float _StarRadius;
                float _StarRadiusBright;
                float _StarLayerDensity;
                float _StarColorSpread;
                float _MapStarGain;
            CBUFFER_END

            TEXTURE2D(_SkyMap);
            SAMPLER(sampler_SkyMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            // Hashed stars on an azimuth × elevation grid, thinned and measured in true angle toward the poles so they
            // stay round and evenly spread; antialiased with the grid's own derivative (from NM_NeonSky, v1.1).
            half Stars(float3 direction, float height)
            {
                float azimuth = atan2(direction.x, direction.z) / 6.2831853 + 0.5;
                float elevation = asin(clamp(direction.y, -1.0, 1.0)) / 3.1415927 + 0.5;
                float2 grid = float2(azimuth * _StarGrid, elevation * _StarGrid * 0.5);
                float2 cell = floor(grid);
                float squash = max(sqrt(saturate(1.0 - direction.y * direction.y)), 0.02);
                float present = step(NM_Hash(cell), _StarDensity * 0.12 * squash);
                float2 center = float2(NM_Hash(cell + 7.1), NM_Hash(cell + 3.7)) * 0.6 + 0.2;
                float d = length((frac(grid) - center) * float2(squash, 1.0));
                float2 gridWidth = fwidth(grid);
                float aa = clamp(max(gridWidth.x * squash, gridWidth.y), 1e-4, 0.25);
                half star = 1.0 - smoothstep(_StarSize - aa, _StarSize + aa, d);
                half brightness = 0.4 + 0.6 * NM_Hash(cell + 11.3);
                // The demo's stars sit mostly 15–60° up.
                return present * star * brightness * smoothstep(0.15, 0.3, height) * (1.0 - smoothstep(0.85, 0.97, height));
            }

            // One octave of the layered stars (the Kiosco realism feature): hashed as Stars() is, sized in true degrees, most
            // faint and a few bright (a steep magnitude spread), each its own colour from blue-white to amber. Static (XR-06).
            half3 StarOctave(float3 direction, float grid, float density, float seed)
            {
                float azimuth = atan2(direction.x, direction.z) / 6.2831853 + 0.5;
                float elevation = asin(clamp(direction.y, -1.0, 1.0)) / 3.1415927 + 0.5;
                float2 g = float2(azimuth * grid, elevation * grid * 0.5);
                float2 cell = floor(g);
                float squash = max(sqrt(saturate(1.0 - direction.y * direction.y)), 0.02);
                float present = step(NM_Hash(cell + seed), density * squash);
                float2 center = float2(NM_Hash(cell + seed + 7.1), NM_Hash(cell + seed + 3.7)) * 0.6 + 0.2;
                float d = length((frac(g) - center) * float2(squash, 1.0));
                float2 gw = fwidth(g);
                float aa = clamp(max(gw.x * squash, gw.y), 1e-4, 0.45);
                float m = NM_Hash(cell + seed + 11.3);
                float magnitude = m * m * m * m;
                float radius = (_StarRadius + _StarRadiusBright * magnitude) * grid / 360.0;
                half core = 1.0 - smoothstep(radius - aa, radius + aa, d);
                half lum = present * core * (0.12 + 0.88 * magnitude);
                float t = NM_Hash(cell + seed + 5.9);
                half3 tint = t < 0.5 ? lerp(half3(0.7, 0.8, 1.0), half3(1.0, 1.0, 1.0), t * 2.0)
                                     : lerp(half3(1.0, 1.0, 1.0), half3(1.0, 0.8, 0.58), t * 2.0 - 1.0);
                return lerp(half3(1.0, 1.0, 1.0), tint, _StarColorSpread) * lum;
            }

            // Three octaves of stars, thickened by the map's alpha (the Milky Way) and hidden where it's 0 (under cloud), fading
            // into the town's glow at the horizon.
            half3 LayeredStars(float3 direction, float height, half visibility)
            {
                float density = _StarLayerDensity * visibility * _MapStarGain;
                half3 stars = StarOctave(direction, _StarGrid, 0.06 * density, 0.0)
                            + StarOctave(direction, _StarGrid * 2.3, 0.07 * density, 17.0) * 0.6
                            + StarOctave(direction, _StarGrid * 5.1, 0.06 * density, 43.0) * 0.35;
                return stars * _StarBrightness * smoothstep(0.0, 0.08, height) * saturate(visibility * 5.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 direction = normalize(input.direction);
                float height = direction.y;
                float t = pow(saturate(height), _GradientPower);
                half3 color = lerp(_NM_SkyHorizon.rgb, _NM_SkyTop.rgb, t);

                // The demo's sky: its map is sampled at mip 0 (no seam where the azimuth wraps behind the player).
                float2 uv = float2(atan2(direction.x, direction.z) / 6.2831853 + 0.5,
                                   asin(clamp(height, -1.0, 1.0)) / 3.1415927 + 0.5);
                half4 mapSample = SAMPLE_TEXTURE2D_LOD(_SkyMap, sampler_SkyMap, uv, 0);
                half3 map = mapSample.rgb;
                color = lerp(color, map, _SkyMapWeight * step(0.0001, dot(map, 1.0)));

                // The haze: the fog colour (which follows the horizon) brightened, strongest at the horizon.
                half haze = 1.0 - smoothstep(0.0, _HazeHeight, abs(height));
                color = lerp(color, _NM_Fog.rgb * _HazeBoost, haze * 0.5);

                if (_StarLayers > 0.5) color += LayeredStars(direction, height, mapSample.a);
                else color += Stars(direction, height) * _StarBrightness;

                // Below the horizon the dome fades into the ground color, under the terrain's far edge.
                color = lerp(color, _NM_GroundColor.rgb, smoothstep(0.0, _BelowFade, -height));

                color *= 1.0 + _SafeGain * NM_SafeChannelBoost((int)round(_SafeChannel));
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
