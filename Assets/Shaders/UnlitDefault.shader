Shader "Miro/UnlitDefault"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Cutoff ("_Cutoff", Range(0,1)) = 0.5
        _Color ("_Color", Color) = (1,1,1,1)
        
    }
    SubShader
    {        
        Tags { 
            "RenderType" = "Opaque"
            "LightMode" = "ForwardBase"
        }

        LOD 200
        ZWrite On
        AlphaToMask On


        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"
            #include "AutoLight.cginc"


            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal: NORMAL;
                float4 _ShadowCoord : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };


            struct v2f
            {
                fixed4 color: COLOR;
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal: TEXCOORD1;
                float3 worldNormal: TEXCOORD2;
                float3 viewDir: TEXCOORD3;
                float3 posWorld: TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID 
                UNITY_FOG_COORDS(5)
                UNITY_SHADOW_COORDS(6)
                float cameraDist: TEXCOORD7;
                float screenDist: TEXCOORD8;
				float originalWeight: TEXCOORD9;
            };



            sampler2D _MainTex;
            float4 _HeightFogColor;
            float _HeightFogHeight;
            float _HeightFogCameraDist;
            float _HeightFogGradientRate;
            float _HeightFogHeightOffset;
            float _HeightFogCameraDivider;
            float4 _MainTex_ST;
            float _DayValue;
            float _Cutoff;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                

                float3 worldSpacePos = mul(unity_ObjectToWorld, v.vertex);
                float4 posWorld = mul(unity_ObjectToWorld, v.vertex);




                o.posWorld = posWorld.xyz;
                o.screenDist = distance(_WorldSpaceCameraPos, worldSpacePos);
                o.cameraDist = (o.screenDist+_HeightFogCameraDist)/350 - _HeightFogCameraDist/4;

                
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - worldSpacePos;
                float ypos = max(o.posWorld.y, 0);
                float yCloudAlpha = saturate(ypos/_HeightFogHeight);
                float fogvalue = (1-yCloudAlpha) * (max( _WorldSpaceCameraPos.y - o.posWorld.y, 0) + _HeightFogHeightOffset)/_HeightFogGradientRate;
                o.originalWeight = saturate(fogvalue * ((o.cameraDist + _HeightFogCameraDist)/_HeightFogCameraDivider) * 1.35) * 0.9;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);

                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                return o;
            }


            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 col = tex2D(_MainTex, i.uv);
                float originalAlpha = col.a;
                col = col * saturate(max(_DayValue, 0.975));
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.posWorld);
                attenuation = attenuation * attenuation;
                col = (col + attenuation*col)/2;
                
                float originalWeight = i.originalWeight;
                
                
                UNITY_APPLY_FOG(i.fogCoord, col);
                col = col*(1-originalWeight) + _HeightFogColor*originalWeight;
                col.a = originalAlpha;
                clip(col.a - _Cutoff);
                return col;
            }
            ENDCG
        }
    }
    Fallback "Transparent/Cutout/VertexLit"
}

