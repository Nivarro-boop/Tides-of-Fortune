Shader "Tides/Foliage"
{
	Properties
	{
		[NoScaleOffset] leaves("leaves",2D)="white"{}
		[NoScaleOffset] leaves_n("leaves_n",2D)="white"{}
		gust("gust",Float)=1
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
			float4 leaves_TexelSize;
			float gust;
		};
		#include "Matter.hlsl"
		#include "Solid.hlsl"

		// Leaf cards: soft crown normals, light shining through, wind.
		#include "Wind.hlsl"
		Texture2D leaves;SamplerState sampler_leaves;
		Texture2D leaves_n;SamplerState sampler_leaves_n;
		#define BEND Move
		#define PAINT Paint
		#define CUT Cut
		void Move(inout Vin v,float4x4 m,inout Vary o)
		{
			float3 at=mul(m,float4(v.at,1.)).xyz;
			float beat=at.x*1.7+at.z*1.3+at.y*.9;
			float3 quiver=float3(sin(_Now*2.9+beat),sin(_Now*3.7+beat*1.3)*.7,cos(_Now*2.3+beat*.8))*v.color.a*v.color.a*.034*gust;
			v.at+=into(m,sway(v.at,o.root,gust)+quiver);
			o.color.rgb=v.color.rgb*v.color.rgb;
		}
		float4 Leaf(Vary i)
		{
			float4 leaf=leaves.Sample(sampler_leaves,i.uv.xy);
			// Mip levels average the cut-out away. Give back the lost cover, then keep edges one pixel wide.
			float2 dx=ddx(i.uv.xy)*leaves_TexelSize.zw,dy=ddy(i.uv.xy)*leaves_TexelSize.zw;
			float level=max(0.,.5*log2(max(dot(dx,dx),dot(dy,dy))));
			// Cards seen from their edge would draw thin lines through the crown.
			float3 p=i.world-_Eye.xyz;
			float graze=abs(dot(normalize(cross(ddx(p),ddy(p))),normalize(p)));
			float cover=leaf.a*(1.+min(level,4.)*.24)*smoothstep(.04,.3,graze);
			if(cover<.42)discard;
			return leaf;
		}
		void Cut(Vary i,bool front){Leaf(i);}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float4 leaf=Leaf(i);
			float3 p=i.world-_Eye.xyz;
			float3 bump=leaves_n.Sample(sampler_leaves_n,i.uv.xy).rgb*2.-1.;
			// The crown normal is the same on both faces of a card.
			float3 n=normalize(i.normal);
			float3 side=normalize(ddx(p)*ddy(i.uv.y)-ddy(p)*ddx(i.uv.y)+1e-6);
			float3 rise=cross(n,side);
			s.normal=normalize(n+(side*bump.x+rise*bump.y)*.55);
			float patchy=.86+.28*frac(sin(dot(floor(i.world.xz*.07),float2(12.9,78.2)))*43.7);
			s.albedo=leaf.rgb*i.color.rgb*lerp(1.,patchy,.4);
			s.backlight=s.albedo*float3(.62,.66,.3);
			s.rough=.62;s.spec=.22;s.lambert=1.;
			s.ao=.45+.55*saturate(i.color.g*1.3);s.ao_light=.25;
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
