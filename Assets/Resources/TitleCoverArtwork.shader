Shader "OneHandPuzzle/UI/TitleCoverArtwork"
{
    Properties
    {
        [PerRendererData] _MainTex ("Character Texture", 2D) = "white" {}
        _WindMask ("Hair (R) and Cloth (G)", 2D) = "black" {}
        _WindStrength ("Wind Strength", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "False" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local_fragment _ COVER_CAST_SHADOW
            #include "UnityCG.cginc"

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            struct FragmentInput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _WindMask;
            float4 _MainTex_TexelSize;
            float2 _WindStrength;
            float _TitleCoverTime;

            FragmentInput Vert(VertexInput input)
            {
                FragmentInput output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half Silhouette(float2 uv)
            {
                float2 inside = step(0, uv) * step(uv, 1);
                return tex2D(_MainTex, uv).a * inside.x * inside.y;
            }

            float2 WindUV(float2 uv)
            {
                // Black on the mask leaves the original texels at their exact positions.
                float2 weight = tex2D(_WindMask, uv).rg * _WindStrength;
                float hairPhase = _TitleCoverTime * 2.05 + uv.x * 3.2 + uv.y * 1.6;
                float clothPhase = _TitleCoverTime * 1.58 + uv.x * 4.1 - uv.y * 2.4 - 1.4;
                float hair = weight.x * (.72 * sin(hairPhase) + .28 * sin(hairPhase * 1.7 + .6));
                float cloth = weight.y * (.76 * sin(clothPhase) + .24 * sin(clothPhase * 1.9));
                float2 offset = float2(hair + cloth * .65, hair * .13 + cloth * .60);
                offset.x *= _MainTex_TexelSize.x / _MainTex_TexelSize.y;
                return uv - offset;
            }

            fixed4 Frag(FragmentInput input) : SV_Target
            {
                float2 uv = WindUV(input.uv);
                #if !defined(COVER_CAST_SHADOW)
                return tex2D(_MainTex, uv) * input.color;
                #else
                // Allow the outline to diffuse as it gets farther from the shoes.
                float2 blur = _MainTex_TexelSize.xy * lerp(1, 21, input.uv.y);
                float2 horizontal = float2(blur.x, 0);
                float2 vertical = float2(0, blur.y);
                half alpha = .24 * Silhouette(uv);
                alpha += .13 * (Silhouette(uv + horizontal) + Silhouette(uv - horizontal)
                    + Silhouette(uv + vertical) + Silhouette(uv - vertical));
                alpha += .06 * (Silhouette(uv + horizontal + vertical) + Silhouette(uv + horizontal - vertical)
                    + Silhouette(uv - horizontal + vertical) + Silhouette(uv - horizontal - vertical));
                alpha *= 1 - .40 * smoothstep(.1, 1, input.uv.y);
                return fixed4(input.color.rgb, input.color.a * alpha);
                #endif
            }
            ENDCG
        }
    }
}
