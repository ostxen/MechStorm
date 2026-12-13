Shader "Hidden/TEngine/AnimationPreviewGrid"
{
    Properties
    {
        _Spacing ("Grid Spacing", Float) = 1
        _FadeEnd ("Fade Distance", Float) = 100
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Back
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float _Spacing;
            float _FadeEnd;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 ground : TEXCOORD0;
                float depth : TEXCOORD1;
            };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(vertex);
                output.ground = mul(unity_ObjectToWorld, vertex).xz;
                output.depth = -UnityObjectToViewPos(vertex).z;
                return output;
            }

            float2 DistanceToLine(float2 cell)
            {
                return abs(frac(cell + 0.5) - 0.5);
            }

            float2 LineCoverage(float2 distanceToLine, float2 pixelSize, float halfWidth)
            {
                // Average the line over a pixel footprint to avoid widening distant lines.
                float2 overlap = min(2.0 * halfWidth, halfWidth + 0.5 * pixelSize - distanceToLine);
                return saturate(overlap / max(pixelSize, 1e-6));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                // Each major square has four subdivisions, with a subtler line at its midpoint.
                float2 cell = input.ground / _Spacing;
                float2 pixelSize = fwidth(cell);
                float2 middleDistance = DistanceToLine(cell * 0.5) * 2.0;
                float2 majorDistance = DistanceToLine(cell * 0.25) * 4.0;
                float2 fine = 0.075 * LineCoverage(DistanceToLine(cell), pixelSize, 0.045);
                fine *= 1.0 - smoothstep(0.16, 0.5, pixelSize);
                float2 middle = 0.115 * LineCoverage(middleDistance, pixelSize, 0.06);
                middle *= 1.0 - smoothstep(0.32, 1.0, pixelSize);
                float2 major = 0.035 * LineCoverage(majorDistance, pixelSize, 0.145)
                    + 0.145 * LineCoverage(majorDistance, pixelSize, 0.075);
                major *= 1.0 - smoothstep(0.64, 2.0, pixelSize);
                float2 lines = max(max(fine, middle), major);
                // Hide either clip edge in grazing orthographic views.
                float nearFade = smoothstep(0.0, _FadeEnd * 0.025, input.depth - _ProjectionParams.y);
                float farFade = 1.0 - smoothstep(_FadeEnd * 0.42, _FadeEnd * 0.98, input.depth);
                return float4(0.58, 0.66, 0.77, max(lines.x, lines.y) * nearFade * farFade);
            }
            ENDCG
        }
    }
}
