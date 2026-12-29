Shader "Tides/Abyss"
{
	Properties
	{
		[NoScaleOffset] tide_noise("tide_noise",2D)="white"{}
		time_value("time_value",Float)=0
		daylight("daylight",Float)=1
		ceiling("ceiling",Float)=0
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
			float time_value;
			float daylight;
			float ceiling;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		Texture2D tide_noise;
		#define UNSHADED
		#define PAINT Paint
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float2 uv=i.world.xz;
			float t=time_value;
			float3 a=tide_noise.Sample(REPEAT,uv*.026+float2(t*.008,0.)).rgb;
			float3 b=tide_noise.Sample(REPEAT,uv.yx*.043-float2(t*.01,-t*.004)).rgb;
			float pattern=saturate(.7*a.r+.3*b.b);
			float caustic=(1.-smoothstep(0.,.138,a.g*.46+b.g*.54))*smoothstep(.22,.71,pattern);
			float3 ocean=lerp(float3(.06,.316,.358),float3(.24,.68,.59),pattern);
			if(ceiling>.5)ocean=lerp(float3(.085,.59,.67),float3(.58,.98,.9),pattern);
			s.albedo=to_linear((ocean+float3(.22,.35,.29)*caustic)*(.35+daylight*.65));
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
