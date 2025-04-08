Shader "Miro/UnlitRepeatToplayer"
{

    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _TopTex ("TopTexture", 2D) = "white" {}
        _AO ("AO", 2D) = "white" {}
        _ExtraDetail ("ExtraDetail", 2D) = "white" {}
        _Color ("_Color", Color) = (1,1,1,1)
        _TextureDivider ("_TextureDivider", Float) = 1
        _DetailDivider ("_DetailDivider", Float) = 1
        _CeilingShadow ("_CeilingShadow", Float) = 0
    }

    SubShader
    {        
        // Definindo que esse é um shader opaco (não transparente)
        Tags { 
            "RenderType" = "Opaque"
            "LightMode" = "ForwardBase"
        }
        
        LOD 200
        ZWrite On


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
                float2 triUVx: TEXCOORD10;
	            float2 triUVy: TEXCOORD11;
	            float2 triUVz: TEXCOORD12;
                float2 uv_top: TEXCOORD13;
                float3 triW: TEXCOORD14;
            };



            sampler2D _MainTex;
            sampler2D _TopTex;
            sampler2D _AO;
            sampler2D _ExtraDetail;
            float4 _HeightFogColor;
            float _HeightFogHeight;
            float _HeightFogCameraDist;
            float _HeightFogGradientRate;
            float _HeightFogHeightOffset;
            float _HeightFogCameraDivider;
            float4 _MainTex_ST;
            float4 _AO_ST;
            float4 _ExtraDetail_ST;
            float _TextureDivider;
            float _DetailDivider;
            float _CeilingShadow;
            float _DayValue;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);

                float4 posWorld = mul(unity_ObjectToWorld, v.vertex);
                float3 worldSpacePos = posWorld.xyz;
                o.posWorld = posWorld;
                o.screenDist = distance(_WorldSpaceCameraPos, worldSpacePos);
                o.cameraDist = (o.screenDist+_HeightFogCameraDist)/350 - _HeightFogCameraDist/4;

                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = _WorldSpaceCameraPos - worldSpacePos;
                float ypos = max(o.posWorld.y, 0);
                float yCloudAlpha = saturate(ypos/_HeightFogHeight);
                float fogvalue = (1-yCloudAlpha) * (max( _WorldSpaceCameraPos.y - o.posWorld.y, 0) + _HeightFogHeightOffset)/_HeightFogGradientRate;
                o.originalWeight = saturate(fogvalue * ((o.cameraDist + _HeightFogCameraDist)/_HeightFogCameraDivider) * 1.35) * 0.9;
                o.uv = TRANSFORM_TEX(v.uv, _AO);
                float3 triW = abs(o.worldNormal);
	            o.triW = triW / (triW.x + triW.y + triW.z);
                o.triUVx = TRANSFORM_TEX(o.posWorld.zy, _MainTex);
	            o.triUVy = TRANSFORM_TEX(o.posWorld.xz, _MainTex);
	            o.triUVz = TRANSFORM_TEX(o.posWorld.xy, _MainTex);
                o.uv_top = TRANSFORM_TEX(o.posWorld.xz, _MainTex);
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);

                //o.light = saturate(dot(o.worldNormal, _WorldSpaceLightPos0));

                return o;
            }


            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 albedoX = tex2D(_MainTex, i.triUVx/_TextureDivider);
	            fixed4 albedoY = tex2D(_MainTex, i.triUVy/_TextureDivider);
	            fixed4 albedoZ = tex2D(_MainTex, i.triUVz/_TextureDivider);
                fixed4 col_side = (albedoX * i.triW.x + albedoY * i.triW.y + albedoZ * i.triW.z)* saturate(max(_DayValue, 0.975));
                albedoX = tex2D(_ExtraDetail, i.triUVx/_DetailDivider*0.75);
	            albedoY = tex2D(_ExtraDetail, i.triUVy/_DetailDivider*0.75);
	            albedoZ = tex2D(_ExtraDetail, i.triUVz/_DetailDivider*0.75);
                fixed4 col_side_detail = saturate((albedoX * i.triW.x + albedoY * i.triW.y + albedoZ * i.triW.z)*2);
                fixed4 col_detail = tex2D(_ExtraDetail, i.uv_top/_DetailDivider);
                fixed4 col_top = tex2D(_TopTex, i.uv_top/_TextureDivider) * saturate(max(_DayValue, 0.975));
                col_top *= col_detail;
                col_side *= col_side_detail;
                fixed4 ao = tex2D(_AO, i.uv);
                float dotResult = dot(float3(0.0,1.0,0.0), i.worldNormal)+0.2;
                float downsideMult = (1-abs(min(0, dotResult)/2)) * _CeilingShadow;
                //return downsideMult;
                dotResult = saturate(abs(dotResult));
                fixed4 col = dotResult > 0.9 ? (col_top) : (col_side-col_side*downsideMult);
                col *= ao;
                //fixed4 col = lerp(
                //    col_side, 
                //    col_top, 
                //    saturate( dotResult * dotResult * dotResult * dotResult)
                //    );
                UNITY_LIGHT_ATTENUATION(attenuation, i, i.posWorld);
                attenuation = attenuation * attenuation;
                col = (col + attenuation*col)/2;
                float originalWeight = i.originalWeight;
                UNITY_APPLY_FOG(i.fogCoord, col);
                col = col*(1-originalWeight) + _HeightFogColor*originalWeight;



                return col;
            }
            ENDCG
        }

    }
    FallBack "Standard"
}

