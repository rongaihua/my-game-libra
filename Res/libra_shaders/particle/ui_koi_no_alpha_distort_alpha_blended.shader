Shader "UIEffect/Koi/Effect/FX_NoAlphaDistort_AlphaBlended"
{
	Properties
	{
		[HDR]_Color ("Main Color",Color) = (1,1,1,1)
		_MainTex ("Texture", 2D) = "white" {}

		[Header(Stencil)]
		[Enum(UnityEngine.Rendering.CompareFunction)]_StencilComp ("Stencil Comparison", Float) = 8
		[IntRange]_Stencil ("Stencil ID", Range(0,255)) = 0
		[Enum(UnityEngine.Rendering.StencilOp)]_StencilOp ("Stencil Operation", Float) = 0
		[IntRange]_StencilWriteMask ("Stencil Write Mask", Range(0,255)) = 255
		[IntRange]_StencilReadMask ("Stencil Read Mask", Range(0,255)) = 255
	}
	SubShader
	{
		Tags{ "Queue" = "Transparent" "RenderType" = "Transparent" }

		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp] 
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}

		Pass
		{
			Cull Off Lighting Off ZWrite Off
			Blend SrcAlpha OneMinusSrcAlpha
			Cull off
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			half4 _Color;
			float4 _MainTex_ST;
			sampler2D _MainTex;

			struct appdata
			{
				float4 vertex : POSITION;
				half2 uv : TEXCOORD0;
				half4 vertexColor : COLOR;
			};

			struct v2f
			{
				half2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
				half4 vertexColor : COLOR;
			};

			v2f vert (appdata v)
			{
				v2f o;
				o.vertexColor = v.vertexColor;
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				return o;
			}


			half4 frag (v2f i) : SV_Target
			{
				half4 col = tex2D(_MainTex,i.uv) * _Color * i.vertexColor;
				return half4(col.rgb * 2,col.a);
			}
			ENDCG
		}
	}
}
