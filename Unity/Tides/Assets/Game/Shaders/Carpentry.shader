Shader "Tides/Carpentry"
{
	Properties
	{
		[NoScaleOffset] matter_albedo("matter_albedo",2DArray)=""{}
		[NoScaleOffset] matter_normal("matter_normal",2DArray)=""{}
		[NoScaleOffset] matter_orm("matter_orm",2DArray)=""{}
		recoil("recoil",Float)=0
		wheel_angle("wheel_angle",Float)=0
		yards("yards",Vector)=(0,0,0,0)
		battery("battery",Vector)=(0,0,0,0)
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
			float recoil;
			float wheel_angle;
			float4 yards;
			float4 battery;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		#define BEND Move
		#define PAINT Paint
		void Move(inout Vin v,float4x4 m,inout Vary o)
		{
			o.flat_.w=matter_layer(v.color);
			o.more.x=v.at.y;
			float2 u=v.uv2;
			if(u.x>.5&&u.x<2.5)
			{
				float a=yards[(int)round(u.x)-1],c=cos(a),s=sin(a);
				v.at.xz=columns(float2(c,-s),float2(s,c),v.at.xz-float2(0.,u.y))+float2(0.,u.y);
				v.normal.xz=columns(float2(c,-s),float2(s,c),v.normal.xz);
			}
			if(u.x>3.5)
			{
				float side=sign(u.y);
				v.at.x-=side*max(0.,recoil*side)*.225;
				float a=side<0.?battery.x:battery.y,c=cos(a),s=sin(a);
				float2 pivot=float2(side*(u.x-4.)*10.,abs(u.y)-50.);
				v.at.xz=columns(float2(c,-s),float2(s,c),v.at.xz-pivot)+pivot;
				v.normal.xz=columns(float2(c,-s),float2(s,c),v.normal.xz);
			}
			else if(u.x>2.5)
			{
				float c=cos(wheel_angle),s=sin(wheel_angle);
				v.at.xy=columns(float2(c,s),float2(-s,c),v.at.xy-float2(0.,u.y))+float2(0.,u.y);
				v.normal.xy=columns(float2(c,s),float2(-s,c),v.normal.xy);
			}
		}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 orm;
			matter(i.world-_Eye.xyz,s.normal,i.uv.xy,(int)(i.flat_.w+.5),to_linear(i.color.rgb),s.albedo,s.normal,orm);
			// Planks below the wale stay wet and carry a green tide line.
			float wet=1.-smoothstep(.02,.5,i.more.x);
			s.albedo=lerp(s.albedo,s.albedo*float3(.36,.44,.38),wet*.8);
			s.albedo*=lerp(1.,weathering(i.world-i.root),.8);
			s.ao=orm.r;s.ao_light=.35;s.rough=lerp(orm.g,.22,wet*.7);s.metal=orm.b;s.spec=.4;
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
