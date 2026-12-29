// Sun, lamps, sky light, shadows and haze for all solid surfaces.
#ifndef TIDES_LIGHT
#define TIDES_LIGHT
#include "Frame.hlsl"

#define SUNS 4
#define LAMPS 32
float4 _SunDir[SUNS];     // xyz towards the light, w = share in highlights
float4 _SunColor[SUNS];   // rgb times strength
int _SunCount;
float4 _LampAt[LAMPS];    // xyz place, w = 1 / reach
float4 _LampColor[LAMPS]; // rgb times strength, w = share in highlights
float4 _LampMore[LAMPS];  // x = fall-off, y = shadow slot or -1
int _LampCount;

float4 _Dome;             // rgb plain ambient colour, w = strength of sky light
float4 _DomeMix;          // x = share of the sky in ambient light, y = sky reflections on, z = daylight reaches the shaded sides
TextureCube _SkyCube;
TextureCube _DomeCube;
float4 _Fog;              // rgb, w = density
float4 _FogMore;          // x = share of the sky colour, y = near, z = far

Texture2D<float> _Shadow;
SamplerComparisonState sampler_LinearClampCompare;
float4x4 _ShadowAt[4];
float4 _ShadowEnd;        // far end of each step in metres
float4 _ShadowTexel;      // size of a texel in metres per step
float4 _ShadowMore;       // x = on, y = 1 / size of the picture, z = distance where shadows start to fade, w = distance where they end
float4 _ShadowSize;       // width, height, 1 / width, 1 / height
float4 _ShadowLook;       // x = steps, y = blend between steps, z = opacity, w = filter
Texture2D<float> _LampShadow;
float4x4 _LampShadowAt[12];
float4 _LampShadowMore;   // x = 1 / size, y = bias
Texture2D<float> _Corner;
float4 _CornerMore;       // x = on, y = share in direct light, z = how much material shade counts

struct Stuff
{
	float3 albedo,normal,emission,backlight;
	float rough,metal,spec,ao,ao_light,rim,rim_tint,lambert,shiny;
};
Stuff NewStuff()
{
	Stuff s=(Stuff)0;
	s.albedo=1.;s.normal=float3(0.,1.,0.);s.rough=1.;s.spec=.5;s.ao=1.;s.shiny=1.;
	return s;
}

float ShadowTap(float2 uv,float z){return _Shadow.SampleCmpLevelZero(sampler_LinearClampCompare,uv,z);}

float ShadowSoft(float3 p)
{
	float s=0.;
	[branch]if(_ShadowLook.w<.5)s=ShadowTap(p.xy,p.z)*144.;
	else
	{
	// Tent filter over 5 x 5 texels with nine linear comparisons.
	float2 texel=_ShadowSize.zw;
	float2 at=p.xy/texel+.5;
	float2 cell=floor(at),f=at-cell;
	cell=(cell-.5)*texel;
	float2 w0=4.-3.*f,w1=7.,w2=1.+3.*f;
	float2 u0=(3.-2.*f)/w0-2.,u1=(3.+f)/w1,u2=f/w2+2.;
	u0*=texel;u1*=texel;u2*=texel;
	s+=w0.x*w0.y*ShadowTap(cell+float2(u0.x,u0.y),p.z);
	s+=w1.x*w0.y*ShadowTap(cell+float2(u1.x,u0.y),p.z);
	s+=w2.x*w0.y*ShadowTap(cell+float2(u2.x,u0.y),p.z);
	s+=w0.x*w1.y*ShadowTap(cell+float2(u0.x,u1.y),p.z);
	s+=w1.x*w1.y*ShadowTap(cell+float2(u1.x,u1.y),p.z);
	s+=w2.x*w1.y*ShadowTap(cell+float2(u2.x,u1.y),p.z);
	s+=w0.x*w2.y*ShadowTap(cell+float2(u0.x,u2.y),p.z);
	s+=w1.x*w2.y*ShadowTap(cell+float2(u1.x,u2.y),p.z);
	s+=w2.x*w2.y*ShadowTap(cell+float2(u2.x,u2.y),p.z);
	}
	return s/144.;
}

float ShadowStep(int i,float3 world,float3 n,float3 sun)
{
	// A place on the surface moves outwards by about a texel, more when the light grazes it.
	float slope=1.-saturate(dot(n,sun));
	float3 q=world+n*_ShadowTexel[i]*(1.+3.*slope)+sun*_ShadowTexel[i]*.8;
	return ShadowSoft(mul(_ShadowAt[i],float4(q,1.)).xyz);
}

float SunShadow(float3 world,float3 n,float depth)
{
	if(_ShadowMore.x<.5||depth>=_ShadowMore.w)return 1.;
	int steps=(int)_ShadowLook.x,i=0;
	while(i<steps-1&&depth>_ShadowEnd[i])i++;
	float s=ShadowStep(i,world,n,_SunDir[0].xyz);
	if(i<steps-1)
	{
		float start=i>0?_ShadowEnd[i-1]:0.;
		float band=(_ShadowEnd[i]-start)*_ShadowLook.y;
		float k=smoothstep(_ShadowEnd[i]-band,_ShadowEnd[i],depth);
		if(k>.01)s=lerp(s,ShadowStep(i+1,world,n,_SunDir[0].xyz),k);
	}
	s=lerp(s,1.,smoothstep(_ShadowMore.z,_ShadowMore.w,depth));
	return lerp(1.,s,_ShadowLook.z);
}

float LampShadow(int slot,float3 world,float3 n,float3 at)
{
	float3 d=world-at,a=abs(d);
	int face=a.x>a.y&&a.x>a.z?(d.x>0.?0:1):(a.y>a.z?(d.y>0.?2:3):(d.z>0.?4:5));
	float4 p=mul(_LampShadowAt[slot*6+face],float4(world+n*.03,1.));
	p.xyz/=p.w;
	float s=0.;
	float r=_LampShadowMore.x*1.2;
	[unroll]for(int k=0;k<4;k++)s+=_LampShadow.SampleCmpLevelZero(sampler_LinearClampCompare,p.xy+float2((k&1)?r:-r,(k&2)?r:-r)*.5,p.z+_LampShadowMore.y);
	return s*.25;
}

float Pow5(float x){float y=x*x;return y*y*x;}

void OneLight(Stuff s,float3 f0,float3 v,float3 l,float3 color,float shine,inout float3 diffuse,inout float3 gloss)
{
	float nl=dot(s.normal,l),cl=max(nl,0.),nv=max(dot(s.normal,v),1e-4);
	float3 h=normalize(v+l);
	float nh=saturate(dot(s.normal,h)),lh=saturate(dot(l,h));
	float d=cl;
	if(s.lambert<.5)
	{
		float f=2.*lh*lh*s.rough-.5;
		d=cl*(1.+f*Pow5(1.-nv))*(1.+f*Pow5(1.-cl));
	}
	diffuse+=color*d;
	diffuse+=color*(1.-d)*s.backlight;
	if(s.rim>0.)diffuse+=pow(max(1e-4,1.-nv),max(0.,(1.-s.rough)*16.))*s.rim*lerp(1.,s.albedo,s.rim_tint)*color;
	if(cl>0.&&s.shiny>0.)
	{
		float a=max(s.rough*s.rough,1e-3),q=nh*a,k=a/max(1.-nh*nh+q*q,1e-6);
		float g=.5/max(lerp(2.*cl*nv,cl+nv,a),1e-5);
		float3 f=f0+(saturate(dot(f0,16.5))-f0)*Pow5(1.-lh);
		gloss+=min(cl*k*k*g*f*shine,64.)*color*s.shiny;
	}
}

float3 Haze(float3 color,float3 world,out float share)
{
	float3 d=world-_Eye.xyz;
	float dist=length(d);
	share=1.-exp(-dist*_Fog.w);
	float3 fog=_Fog.rgb;
	if(_FogMore.x>0.)
	{
		float3 dir=d/max(dist,1e-4);
		float level=lerp(1.,5.,saturate(1.-dist/_FogMore.z));
		fog=lerp(fog,_SkyCube.SampleLevel(CLAMP,float3(dir.x,max(dir.y,.02),dir.z),level).rgb,_FogMore.x);
	}
	return lerp(color,fog,share);
}
float3 Haze(float3 color,float3 world){float share;return Haze(color,world,share);}

float3 Shine(Stuff s,float3 world,float4 clip)
{
	float3 v=normalize(_Eye.xyz-world);
	float depth=-mul(_View,float4(world,1.)).z;
	float3 f0=lerp((.16*s.spec*s.spec).xxx,s.albedo,s.metal);
	float3 diffuse=0.,gloss=0.;
	for(int i=0;i<_SunCount;i++)
	{
		float3 l=_SunDir[i].xyz;
		float lit=i==0?SunShadow(world,s.normal,depth):1.;
		OneLight(s,f0,v,l,_SunColor[i].rgb*lit,_SunDir[i].w,diffuse,gloss);
	}
	for(int j=0;j<_LampCount;j++)
	{
		float3 d=_LampAt[j].xyz-world;
		float dist=length(d),near=dist*_LampAt[j].w;
		if(near>=1.)continue;
		float cut=near*near;cut=1.-cut*cut;cut*=cut;
		float3 l=d/max(dist,1e-4);
		float power=cut*pow(max(dist,1e-4),-_LampMore[j].x);
		if(_LampMore[j].y>=0.)power*=LampShadow((int)_LampMore[j].y,world,s.normal,_LampAt[j].xyz);
		OneLight(s,f0,v,l,_LampColor[j].rgb*power,_LampColor[j].w,diffuse,gloss);
	}
	float3 ambient=_Dome.rgb;
	if(_DomeMix.x>0.)ambient=lerp(ambient,_DomeCube.SampleLevel(CLAMP,s.normal,0.).rgb*_Dome.w,_DomeMix.x);
	float3 mirrored=0.;
	float nv=max(dot(s.normal,v),1e-4);
	if(_DomeMix.y>0.&&s.shiny>0.)
	{
		float3 r=reflect(-v,s.normal);
		r=lerp(r,s.normal,s.rough*s.rough);
		float horizon=min(1.+dot(r,s.normal),1.);
		mirrored=_SkyCube.SampleLevel(CLAMP,r,sqrt(s.rough)*5.5).rgb*_Dome.w*horizon*horizon;
		float4 c0=float4(-1.,-.0275,-.572,.022),c1=float4(1.,.0425,1.04,-.04);
		float4 q=s.rough*c0+c1;
		float a004=min(q.x*q.x,exp2(-9.28*nv))*q.x+q.y;
		float2 env=float2(-1.04,1.04)*a004+q.zw;
		mirrored*=env.x*f0+env.y*saturate(max(50.*f0.g,s.metal));
	}
	float ao=s.ao,ao_light=lerp(1.,s.ao,s.ao_light);
	if(_CornerMore.x>.5)
	{
		float c=_Corner.SampleLevel(CLAMP,clip.xy*_Screen.zw,0.);
		ao=min(lerp(1.,ao,1.),c)*lerp(1.,max(ao,c),_CornerMore.z);
		ao_light=min(ao_light,lerp(1.,c,_CornerMore.y));
	}
	float3 body=s.albedo*(1.-s.metal);
	float3 color=body*(diffuse*ao_light+ambient*ao)+gloss*ao_light+mirrored*ao+s.emission;
	return Haze(color,world);
}
#endif
