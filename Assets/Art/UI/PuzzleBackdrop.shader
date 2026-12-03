Shader "OneHandPuzzle/Puzzle Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Landscape", 2D) = "white" {}
        _LightHaze ("Light haze", Color) = (0.94, 0.96, 0.88, 1)
        _WarmHaze ("Warm haze", Color) = (0.99, 0.95, 0.87, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 _LightHaze;
            half4 _WarmHaze;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 screen : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(appdata_full input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.screen = ComputeScreenPos(output.position);
                output.uv = input.texcoord.xy;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // A fixed soft focus keeps fine foliage detail behind the puzzle plane.
                float2 stepUV = abs(_MainTex_TexelSize.xy) * 5;
                float2 x = float2(stepUV.x, 0);
                float2 y = float2(0, stepUV.y);
                half3 landscape = tex2D(_MainTex, input.uv).rgb * 4;
                landscape += (tex2D(_MainTex, input.uv - x).rgb + tex2D(_MainTex, input.uv + x).rgb
                            + tex2D(_MainTex, input.uv - y).rgb + tex2D(_MainTex, input.uv + y).rgb) * 2;
                landscape += tex2D(_MainTex, input.uv - x - y).rgb + tex2D(_MainTex, input.uv + x - y).rgb
                           + tex2D(_MainTex, input.uv - x + y).rgb + tex2D(_MainTex, input.uv + x + y).rgb;
                landscape *= 0.0625;
                half luminance = dot(landscape, half3(0.2126, 0.7152, 0.0722));
                landscape = lerp(luminance.xxx, landscape, 0.62);

                float2 screen = input.screen.xy / input.screen.w;
                float2 offset = (screen - float2(0.5, 0.54)) * float2(1.7, 1.4);
                half center = saturate(1 - dot(offset, offset));
                half footer = 1 - smoothstep(0, 0.28, screen.y);
                half header = smoothstep(0.72, 1, screen.y);
                half haze = max(0.39 + 0.20 * center, 0.77 * max(footer, header));
                half3 tint = lerp(_WarmHaze.rgb, _LightHaze.rgb, smoothstep(0.05, 0.8, screen.y));
                return half4(lerp(landscape, tint, haze), 1) * input.color;
            }
            ENDCG
        }
    }
}
