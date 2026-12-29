Shader "Tides/Captain"
{
	Properties
	{
		[NoScaleOffset] wool("wool",2D)="white"{}
		[NoScaleOffset] leather("leather",2D)="white"{}
		[NoScaleOffset] wool_n("wool_n",2D)="white"{}
		[NoScaleOffset] leather_n("leather_n",2D)="white"{}
		[NoScaleOffset] wool_r("wool_r",2D)="white"{}
		[NoScaleOffset] leather_r("leather_r",2D)="white"{}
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
			float _Unused;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		Texture2D wool,leather,wool_n,leather_n,wool_r,leather_r;
		SamplerState sampler_wool,sampler_wool_n;
		#define PAINT Paint
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 dye=i.color.rgb,c=to_linear(dye),pos=i.world-_Eye.xyz;
			float2 uv=i.uv.xy;
			float detail=1.-smoothstep(6.,24.,length(pos));
			float metal=max(i.uv.z,0.),cloth=i.uv.w;
			// Below zero: -1 skin, -2 hair.
			float hair=step(i.uv.z,-1.5),skin=step(i.uv.z,-.5)-hair;
			float hide=(1.-hair)*(1.-skin)*max(0.,1.-metal-cloth)*smoothstep(.05,.13,dye.r-dye.b)*(1.-smoothstep(.35,.52,dye.r));
			float fabric=patina(wool.Sample(sampler_wool,uv).rgb,.416);
			float leather_value=patina(leather.Sample(sampler_wool,uv).rgb,.205);
			c*=1.+detail*(cloth*(fabric-1.)*.84+hide*(leather_value-1.)*.68);
			float2 bump=lerp(wool_n.Sample(sampler_wool_n,uv).rg,leather_n.Sample(sampler_wool_n,uv).rg,hide);
			s.normal=relief(pos,s.normal,uv,bump,.44*(hide+cloth)*detail);
			s.rough=lerp(.76,.31,metal)+.19*((wool_r.Sample(sampler_wool_n,uv).r-.5)*cloth+(leather_r.Sample(sampler_wool_n,uv).r-.5)*hide);
			// Strands: fine fibres along the hair, matt streaks of light. Skin lets warm light through.
			float fibre=sin(uv.x*95.+sin(uv.y*9.)*1.6)*.5+sin(uv.x*41.+uv.y*5.)*.5;
			c*=1.+hair*detail*.15*fibre;
			s.albedo=c;
			s.metal=metal*.47;
			s.spec=.21+metal*.28+hair*.16+skin*.10;
			s.rough=lerp(s.rough,.47+.08*fibre*detail,hair);
			s.rough=lerp(s.rough,.56,skin);
			s.backlight=c*(skin*float3(.62,.24,.16)+cloth*.10+hair*.12);
			s.rim=.34*cloth+.30*skin+.38*hair;s.rim_tint=.75;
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
