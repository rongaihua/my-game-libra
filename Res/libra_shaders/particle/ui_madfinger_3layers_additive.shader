Shader "UIEffect/MADFINGER/Environment/Scroll 3 Layers additive" {
	Properties {
		_MainTex ("Base layer (RGB)", 2D) = "white" {}
		_DetailTex ("2nd layer (RGB)", 2D) = "white" {}
		_Tex3 ("3nd layer (RGB)", 2D) = "white" {}
		_Param1("xy主纹理移动速度 zw细节纹理移动速度", Vector) = (1,0,1,0)
		_Param2("xy第3纹理移动速度1 zw第3纹理移动速度2", Vector) = (1,0,2,0)
		_Color("Color", Color) = (1,1,1,1)
		_Transparent ("Transparent", Float) = 1.0
		_BottomColor("BottomColoer", Float) = 0

		[Header(Stencil)]
		[Enum(UnityEngine.Rendering.CompareFunction)]_StencilComp ("Stencil Comparison", Float) = 8
		[IntRange]_Stencil ("Stencil ID", Range(0,255)) = 0
		[Enum(UnityEngine.Rendering.StencilOp)]_StencilOp ("Stencil Operation", Float) = 0
		[IntRange]_StencilWriteMask ("Stencil Write Mask", Range(0,255)) = 255
		[IntRange]_StencilReadMask ("Stencil Read Mask", Range(0,255)) = 255
	}

	
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }

		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp] 
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}
		
		Blend SrcAlpha One
		Cull Off Lighting Off ZWrite Off Fog { Color (0,0,0,0) }
		
		LOD 100
		
		
		
		CGINCLUDE
		#include "UnityCG.cginc"

		half4 _Color;
		float4 _MainTex_ST;
		float4 _DetailTex_ST;
		float4 _Tex3_ST;
		
		float4 _Param1;
		float4 _Param2;
		
		float _Transparent;
		float _BottomColor;
		
		sampler2D _MainTex;
		sampler2D _DetailTex;
		sampler2D _Tex3;
		
		
		
	    struct appdata
	    {
	        float4 vertex : POSITION;
	        half4 color : COLOR;
	        float2 texcoord : TEXCOORD0;
	        
	    };

		struct v2f {
			float4 pos : SV_POSITION;
			float4 uv : TEXCOORD0;
			float4 uv2 : TEXCOORD2;
			half4 color : TEXCOORD1;
		};

		
		v2f vert (appdata v)
		{
			v2f o;
			o.pos = UnityObjectToClipPos(v.vertex);
			
			float4 uv1 = float4(TRANSFORM_TEX(v.texcoord,_MainTex), TRANSFORM_TEX(v.texcoord,_DetailTex));
			o.uv = uv1 + frac(_Param1 * _Time.xyxy);
			o.uv2 = TRANSFORM_TEX(v.texcoord,_Tex3).xyxy + frac(_Param2 * _Time.xyxy);
			
			o.color = _Transparent * _Color * v.color;
			return o;
		}
		ENDCG


		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag		
			half4 frag (v2f i) : SV_Target
			{
				half4 o;
				half4 tex = tex2D (_MainTex, i.uv.xy);
				half4 tex2 = tex2D (_DetailTex, i.uv.zw);
				half4 tex3 = tex2D (_Tex3,i.uv2.xy);
				half4 tex4 = tex2D (_Tex3,i.uv2.zw);
				
				o = tex * tex2 * tex3 * tex4 * i.color+_Color*_BottomColor*_Transparent;
							
				return o;
			}
			ENDCG
		}	
	}
}
