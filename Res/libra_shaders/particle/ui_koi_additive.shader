Shader "UIEffect/Koi/Effect/FX_Additive" {
	Properties {
		[HDR]_Color ("Main Color", Color) = (0.5,0.5,0.5,0.5)
		_MainTex ("Particle Texture", 2D) = "white" {}

		[Header(Stencil)]
		[Enum(UnityEngine.Rendering.CompareFunction)]_StencilComp ("Stencil Comparison", Float) = 8
		[IntRange]_Stencil ("Stencil ID", Range(0,255)) = 0
		[Enum(UnityEngine.Rendering.StencilOp)]_StencilOp ("Stencil Operation", Float) = 0
		[IntRange]_StencilWriteMask ("Stencil Write Mask", Range(0,255)) = 255
		[IntRange]_StencilReadMask ("Stencil Read Mask", Range(0,255)) = 255
		_ColorMask ("Color Mask", Float) = 15
	}

	SubShader
	{
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }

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
		Blend SrcAlpha One
		Cull Off Lighting Off ZWrite Off Fog { Color (0,0,0,0) }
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
				o.vertex = UnityObjectToClipPos(v.vertex);
				o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex);
				o.vertexColor = v.vertexColor;
				return o;
			}

			half4 frag (v2f i) : SV_Target
			{
				half4 col = tex2D(_MainTex,i.uv);
				half4 color = col * _Color * i.vertexColor;
				color += color;
				return half4(color);
			}
			ENDCG
		}
	}
}
