Shader "Tides/Bark"
{
	Properties
	{
		[NoScaleOffset] matter_albedo("matter_albedo",2DArray)=""{}
		[NoScaleOffset] matter_normal("matter_normal",2DArray)=""{}
		[NoScaleOffset] matter_orm("matter_orm",2DArray)=""{}
		gust("gust",Float)=1
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
		Cull Back
		HLSLINCLUDE
		#pragma target 4.5
		#pragma only_renderers d3d11 metal
		#pragma multi_compile _ CROWD BONES
		
		cbuffer UnityPerMaterial
		{
			float gust;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		#define ONE_SIDED
		#include "Wind.hlsl"
		#define BEND Move
		#define PAINT Paint
		void Move(inout Vin v,float4x4 m,inout Vary o)
		{
			o.flat_=float4(to_linear(v.color.rgb),matter_layer(v.color));
			v.at+=into(m,sway(v.at,o.root,gust));
		}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 orm;
			matter(i.world-_Eye.xyz,s.normal,i.uv.xy,(int)(i.flat_.w+.5),i.flat_.rgb,s.albedo,s.normal,orm);
			s.albedo*=weathering(i.world);
			s.ao=orm.r;s.ao_light=.35;s.rough=orm.g;s.spec=.3;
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
