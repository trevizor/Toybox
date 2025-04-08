Shader "Hidden/PostEffects" {
    Properties {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Threshold ("Threshold", Range(0, 1)) = 0.8
        _Intensity ("Intensity", Range(0, 10)) = 1
        _Intensity_Low ("Intensity_Low", Range(0, 1)) = 0.5
        _Offset ("offset", Range(0, 0.25)) = 1
        _ColorOffset ("ColorOffset", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Threshold;
            float _Intensity;
            float _Intensity_Low;
            float _Offset;
            float4 _ColorOffset;
            float4 curCol;
            float4 _BrightnessOffset;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 pos : SV_POSITION;
            };

            v2f vert (appdata v) {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 GetCloseColors(v2f i, float2 _offset){
                float2 uvPos = i.uv;
                float4 col_aux;
                float brightness;

                uvPos = i.uv + _offset;
                col_aux = saturate(tex2D(_MainTex, uvPos));
                brightness = max(max(col_aux.r, col_aux.g), col_aux.b);
                col_aux = saturate(col_aux) * max(brightness - _Threshold, 0);
                return col_aux;
            }

            float4 frag (v2f i) : SV_Target {
                float4 col = tex2D(_MainTex, i.uv);
                float4 diffVal = float4(0.005,0.005,0.005,0);
                //float4 diffVal = float4(0,0,0,0);
                col -= diffVal;
                col = saturate(col);
                curCol = col;
                float4 original_col = col;
                float offset = _Offset;
                //float angle_offset = offset * 0.70710678118;
                float2 uvPos = i.uv;
                float4 col_aux;
                float brightness;
                //sample some points around pixel to add the effect
                
                col_aux = GetCloseColors(i, float2(0, -offset*3));
                col += float4((col_aux * _Intensity * _Intensity_Low * _Intensity_Low).r, 0,0,0);
                
                col_aux = GetCloseColors(i, float2(0, -offset*2));
                col += float4((col_aux * _Intensity * _Intensity_Low).r, 0,0,0);

                col_aux = GetCloseColors(i, float2(0, -offset));
                col += float4((col_aux * _Intensity).r, 0,0,0);

                
                
                col_aux = GetCloseColors(i, float2(0, offset*3));
                col += float4(0,0,(col_aux * _Intensity * _Intensity_Low * _Intensity_Low).b,0);
                
                col_aux = GetCloseColors(i, float2(0, offset*2));
                col += float4(0,0,(col_aux * _Intensity_Low).b, 0);

                col_aux = GetCloseColors(i, float2(0, offset));
                col += float4(0,0,(col_aux * _Intensity).b, 0);

                
                
                col_aux = GetCloseColors(i, float2(-offset, 0));
                col += float4(0,(col_aux * _Intensity * _Intensity_Low).g,0,0);

                col_aux = GetCloseColors(i, float2(offset, 0));
                col += float4(0,(col_aux * _Intensity * _Intensity_Low).g,0,0);


                
                //uvPos = i.uv;
                //col_aux = tex2D(_MainTex, uvPos); //increases current color sat
                //brightness = max(max(col_aux.r, col_aux.g), col_aux.b);
                //col += saturate(col_aux) * max(brightness - _Threshold, 0) * _Intensity * _Intensity_Low;
                //return curCol;

                col += _ColorOffset; // float4(0.01, -0.005, 0.02,-0.5);
                col += col * _BrightnessOffset.x;
                col += _BrightnessOffset*0.5;
                col += diffVal;
                //col -= (1.15, 1.15, 1.15, 0);
                return saturate(col);
            }

            
            ENDCG
        }
    }
}
