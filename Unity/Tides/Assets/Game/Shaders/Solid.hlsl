// Vertex data and helpers shared by all surfaces.
#ifndef TIDES_SOLID
#define TIDES_SOLID
#include "Light.hlsl"

struct Vin
{
	float3 at:POSITION;
	float3 normal:NORMAL;
	float4 tangent:TANGENT;
	float4 color:COLOR;
	float2 uv:TEXCOORD0;
	float2 uv2:TEXCOORD1;
#if defined(BONES)
	float4 bone:TEXCOORD2;
	float4 weight:TEXCOORD3;
#endif
#if defined(CROWD)
	uint id:SV_InstanceID;
#endif
};
struct Vary
{
	float4 clip:SV_Position;
	float3 world:TEXCOORD0;
	float3 normal:TEXCOORD1;
	float4 color:COLOR;
	float4 uv:TEXCOORD2;
	float4 more:TEXCOORD3;
	float4 tangent:TEXCOORD4;
	nointerpolation float4 flat_:TEXCOORD5;
	nointerpolation float3 root:TEXCOORD6;
};

#if defined(CROWD)
float4x4 _Node;
StructuredBuffer<float4> _Places; // three rows per copy
StructuredBuffer<float4> _Tints;  // colour and free numbers per copy
float4 _CrowdMore;                // x = has colours, y = has free numbers
#endif
#if defined(BONES)
StructuredBuffer<float4> _Bones;
#endif

float4x4 ModelOf(Vin v)
{
#if defined(CROWD)
	uint k=v.id*3;
	return mul(_Node,float4x4(_Places[k],_Places[k+1],_Places[k+2],float4(0.,0.,0.,1.)));
#else
	return unity_ObjectToWorld;
#endif
}
float4 FreeOf(Vin v)
{
#if defined(CROWD)
	return _CrowdMore.y>.5?_Tints[v.id*2+1]:0.;
#else
	return 0.;
#endif
}
void Pose(inout Vin v)
{
#if defined(BONES)
	float3 p=0.,n=0.,t=0.;
	uint from=FREE_NUMBER*3;
	[unroll]for(int i=0;i<4;i++)
	{
		uint k=from+(uint)(v.bone[i]+.5)*3;
		float3x4 m=float3x4(_Bones[k],_Bones[k+1],_Bones[k+2]);
		p+=mul(m,float4(v.at,1.))*v.weight[i];
		n+=mul((float3x3)m,v.normal)*v.weight[i];
		t+=mul((float3x3)m,v.tangent.xyz)*v.weight[i];
	}
	v.at=p;v.normal=n;v.tangent.xyz=t;
#endif
}
float3 TurnNormal(float4x4 m,float3 n)
{
	float3 x=float3(m._11,m._21,m._31),y=float3(m._12,m._22,m._32),z=float3(m._13,m._23,m._33);
	return normalize(x*n.x/max(dot(x,x),1e-12)+y*n.y/max(dot(y,y),1e-12)+z*n.z/max(dot(z,z),1e-12)+float3(0.,1e-9,0.));
}

// Two columns times a vector, as in GLSL.
float2 columns(float2 a,float2 b,float2 v){return a*v.x+b*v.y;}
#endif
