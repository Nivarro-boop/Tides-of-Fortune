// Everything a shader knows about the current picture. All coordinates are those of the rules:
// right-handed, Y up, cameras look along -Z. Pictures start at the top left. Depth runs from 1 (near) to 0 (far).
#ifndef TIDES_FRAME
#define TIDES_FRAME

SamplerState soft_repeat_sampler_TrilinearRepeat;
SamplerState soft_clamp_sampler_TrilinearClamp;
SamplerState hard_clamp_sampler_PointClamp;
#define REPEAT soft_repeat_sampler_TrilinearRepeat
#define CLAMP soft_clamp_sampler_TrilinearClamp
#define POINT_ hard_clamp_sampler_PointClamp

cbuffer UnityPerDraw
{
	float4x4 unity_ObjectToWorld;
	float4x4 unity_WorldToObject;
	float4 unity_LODFade;
	float4 unity_WorldTransformParams;
	float4 unity_RenderingLayer; // y = free number of the renderer: first bone or number of the dye
};
#define FREE_NUMBER asuint(unity_RenderingLayer.y)

float4x4 _View;
float4x4 _InvView;
float4x4 _Proj;
float4x4 _InvProj;
float4x4 _ViewProj;
// xyz place of the camera, w = 1 for the mirrored camera below the water
float4 _Eye;
// width, height, 1 / width, 1 / height
float4 _Screen;
float _Now;
float dusk;

float3 to_linear(float3 c){return lerp(c/12.92,pow(max((c+.055)/1.055,0.),2.4),step(.04045,c));}
float3 to_srgb(float3 c){return lerp(c*12.92,1.055*pow(max(c,0.),1./2.4)-.055,step(.0031308,c));}
float mod_(float a,float b){return a-b*floor(a/b);}
// Distance along the view of a value from the depth picture.
float Far(float depth){float4 q=mul(_InvProj,float4(0.,0.,depth,1.));return -q.z/q.w;}
Texture2D<float> _Deep;   // depth of everything solid
Texture2D _Behind;        // finished picture without water and glass
#endif
