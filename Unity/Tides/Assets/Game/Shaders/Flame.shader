Shader "Tides/Flame"
{
	// Living fire on an upright card that turns towards the camera. UV.y runs from the embers (1) to the tip (0).
	Properties
	{
		power("power",Float)=2.2
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Transparent"}
		Cull Off
		ZWrite Off
		Blend SrcAlpha One,Zero One
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			HLSLPROGRAM
			#pragma target 4.5
			#pragma only_renderers d3d11 metal
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Frame.hlsl"
			cbuffer UnityPerMaterial{float power;};
			struct Vin{float3 at:POSITION;float2 uv:TEXCOORD0;};
			struct Vary{float4 clip:SV_Position;float2 uv:TEXCOORD0;nointerpolation float seed:TEXCOORD1;};
			float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
			float noise(float2 p)
			{
				float2 i=floor(p),f=frac(p);
				f=f*f*(3.-2.*f);
				return lerp(lerp(hash(i),hash(i+float2(1.,0.)),f.x),lerp(hash(i+float2(0.,1.)),hash(i+float2(1.,1.)),f.x),f.y);
			}
			Vary Vert(Vin v)
			{
				Vary o;
				float4x4 m=unity_ObjectToWorld;
				float3 at=float3(m._14,m._24,m._34),toward=_InvView._14_24_34-at;
				o.seed=frac(at.x*3.7+at.z*5.3)*17.;
				float3 side=normalize(cross(float3(0.,1.,0.),float3(toward.x,0.,toward.z)+1e-4));
				float3 world=at+side*length(m._11_21_31)*v.at.x+float3(0.,length(m._12_22_32)*v.at.y,0.)+cross(side,float3(0.,1.,0.))*v.at.z;
				o.clip=mul(_ViewProj,float4(world,1.));
				o.uv=v.uv;
				return o;
			}
			float4 Frag(Vary i):SV_Target
			{
				float h=1.-i.uv.y,t=_Now*1.35+i.seed;
				float slow=noise(float2(i.uv.x*2.1+i.seed,h*1.7-t*1.5));
				float quick=noise(float2(i.uv.x*5.3-i.seed,h*3.9-t*2.9));
				float turbulence=slow*.65+quick*.35-.5;
				float x=(i.uv.x-.5)*2.+turbulence*1.15*h;
				float width=pow(saturate(1.-h),.62)*(.55+.33*smoothstep(0.,.22,h))+.001;
				float body=1.-smoothstep(.22,1.,abs(x)/width);
				body*=1.-smoothstep(.42,.98,h+turbulence*.62);
				body*=smoothstep(0.,.07,h);
				float core=1.-smoothstep(.0,.62,abs(x)/width+h*.72);
				float3 color=lerp(float3(1.,.17,.02),float3(1.,.52,.10),body);
				color=lerp(color,float3(1.,.86,.48),core);
				return float4(color*body*power,saturate(body*1.25));
			}
			ENDHLSL
		}
	}
}
