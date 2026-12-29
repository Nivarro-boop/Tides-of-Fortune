Shader "Tides/Sky"
{
	Properties
	{
		[NoScaleOffset] clouds_map("clouds_map",2D)="white"{}
	}
	HLSLINCLUDE
	#pragma target 4.5
	#pragma only_renderers d3d11 metal
	#include "Heaven.hlsl"
	struct Vary{float4 clip:SV_Position;float2 uv:TEXCOORD0;};
	Vary Vert(uint id:SV_VertexID)
	{
		Vary o;
		o.uv=float2((id<<1)&2,id&2);
		o.clip=float4(o.uv.x*2.-1.,1.-o.uv.y*2.,0.,1.);
		return o;
	}
	float3 Dome(float3 dir,bool cube)
	{
		if(dir.y<0.)return horizon_glow(dir)*lerp(1.,.55,saturate(-dir.y*2.5));
		float3 col=clear_sky(dir);
		float light=saturate(dot(sun_dir.xyz,dir));
		float4 c=cloud_layer(dir,cube?2.:0.);
		[branch]if(night>.01&&!cube)
		{
			float2 staruv=dir.xz/(dir.y+.46)*103.;
			float2 cell=floor(staruv);
			float hashy=frac(sin(dot(cell,float2(27.5,50.2)))*3127.12);
			float twinkle=.72+.28*sin(sky_time*2.2+hashy*43.);
			col+=night*step(.972,hashy)*twinkle*(1.-smoothstep(0.,.11,length(frac(staruv)-.5)))*(1.-overcast*.9)*smoothstep(0.,.2,dir.y);
		}
		if(!cube)
		{
			float disc=smoothstep(.99926,.99942,light);
			// The moon is a pale disc with darker seas, the sun a blazing one.
			float3 body=lerp(daylight.rgb*9.,float3(.85,.88,.92)*(.8+.35*clouds_map.SampleLevel(REPEAT,dir.xz*6.,0.).r),night);
			col=lerp(col,max(col,body),disc);
		}
		return lerp(col,c.rgb,c.a);
	}
	ENDHLSL
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline"}
		Cull Off
		ZWrite Off
		Pass
		{
			Name "Behind"
			ZTest LEqual
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 Frag(Vary i):SV_Target
			{
				float2 ndc=float2(i.uv.x*2.-1.,1.-i.uv.y*2.);
				float4 v=mul(_InvProj,float4(ndc,1.,1.));
				return float4(Dome(normalize(mul((float3x3)_InvView,v.xyz/v.w)),false),1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Cube"
			ZTest Always
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			int _Face;
			float4 Frag(Vary i):SV_Target
			{
				float2 p=i.uv*2.-1.;
				float3 d=_Face==0?float3(1.,-p.y,-p.x):_Face==1?float3(-1.,-p.y,p.x):_Face==2?float3(p.x,1.,p.y):_Face==3?float3(p.x,-1.,-p.y):_Face==4?float3(p.x,-p.y,1.):float3(-p.x,-p.y,-1.);
				return float4(Dome(normalize(d),true),1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Dome"
			ZTest Always
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			int _Face;
			TextureCube _SkyCube;
			float4 Frag(Vary i):SV_Target
			{
				float2 p=i.uv*2.-1.;
				float3 d=normalize(_Face==0?float3(1.,-p.y,-p.x):_Face==1?float3(-1.,-p.y,p.x):_Face==2?float3(p.x,1.,p.y):_Face==3?float3(p.x,-1.,-p.y):_Face==4?float3(p.x,-p.y,1.):float3(-p.x,-p.y,-1.));
				float3 side=normalize(cross(abs(d.y)<.9?float3(0.,1.,0.):float3(1.,0.,0.),d)),up=cross(d,side),sum=0.;
				// Directions spread by the cosine give the light that falls on a surface.
				for(int k=0;k<64;k++)
				{
					float r=sqrt((k+.5)/64.),a=k*2.399963;
					sum+=_SkyCube.SampleLevel(CLAMP,side*(r*cos(a))+up*(r*sin(a))+d*sqrt(max(0.,1.-r*r)),4.).rgb;
				}
				return float4(sum/64.,1.);
			}
			ENDHLSL
		}
	}
}
