Shader "Tides/Picture"
{
	// Steps that work on the whole picture: corner shadows, glow, film curve.
	Properties
	{
		[HideInInspector] _Unused("",Float)=0
	}
	HLSLINCLUDE
	#pragma target 4.5
	#pragma only_renderers d3d11 metal
	#include "Frame.hlsl"
	Texture2D _From;
	float4 _Size; // of the target: width, height, 1 / width, 1 / height
	struct Vary{float4 clip:SV_Position;float2 uv:TEXCOORD0;};
	Vary Vert(uint id:SV_VertexID)
	{
		Vary o;
		o.uv=float2((id<<1)&2,id&2);
		o.clip=float4(o.uv.x*2.-1.,1.-o.uv.y*2.,.5,1.);
		return o;
	}
	ENDHLSL
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline"}
		Cull Off
		ZWrite Off
		ZTest Always
		Pass
		{
			Name "Depth"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#pragma multi_compile _ MANY
			#ifdef MANY
			Texture2DMS<float> _Raw;
			#else
			Texture2D<float> _Raw;
			#endif
			int _Samples;
			float Frag(Vary i):SV_Target
			{
				int2 p=(int2)i.clip.xy;
				#ifdef MANY
				float d=0.;
				for(int k=0;k<_Samples;k++)d=max(d,_Raw.Load(p,k));
				return d;
				#else
				return _Raw.Load(int3(p,0));
				#endif
			}
			ENDHLSL
		}
		Pass
		{
			Name "Corner"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 _CornerLook; // radius, intensity, power, detail
			int _CornerTaps;
			float3 Place(float2 uv,float depth)
			{
				float2 n=float2(uv.x*2.-1.,1.-uv.y*2.);
				return float3(n.x/_Proj._11*depth,n.y/_Proj._22*depth,-depth);
			}
			float2 Frag(Vary i):SV_Target
			{
				float raw=_Deep.SampleLevel(POINT_,i.uv,0.);
				if(raw<=0.)return float2(1.,1e4);
				float depth=Far(raw);
				float3 p=Place(i.uv,depth);
				float2 e=_Screen.zw;
				// The nearer neighbour on each side gives a normal that does not leak over edges.
				float l=Far(_Deep.SampleLevel(POINT_,i.uv-float2(e.x,0.),0.)),r=Far(_Deep.SampleLevel(POINT_,i.uv+float2(e.x,0.),0.));
				float u=Far(_Deep.SampleLevel(POINT_,i.uv-float2(0.,e.y),0.)),d=Far(_Deep.SampleLevel(POINT_,i.uv+float2(0.,e.y),0.));
				float3 dx=abs(l-depth)<abs(r-depth)?p-Place(i.uv-float2(e.x,0.),l):Place(i.uv+float2(e.x,0.),r)-p;
				float3 dy=abs(u-depth)<abs(d-depth)?Place(i.uv-float2(0.,e.y),u)-p:p-Place(i.uv+float2(0.,e.y),d);
				float3 n=normalize(cross(dx,dy));
				float2 cell=floor(i.clip.xy);
				float turn=frac(52.9829189*frac(dot(cell,float2(.06711056,.00583715))))*6.2831853;
				float reach=_CornerLook.x*_Proj._22*.5/depth;
				reach=min(reach,.25);
				float sum=0.,all=0.;
				for(int k=0;k<_CornerTaps;k++)
				{
					float t=(k+.5)/_CornerTaps,a=turn+k*2.399963;
					float2 off=float2(cos(a)*_Screen.y*_Screen.z,sin(a))*reach*t;
					float2 at=i.uv+off;
					float z=_Deep.SampleLevel(POINT_,at,0.);
					float3 q=Place(at,Far(max(z,1e-6)))-p;
					float dd=dot(q,q),len=sqrt(dd+1e-6);
					float hide=max(0.,dot(q,n)/len-.06-.012*depth*.1);
					float fall=saturate(1.-dd/(_CornerLook.x*_CornerLook.x));
					sum+=hide*fall;
					all+=1.;
				}
				float shade=saturate(1.-sum/all*_CornerLook.y);
				// Far away the shadows fade out.
				shade=lerp(pow(shade,_CornerLook.z),1.,smoothstep(120.,260.,depth));
				return float2(shade,depth);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Smooth"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float2 _Step;
			float2 Frag(Vary i):SV_Target
			{
				float2 c=_From.SampleLevel(POINT_,i.uv,0.).rg;
				float sum=c.x,all=1.;
				for(int k=-3;k<=3;k++)
				{
					if(k==0)continue;
					float2 s=_From.SampleLevel(POINT_,i.uv+_Step*k,0.).rg;
					float w=exp(-k*k*.14)*saturate(1.-abs(s.y-c.y)/(.03*c.y+.05));
					sum+=s.x*w;all+=w;
				}
				return float2(sum/all,c.y);
			}
			ENDHLSL
		}
		Pass
		{
			// Bright parts of the picture, half size.
			Name "Bright"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 _Bright; // exposure, threshold, scale, bloom
			float4 Frag(Vary i):SV_Target
			{
				float2 e=_Size.zw*.5;
				float3 c=0.;
				[unroll]for(int k=0;k<4;k++)c+=min(_From.SampleLevel(CLAMP,i.uv+float2((k&1)?e.x:-e.x,(k&2)?e.y:-e.y),0.).rgb,64.);
				c*=.25*_Bright.x;
				float peak=max(c.r,max(c.g,c.b));
				float feed=max(smoothstep(_Bright.y,_Bright.y+_Bright.z,peak),_Bright.w);
				return float4(min(c*feed,12.),1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Down"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 Frag(Vary i):SV_Target
			{
				float2 e=_Size.zw;
				float3 c=_From.SampleLevel(CLAMP,i.uv,0.).rgb*4.;
				c+=_From.SampleLevel(CLAMP,i.uv+e*float2(-1.,-1.)*.75,0.).rgb+_From.SampleLevel(CLAMP,i.uv+e*float2(1.,-1.)*.75,0.).rgb;
				c+=_From.SampleLevel(CLAMP,i.uv+e*float2(-1.,1.)*.75,0.).rgb+_From.SampleLevel(CLAMP,i.uv+e*float2(1.,1.)*.75,0.).rgb;
				return float4(c/8.,1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Up"
			Blend One One
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float _Share;
			float4 Frag(Vary i):SV_Target
			{
				float2 e=_Size.zw;
				float3 c=_From.SampleLevel(CLAMP,i.uv,0.).rgb*4.;
				c+=(_From.SampleLevel(CLAMP,i.uv+float2(e.x,0.),0.).rgb+_From.SampleLevel(CLAMP,i.uv-float2(e.x,0.),0.).rgb+_From.SampleLevel(CLAMP,i.uv+float2(0.,e.y),0.).rgb+_From.SampleLevel(CLAMP,i.uv-float2(0.,e.y),0.).rgb)*2.;
				c+=_From.SampleLevel(CLAMP,i.uv+e,0.).rgb+_From.SampleLevel(CLAMP,i.uv-e,0.).rgb+_From.SampleLevel(CLAMP,i.uv+float2(e.x,-e.y),0.).rgb+_From.SampleLevel(CLAMP,i.uv+float2(-e.x,e.y),0.).rgb;
				return float4(c/16.*_Share,1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Film"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			Texture2D _Glow;
			float4 _Film;   // exposure, glow strength, curve (0 plain, 1 film), cover from alpha
			float4 _Adjust; // brightness, contrast, saturation
			float3 AgX(float3 c)
			{
				const float3x3 into=float3x3(.544908136763630870,.373779459598122670,.081384976686407536,.140440058840012870,.754109598640137600,.105433585368577730,.088827411851915368,.178877124650438110,.732249999569483820);
				const float3x3 back=float3x3(1.96455096027333260,-.855858451178075140,-.108867108268316080,-.299322433909110840,1.32645107415023570,-.027084020983874826,-.164368338060804030,-.238224640688605950,1.40266534714327190);
				c=max(mul(into,max(c,0.)),1e-10);
				c=(clamp(log2(c),-12.4739311883324,4.02606881166759)+12.4739311883324)/16.5;
				float3 x2=c*c,x4=x2*x2;
				c=.021*c+4.0111*x2-25.682*x2*c+70.359*x4-74.778*x4*c+27.069*x4*x2;
				return mul(back,pow(max(c,0.),2.4));
			}
			float3 Curve(float3 c){return to_srgb(saturate(_Film.z>.5?AgX(c):c));}
			float4 Frag(Vary i):SV_Target
			{
				float4 raw=_From.SampleLevel(CLAMP,i.uv,0.);
				float cover=_Film.w>.5?saturate(raw.a):1.;
				float3 c=Curve(raw.rgb/max(cover,1e-3)*_Film.x);
				if(_Film.y>0.)
				{
					float3 g=Curve(_Glow.SampleLevel(CLAMP,i.uv,0.).rgb*_Film.y)*.5+.5;
					c=c<=.25?c+(2.*g-1.)*(4.*c*(4.*c+1.)*(c-1.)+7.*c):c+(2.*g-1.)*(sqrt(c)-c);
				}
				c*=_Adjust.x;
				c=lerp(.5,c,_Adjust.y);
				c=lerp(dot(c,1./3.),c,_Adjust.z);
				float noise=frac(52.9829189*frac(dot(floor(i.clip.xy),float2(.06711056,.00583715))))-.5;
				return float4(saturate(c+noise/255.)*cover,cover);
			}
			ENDHLSL
		}
		Pass
		{
			// The window stores light values itself, so the stored colours go back to light first.
			Name "Window"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float _Plain;
			float4 Frag(Vary i):SV_Target
			{
				float3 c=_From.SampleLevel(POINT_,i.uv,0.).rgb;
				return float4(_Plain>.5?c:to_linear(c),1.);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Copy"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 Frag(Vary i):SV_Target{return _From.SampleLevel(CLAMP,i.uv,0.);}
			ENDHLSL
		}
	}
}
