// Smoke and spark particles. One particle is one copy of a square.
// Free numbers of a copy: x = turn, y = flat on the water, z = shape, w = random value.
#include "Light.hlsl"
cbuffer UnityPerMaterial
{
	float4 smoke_tint; // sRGB like the particle colours
	float light;
};
Texture2D tide_noise;
StructuredBuffer<float4> _Places;
StructuredBuffer<float4> _Tints;
float4x4 _Node;
float4 _CrowdMore;
struct Vin{float3 at:POSITION;float2 uv:TEXCOORD0;uint id:SV_InstanceID;};
struct Vary{float4 clip:SV_Position;float2 uv:TEXCOORD0;nointerpolation float4 tint:TEXCOORD1;nointerpolation float4 info:TEXCOORD2;float3 world:TEXCOORD3;};

Vary Vert(Vin v)
{
	Vary o;
	uint k=v.id*3;
	float4x4 m=mul(_Node,float4x4(_Places[k],_Places[k+1],_Places[k+2],float4(0.,0.,0.,1.)));
	float3 origin=float3(m._14,m._24,m._34);
	float size=length(float3(m._11,m._21,m._31));
	o.tint=_CrowdMore.x>.5?_Tints[v.id*2]:1.;
	o.info=_CrowdMore.y>.5?_Tints[v.id*2+1]:0.;
	float cs=cos(o.info.x),sn=sin(o.info.x);
	float2 c=float2(v.at.x*cs-v.at.y*sn,v.at.x*sn+v.at.y*cs)*size;
	if(o.info.y>.5)o.world=origin+float3(c.x,0.,c.y);
	else o.world=origin+_InvView._11_21_31*c.x+_InvView._12_22_32*c.y;
	o.clip=mul(_ViewProj,float4(o.world,1.));
	o.uv=v.uv;
	return o;
}
// 0 cloud, 1 disc, 2 ring, 3 star.
float Shape(float2 uv,float4 info)
{
	float2 p=uv*2.-1.;
	float r=length(p),kind=info.z;
	if(kind<.5)
	{
		float n=tide_noise.Sample(REPEAT,uv*.37+float2(info.w,info.w*1.7)).r;
		float m=tide_noise.Sample(REPEAT,uv*.81-float2(info.w*2.3,info.w)).b;
		return 1.-smoothstep(.25,1.,r+(n-.5)*.55+(m-.5)*.25);
	}
	if(kind<1.5)return 1.-smoothstep(.4,1.,r);
	if(kind<2.5)return smoothstep(.76,.87,r)*(1.-smoothstep(.9,.99,r));
	float core=pow(max(0.,1.-r),2.2);
	float rays=max(0.,1.-abs(p.x)*8.)*max(0.,1.-abs(p.y));
	rays+=max(0.,1.-abs(p.y)*8.)*max(0.,1.-abs(p.x));
	return saturate(core*1.4+rays*.8);
}
