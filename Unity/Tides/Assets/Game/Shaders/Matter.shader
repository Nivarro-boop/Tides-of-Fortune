Shader "Tides/Matter"
{
	Properties
	{
		[NoScaleOffset] matter_albedo("matter_albedo",2DArray)=""{}
		[NoScaleOffset] matter_normal("matter_normal",2DArray)=""{}
		[NoScaleOffset] matter_orm("matter_orm",2DArray)=""{}
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
		Cull Off
		HLSLINCLUDE
		#pragma target 4.5
		#pragma only_renderers d3d11 metal
		#pragma multi_compile _ CROWD BONES
		
		cbuffer UnityPerMaterial
		{
			float _Unused;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		// Colours chosen per building: walls, roof, woodwork. Vertices name them through their dye slot.
		StructuredBuffer<float4> _Dyes;
		#define BEND(v,m,o) Slot(v.color,o.flat_)
		#define PAINT Paint
		void Slot(float4 c,inout float4 o)
		{
			int slot=(int)round(c.a*255.)>>5;
			o=float4(to_linear(c.rgb)*(slot>0?_Dyes[FREE_NUMBER*3+slot-1].rgb:1.),matter_layer(c));
		}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 orm;
			matter(i.world-_Eye.xyz,s.normal,i.uv.xy,(int)(i.flat_.w+.5),i.flat_.rgb,s.albedo,s.normal,orm);
			s.albedo*=weathering(i.world);
			s.ao=orm.r;s.ao_light=.35;s.rough=orm.g;s.metal=orm.b;s.spec=.4;
		}
		#include "Passes.hlsl"
		ENDHLSL
		Pass
		{
			Name "Depth"
			Tags {"LightMode"="Depth"}
			ColorMask 0
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Depth
			ENDHLSL
		}
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			ZTest LEqual
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Color
			ENDHLSL
		}
	}
}
