Shader "Tides/Plain"
{
	Properties
	{
		[NoScaleOffset] albedo_texture("albedo_texture",2D)="white"{}
		[NoScaleOffset] normal_texture("normal_texture",2D)="white"{}
		[NoScaleOffset] roughness_texture("roughness_texture",2D)="white"{}
		albedo_color("albedo_color",Vector)=(1,1,1,1)
		shine("shine",Vector)=(0,0,0,0)
		uv1("uv1",Vector)=(1,1,0,0)
		traits("traits",Vector)=(1,0,.5,0)
		look("look",Vector)=(0,0,0,0)
		_Cull("Cull",Float)=2
		_Src("Src",Float)=1
		_Dst("Dst",Float)=0
		_Write("Write",Float)=1
		_Test("Test",Float)=4
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
		Cull [_Cull]
		HLSLINCLUDE
		#pragma target 4.5
		#pragma only_renderers d3d11 metal
		#pragma multi_compile _ CROWD BONES
		
		cbuffer UnityPerMaterial
		{
			float4 albedo_color;   // linear
			float4 shine;          // linear, w = add
			float4 uv1;
			float4 traits;         // roughness, metal, specular, normal strength
			float4 look;           // unshaded, vertex colour, no haze, map
			float _Cull,_Src,_Dst,_Write,_Test;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		Texture2D albedo_texture,normal_texture,roughness_texture;
		SamplerState sampler_albedo_texture;
		#define OWN_COLOR
		#define PAINT Paint
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float4 c=albedo_color;
			if(look.y>.5)c*=float4(look.y>1.5?to_linear(i.color.rgb):i.color.rgb,i.color.a);
			[branch]if(look.w>.5)
			{
				float2 uv=i.uv.xy*uv1.xy+uv1.zw;
				c*=albedo_texture.Sample(sampler_albedo_texture,uv);
				s.rough=roughness_texture.Sample(sampler_albedo_texture,uv).r;
				if(traits.w>0.)s.normal=relief(i.world-_Eye.xyz,s.normal,uv,normal_texture.Sample(sampler_albedo_texture,uv).rg,traits.w);
			}
			s.albedo=c.rgb;alpha=c.a;
			s.rough*=traits.x;s.metal=traits.y;s.spec=traits.z;
			s.emission=shine.rgb;
		}
		float4 Finish(Stuff s,Vary i,float alpha)
		{
			float share=0.;
			float3 c=s.albedo+s.emission;
			if(look.x<.5)c=Shine(s,i.world,i.clip);
			else if(look.z<.5)c=Haze(c,i.world,share);
			// Light that is added fades out in the haze.
			if(shine.w>.5)c=look.z<.5?(s.albedo+s.emission)*(1.-share):s.albedo+s.emission;
			return float4(c,alpha);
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
			Blend [_Src] [_Dst],Zero One
			ZWrite [_Write]
			ZTest [_Test]
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Color
			ENDHLSL
		}
	}
}
