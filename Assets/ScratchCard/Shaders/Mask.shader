Shader "ScratchCard/Mask"
{
    Properties
    {
        _MainTex ("Main", 2D) = "white" {}
        _MaskTex ("Mask", 2D) = "black" {}
        _Offset ("Offset", Vector) = (0, 0, 1, 1)
        _EdgeColor ("Scratch Edge Color", Color) = (0.19, 0.10, 0.055, 1)
        _EdgeWidth ("Scratch Edge Width (Mask Pixels)", Range(0, 8)) = 2
    }

    SubShader
    {
        Tags {"Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane"}
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma fragmentoption ARB_precision_hint_fastest
            #include "UnityCG.cginc"

            uniform sampler2D _MainTex;
            uniform sampler2D _MaskTex;
            uniform float4 _MainTex_ST;
            uniform float4 _MaskTex_ST;
            uniform float4 _Offset;
            uniform float4 _MaskTex_TexelSize;
            uniform float4 _EdgeColor;
            uniform float _EdgeWidth;

            struct app2vert
            {
                float4 position: POSITION;
                half4 color: COLOR;
                float2 texcoord: TEXCOORD0;
            };

            struct vert2frag
            {
                float4 position: SV_POSITION;
                half4 color: COLOR;
                float2 texcoord: TEXCOORD0;
            };

            vert2frag vert(app2vert input)
            {
                vert2frag output;
                output.position = UnityObjectToClipPos(input.position);
				output.color = input.color;
                output.texcoord = TRANSFORM_TEX(input.texcoord, _MainTex);
                return output;
            }

            float4 frag(vert2frag input) : COLOR
            {
                float2 uv = input.texcoord;
                float2 artUV = _Offset.xy + uv * _Offset.zw;
                float4 sand = tex2D(_MainTex, artUV) * input.color;

                float erased = tex2D(_MaskTex, uv).r;
                float2 up = float2(0.0, abs(_MaskTex_TexelSize.y) * _EdgeWidth);
                float erasedAbove = tex2D(_MaskTex, saturate(uv + up)).r;

                float opening = smoothstep(0.35, 0.65, erased);
                float openingAbove = smoothstep(0.35, 0.65, erasedAbove);

                float sandAlpha = sand.a * (1.0 - opening);
                float shadowAlpha = opening * (1.0 - openingAbove)
                                * _EdgeColor.a * sand.a;

                float alpha = sandAlpha + shadowAlpha;
                float3 color = (sand.rgb * sandAlpha + _EdgeColor.rgb * shadowAlpha)
                            / max(alpha, 0.0001);

                return float4(color, alpha);
            }
            ENDCG
        }
    }
}