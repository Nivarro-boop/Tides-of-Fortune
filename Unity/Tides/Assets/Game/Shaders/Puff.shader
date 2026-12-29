Shader "Tides/Puff"
{
	// Smoke, spray and mist: blended softly, darker at night.
	Properties
	{
		[NoScaleOffset] tide_noise("tide_noise",2D)="grey"{}
		smoke_tint("smoke_tint",Vector)=(1,1,1,1)
		light("light",Float)=1
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Transparent"}
		Cull Off
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha,Zero One
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			HLSLPROGRAM
			#pragma target 4.5
			#pragma only_renderers d3d11 metal
			#pragma multi_compile _ CROWD
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Billboard.hlsl"
			float4 Frag(Vary i):SV_Target
			{
				return float4(Haze(to_linear(i.tint.rgb*smoke_tint.rgb*light),i.world),Shape(i.uv,i.info)*i.tint.a);
			}
			ENDHLSL
		}
	}
}
