Shader "Tides/Shore"
{
	Properties
	{
		[NoScaleOffset] matter_albedo("matter_albedo",2DArray)=""{}
		[NoScaleOffset] matter_normal("matter_normal",2DArray)=""{}
		[NoScaleOffset] matter_orm("matter_orm",2DArray)=""{}
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
		Cull Back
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

		// Island ground, reefs and boulders: sand, grass, rock, cobbles and earth blended by relief, rock on three planes.
		#define ONE_SIDED
		#define PAINT Paint
		void cover(float2 uv,int layer,float weight,float3 along,float3 down,inout float3 color,inout float3 push,inout float2 orm,inout float total)
		{
			// The branch needs slopes from outside.
			float4 trait=TRAIT[layer];
			float2 at=uv*trait.a,gx=ddx(at),gy=ddy(at);
			[branch]if(weight<.02)return;
			float3 q=float3(at,layer);
			float3 grain=matter_albedo.SampleGrad(sampler_matter_albedo,UP(q),gx*float2(1.,-1.),gy*float2(1.,-1.)).rgb*trait.rgb;
			float grey=dot(grain,float3(.2126,.7152,.0722));
			// Dark hollows give way first, so sand settles between stones and blades.
			float w=weight*lerp(1.,smoothstep(0.,1.3,grey+weight*1.4-.9),1.-weight*weight);
			float2 bump=(matter_normal.SampleGrad(sampler_matter_normal,UP(q),gx*float2(1.,-1.),gy*float2(1.,-1.)).rg*2.-1.)*EXTRA[layer].x*w;
			color+=lerp(grey.xxx,grain,EXTRA[layer].y)*w;
			push+=along*bump.x-down*bump.y;
			orm+=matter_orm.SampleGrad(sampler_matter_orm,UP(q),gx*float2(1.,-1.),gy*float2(1.,-1.)).rg*w;
			total+=w;
		}
		float web(float2 p){return matter_albedo.SampleLevel(sampler_matter_albedo,UP(float3(p,29.)),0.).g*TRAIT[29].g;}
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 world=i.world,n=s.normal;
			float dist=length(world-_Eye.xyz);
			float dry=step(.2,world.y);
			float steep=(1.-smoothstep(.6,.82,n.y))*dry;
			float rock=max(i.uv.y,steep);
			float4 share=float4(i.uv.x,0.,i.uv.z,i.uv.w)*(1.-steep);
			float bare=saturate(1.-rock-dot(share,1.));
			float2 top=world.xz;
			const float3 X=float3(1.,0.,0.),Y=float3(0.,1.,0.),Z=float3(0.,0.,1.);
			float3 color=0.,push=0.;float2 orm=0.;float total=0.;
			cover(top,27,bare,X,Z,color,push,orm,total);
			cover(top,28,share.x,X,Z,color,push,orm,total);
			cover(top,12,share.z,X,Z,color,push,orm,total);
			cover(top,26,share.w,X,Z,color,push,orm,total);
			float3 k=n*n;k*=k*k;k/=k.x+k.y+k.z;
			cover(top*.62,4,rock*k.y,X,Z,color,push,orm,total);
			cover(float2(world.z,-world.y)*.62,4,rock*k.x,Z,-Y,color,push,orm,total);
			cover(float2(world.x,-world.y)*.62,4,rock*k.z,X,-Y,color,push,orm,total);
			total=max(total,.001);
			color/=total;push/=total;orm/=total;
			// The same textures at a far larger scale hide the repetition from the ship.
			float far=smoothstep(14.,70.,dist);
			float broad=dot(matter_albedo.Sample(sampler_matter_albedo,UP(float3(top*.061,28.))).rgb*TRAIT[28].rgb,.33);
			float wide=dot(matter_albedo.Sample(sampler_matter_albedo,UP(float3(top.yx*.017,4.))).rgb*TRAIT[4].rgb,.33);
			color=lerp(color,1.,far*.55)*clamp(lerp(1.,broad,.55)*lerp(1.,wide,.5),.45,1.7);
			float wet=1.-smoothstep(.05,.62,world.y+.1*(broad-1.));
			float3 albedo=to_linear(i.color.rgb)*color;
			albedo*=lerp(1.,float3(.42,.43,.45),wet);
			// Sunlight dances over the shallow floor.
			[branch]if(world.y<-.1)
			{
				float2 c=world.xz*.31;
				float a=web(c+float2(_Now*.021,-_Now*.017)),b=web(c.yx*1.17-float2(_Now*.019,_Now*.023));
				float net=pow(saturate(1.-abs(a-b)*1.9),6.);
				albedo*=1.+net*1.5*smoothstep(-.1,-.5,world.y)*smoothstep(-6.,-1.5,world.y);
			}
			s.normal=normalize(n+(push-n*dot(push,n))*(1.-far*.7));
			s.albedo=albedo;
			s.ao=orm.x;s.ao_light=.3;
			s.rough=lerp(orm.y,.2,wet*smoothstep(-.3,.1,world.y)*.8);
			s.spec=lerp(.25,.5,wet);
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
