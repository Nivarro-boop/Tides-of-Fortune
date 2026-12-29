// Surface library shared by houses, ships, props, animals and people.
// Vertex colour = average tint (sRGB), alpha = layer of the texture arrays plus 32 * dye slot, UV = metres.
#ifndef TIDES_MATTER
#define TIDES_MATTER
#include "Frame.hlsl"
// Unity keeps pictures with the lowest row first.
#define UP(q) float3((q).x,-(q).y,(q).z)
Texture2DArray matter_albedo;SamplerState sampler_matter_albedo;
Texture2DArray matter_normal;SamplerState sampler_matter_normal;
Texture2DArray matter_orm;SamplerState sampler_matter_orm;
#include "MatterLayers.hlsl"

// Tangent frame for projected UVs on the generated meshes.
float3 relief(float3 pos,float3 n,float2 uv,float2 bump,float strength)
{
	float3 dx=ddx(pos),dy=ddy(pos);
	float2 u=ddx(uv),v=ddy(uv);
	float3 a=cross(dy,n),b=cross(n,dx);
	float3 tangent=a*u.x+b*v.x,bitangent=a*u.y+b*v.y;
	float inv=rsqrt(max(1e-16,max(dot(tangent,tangent),dot(bitangent,bitangent))));
	float2 slope=(bump*2.-1.)*strength;
	return normalize(n+inv*(tangent*slope.x-bitangent*slope.y));
}
float patina(float3 color,float mean){return clamp(dot(color,float3(.299,.587,.114))/mean,.32,1.58);}

// Parts without a named surface are told apart by their colour.
int matter_layer(float4 c)
{
	int code=(int)round(c.a*255.);
	if(code<255)return code&31;
	float gold=smoothstep(.72,.9,c.r)*smoothstep(.46,.61,c.g)*(1.-smoothstep(.32,.44,c.b));
	float iron=(1.-smoothstep(.22,.37,c.r))*smoothstep(.015,.095,c.b-c.r);
	return gold>.5?15:(iron>.5?3:2);
}
void matter(float3 pos,float3 n,float2 uv,int layer,float3 tint,out float3 albedo,out float3 normal,out float3 orm)
{
	float4 trait=TRAIT[layer];
	float3 q=float3(uv*trait.a,layer);
	float3 grain=matter_albedo.Sample(sampler_matter_albedo,UP(q)).rgb*trait.rgb;
	float grey=dot(grain,float3(.2126,.7152,.0722));
	albedo=tint*clamp(lerp(grey.xxx,grain,EXTRA[layer].y),0.,2.8);
	normal=relief(pos,n,uv,matter_normal.Sample(sampler_matter_normal,UP(q)).rg,EXTRA[layer].x);
	orm=matter_orm.Sample(sampler_matter_orm,UP(q)).rgb;
}
// Slow variation in the world, so long walls and roofs never look stamped.
float weathering(float3 world)
{
	float a=matter_albedo.Sample(sampler_matter_albedo,UP(float3(world.xz*.047+world.y*float2(.031,.053),0.))).g*TRAIT[0].g;
	float b=matter_albedo.Sample(sampler_matter_albedo,UP(float3(world.zx*.213+world.y*float2(.17,.09),0.))).r*TRAIT[0].r;
	return clamp(1.+(a-1.)*3.4+(b-1.)*2.2,.72,1.26);
}
#endif
