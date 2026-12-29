Shader "Tides/Sailcloth"
{
	Properties
	{
		[NoScaleOffset] matter_albedo("matter_albedo",2DArray)=""{}
		[NoScaleOffset] matter_normal("matter_normal",2DArray)=""{}
		[NoScaleOffset] matter_orm("matter_orm",2DArray)=""{}
		fold("fold",Float)=0
		yards("yards",Vector)=(0,0,0,0)
		surface_area("surface_area",Vector)=(1,1,1,1)
		fill("fill",Vector)=(.7,.7,.7,.7)
		onboard("onboard",Float)=0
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
			float4 yards;
			float4 surface_area;
			float4 fill;
			float fold;
			float onboard;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		#define BEND Move
		#define PAINT Paint
		#define CUT Cut
		void Move(inout Vin v,float4x4 m,inout Vary o)
		{
			float3 local=v.at;
			o.more.xyz=local;
			int j=clamp((int)round(v.uv.x),0,3);
			float reef=max(fold,1.-surface_area[j]),load=fill[j];
			float beat=sin(_Now*6.7+v.at.y*3.+v.at.x*2.)*(1.-abs(load))*.064;
			if(j<2)
			{
				v.at.y=lerp(v.at.y,v.uv2.x-.09+.048*sin(local.x*7.),reef);
				v.at.z=lerp(v.at.z,v.uv2.y-.08,reef);
				v.at.z+=(1.-reef)*(beat+.28*(.68-load));
			}
			else
			{
				if(j==2)v.at.y=lerp(v.at.y,v.uv2.x,reef);
				else v.at.z=lerp(v.at.z,v.uv.y,reef);
				v.at.x=v.at.x*(1.-reef)*load+beat*(1.-reef);
			}
			float c=cos(yards[j]),s=sin(yards[j]);
			v.at.xz=columns(float2(c,-s),float2(s,c),v.at.xz-float2(0.,v.uv.y))+float2(0.,v.uv.y);
			v.normal.xz=columns(float2(c,-s),float2(s,c),v.normal.xz);
		}
		float _Casting;
		// On the own deck the cloth in the middle of the picture lets the view through.
		void Cut(Vary i,bool front)
		{
			if(onboard<.5||_Casting>.5)return;
			float2 p=floor(i.clip.xy);
			if(length(i.clip.xy*_Screen.zw-.5)<.215&&mod_(p.x+p.y,3.)!=0.)discard;
		}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			Cut(i,front);
			// Sewn canvas lengths run down the sail, with the light shining through.
			float2 weave=float2(i.uv.x<1.5?i.more.x:i.more.z,-i.more.y);
			float3 orm;
			matter(i.world-_Eye.xyz,s.normal,weave,17,to_linear(i.color.rgb),s.albedo,s.normal,orm);
			s.backlight=s.albedo*.42;
			s.ao=orm.r;s.rough=orm.g;s.lambert=1.;s.shiny=0.;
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
