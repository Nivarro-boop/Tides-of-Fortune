Shader "Tides/Figure"
{
	Properties
	{
		[NoScaleOffset] figure_c("figure_c",2D)="white"{}
		[NoScaleOffset] figure_n("figure_n",2D)="white"{}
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

		Texture2D figure_c,figure_n,wool,leather,wool_n,leather_n,wool_r,leather_r;
		SamplerState sampler_figure_c,sampler_wool,sampler_wool_n;
		#define PAINT Paint
		// uv.z: surface (0 picture, 1 wool, 2 leather, 3 metal, 4 linen, 5 strands, 6 striped linen, 7 silk, 8 straw), uv.w: dye slot.
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 dye=to_linear(i.color.rgb),pos=i.world-_Eye.xyz,c=dye;
			float2 uv=i.uv.xy;
			float kind=round(i.uv.z),slot=round(i.uv.w),shade=i.color.a;
			float detail=1.-smoothstep(7.,26.,length(pos));
			float skin=step(abs(slot-1.),.5),hair=step(abs(slot-2.),.5);
			if(kind<.5)
			{
				// Painted pieces: a dyed place holds a quarter of its light against the mean.
				float4 t=figure_c.Sample(sampler_figure_c,uv),n=figure_n.Sample(sampler_figure_c,uv);
				c=lerp(t.rgb,t.rgb*4.*dye,t.a);
				s.normal=relief(pos,s.normal,uv,n.rg,1.15);
				s.rough=n.b;s.metal=n.a*.75;s.spec=.24+n.a*.3+hair*.12;
				if(hair>.5)s.rough=.46;
				s.backlight=c*(skin*float3(.62,.24,.16)+hair*.12);
				s.rim=.26*skin+.34*hair+.16;s.rim_tint=.75;
			}
			else
			{
				float woven=step(kind,1.5)+step(abs(kind-4.),.5)+step(abs(kind-6.),.5),hide=step(abs(kind-2.),.5),metal=step(abs(kind-3.),.5),strand=step(abs(kind-5.),.5),silk=step(abs(kind-7.),.5),straw=step(abs(kind-8.),.5);
				float2 w=uv*(kind>3.5?7.5:4.5);
				if(abs(kind-6.)<.5)
				{
					// Sailor's shirt: pale stripes between the coloured ones.
					float b=frac(uv.y*17.);
					float e=fwidth(uv.y*17.)+.02;
					c=lerp(c,float3(.78,.72,.60),smoothstep(.5-e,.5+e,abs(b-.5)*2.));
				}
				float2 slope=0.;float grain=0.;
				float fabric=patina(wool.Sample(sampler_wool,w).rgb,.416),hidey=patina(leather.Sample(sampler_wool,uv*5.).rgb,.205);
				c*=1.+detail*(woven*(fabric-1.)*(kind>3.5?.30:.62)+hide*(hidey-1.)*.75);
				float2 bump=lerp(wool_n.Sample(sampler_wool_n,w).rg,leather_n.Sample(sampler_wool_n,uv*5.).rg,hide);
				s.normal=relief(pos,s.normal,lerp(w,uv*5.,hide),bump,(hide*.55+woven*.42)*detail);
				float fibre=sin(uv.x*95.+sin(uv.y*9.)*1.6)*.5+sin(uv.x*41.+uv.y*5.)*.5;
				float twist=sin((uv.x*6.2832+uv.y*160.));
				c*=1.+strand*detail*(.16*fibre+.10*twist);
				float weave=sin(uv.x*420.)*sin(uv.y*420.);
				c*=1.+straw*detail*.22*weave;
				s.metal=metal*.82;
				s.spec=.20+metal*.35+strand*.14+silk*.20;
				s.rough=.80-metal*.50-strand*.30-silk*.34-hide*.22+.10*weave*straw;
				s.rough+=.18*((wool_r.Sample(sampler_wool_n,w).r-.5)*woven+(leather_r.Sample(sampler_wool_n,uv*5.).r-.5)*hide);
				s.backlight=c*(woven*.10+silk*.16+strand*.14);
				s.rim=.30*woven+.30*strand+.34*silk+.10*hide;s.rim_tint=.75;
			}
			s.albedo=c*lerp(.42,1.,shade);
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
