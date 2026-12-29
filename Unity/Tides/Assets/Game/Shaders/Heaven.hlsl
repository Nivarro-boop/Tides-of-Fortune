// Sky colours shared by the sky itself and by its mirror image in the sea. WorldSkyline.cs sets them as linear light.
#include "Frame.hlsl"
Texture2D clouds_map;
#ifndef HEAVEN_BLOCK
#define HEAVEN_BLOCK
float4 sun_dir,top,horizon,cloud,daylight;
float sky_time,night,overcast,evening;
#endif

float3 clear_sky(float3 dir)
{
	float up=saturate(dir.y);
	float light=saturate(dot(sun_dir.xyz,dir));
	float3 col=lerp(horizon.rgb,top.rgb,1.-exp(-up*lerp(3.4,4.6,evening)));
	col=lerp(col,top.rgb*.62,smoothstep(.45,1.,up)*.6);
	// Dust and spray scatter forward: bright around the sun, warm along the evening horizon.
	col+=daylight.rgb*exp(-up*7.)*pow(light,3.)*evening*.55*(1.-overcast*.7);
	col+=daylight.rgb*(pow(light,7.)*.13+pow(light,60.)*.3)*(1.-overcast*.85)*(1.-night*.7);
	return col;
}
float3 horizon_glow(float3 dir){return clear_sky(normalize(float3(dir.x,.012,dir.z)));}

// blur: level of the picture for the wide field, the clouds and their wisps.
// soft: a pixel that covers many clouds sees their mean, not a cut edge.
float cloud_depth(float2 uv,float3 blur,float soft)
{
	float field=clouds_map.SampleLevel(REPEAT,uv*.21+float2(sky_time*.00031,0.),blur.x).b;
	float billow=clouds_map.SampleLevel(REPEAT,uv+float2(sky_time*.0011,sky_time*.0002),blur.y).r;
	float wisp=clouds_map.SampleLevel(REPEAT,uv*3.7+float2(sky_time*.0021,0.),blur.z).g;
	float cover=lerp(.47,.1,overcast)-(field-.5)*.42;
	float d=(billow-cover-(1.-wisp)*.17)*2.3;
	return saturate(.5*(d+sqrt(d*d+soft*soft)));
}
// Clouds are a lit layer 1.5 km up: thickness towards the sun decides between white rims and grey bellies.
float4 cloud_layer(float3 dir,float3 blur,float soft=0.)
{
	float2 uv=dir.xz/(dir.y+.075)*.155;
	float depth=cloud_depth(uv,blur,soft);
	if(depth<=.004)return 0.;
	float2 step_=sun_dir.xz/(abs(sun_dir.y)+.35)*.013;
	float shade=0.;
	[unroll]for(int i=1;i<=4;i++)shade+=cloud_depth(uv+step_*float(i),blur+.5*float(i),soft);
	float lit=exp(-shade*.62)*(1.-depth*.24);
	float light=saturate(dot(sun_dir.xyz,dir));
	float3 belly=lerp(cloud.rgb*float3(.72,.8,.92),horizon.rgb,.3)*lerp(1.,.5,overcast);
	float3 rim=cloud.rgb*lerp(float3(2.5,2.42,2.3),.9,overcast)+daylight.rgb*pow(light,5.)*(1.-depth)*(.55+evening*.7)*(1.-overcast);
	float3 col=lerp(belly,rim,lit);
	float a=smoothstep(.0,.34,depth)*smoothstep(.005,.13,dir.y);
	return float4(lerp(horizon.rgb,col,smoothstep(.02,.3,dir.y)),a);
}
