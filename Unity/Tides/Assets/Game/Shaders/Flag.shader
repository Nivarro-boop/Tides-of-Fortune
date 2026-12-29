Shader "Tides/Flag"
{
	Properties
	{
		turn("turn",Float)=0
		flutter("flutter",Float)=1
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
			float turn;
			float flutter;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		#define BEND Move
		#define PAINT Paint
		void Move(inout Vin v,float4x4 m,inout Vary o)
		{
			if(v.uv.y>.5)
			{
				float c=cos(turn),s=sin(turn);
				v.at.xz=columns(float2(c,-s),float2(s,c),v.at.xz-float2(0.,v.uv.x))+float2(0.,v.uv.x);
				v.normal.xz=columns(float2(c,-s),float2(s,c),v.normal.xz);
			}
			float3 w=mul(m,float4(v.at,1.)).xyz;
			float s=sin(w.z*3.1+w.y*.65-_Now*3.6)+.5*cos(w.x*4.1-w.z*2.3+_Now*4.);
			v.at.x+=s*.086*flutter;
			v.at.y+=s*.04*flutter;
		}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			s.albedo=pow(max(i.color.rgb,0.),2.2);
			s.backlight=s.albedo*.4;
			s.rough=.89;s.lambert=1.;s.shiny=0.;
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
