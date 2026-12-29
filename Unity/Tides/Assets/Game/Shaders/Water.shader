Shader "Tides/Water"
{
	// Sea: light is absorbed by the real depth of the water, the surface mirrors the sky, foam gathers
	// where waves run up the beach. Slopes, foam lace and height come from tools/world/ocean.py.
	Properties
	{
		[NoScaleOffset] clouds_map("clouds_map",2D)="white"{}
		[NoScaleOffset] ripple("ripple",2D)="grey"{}
		[NoScaleOffset] mirror_map("mirror_map",2D)="black"{}
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Transparent-400"}
		Cull Off
		ZWrite On
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			HLSLPROGRAM
			#pragma target 4.5
			#pragma only_renderers d3d11 metal
			#pragma vertex Vert
			#pragma fragment Frag
			#define HEAVEN_BLOCK
			cbuffer UnityPerMaterial
			{
				float4 sun_dir,top,horizon,cloud,daylight;
				float4 sun,sunlight,skylight,mist,sea_glow,wake,heading;
				float sky_time,night,overcast,evening;
				float gain,swell,water_time,fog_power,reach,mirror,detail,wake_range,beam,stern,low_sun,storm;
			};
			#include "Heaven.hlsl"
			Texture2D ripple;SamplerState sampler_ripple;
			Texture2D mirror_map;
			struct Vin{float3 at:POSITION;float2 uv:TEXCOORD0;};
			struct Vary{float4 clip:SV_Position;float3 world:TEXCOORD0;float3 wave:TEXCOORD1;float depth:TEXCOORD2;};

			Vary Vert(Vin v)
			{
				Vary o;
				float2 grid=abs(v.uv-.5)*2.;
				v.at.xz*=.66+pow(grid,6.)*4.1;
				float3 world=mul(unity_ObjectToWorld,float4(v.at,1.)).xyz;
				float t=water_time;
				float2 q=world.xz;
				float4 phase=float4(dot(q,float2(.58,.41))-1.61*t,dot(q,float2(-.2,.91))-1.47*t,dot(q,float2(.22,-.27))-.88*t,dot(q,float2(1.3,1.2))-1.92*t);
				float4 weights=float4(.085,.058,.093,.025)*swell;
				float4 h=sin(phase)*weights,c=cos(phase)*weights;
				o.wave=float3(dot(c,float4(.58,-.2,.22,1.3)),dot(c,float4(.41,.91,-.27,1.2)),dot(h,float4(1.2,1.4,.6,2.1)));
				// Long swell of the open sea, the same formula as SimSailing.Level.
				float size=max(0.,swell-.3)*.4;
				float3 far=float3(dot(q,float2(.17,.12))-1.4286*t,dot(q,float2(.06,.145))-1.241*t,dot(q,float2(-.11,.26))-1.664*t);
				float3 up=sin(far)*float3(.46,.34,.2),run=cos(far)*float3(.46,.34,.2);
				float r=dot(up,1.);
				o.wave+=size*float3((1.+.56*r)*float2(dot(run,float3(.17,.06,-.11)),dot(run,float3(.12,.145,.26))),r*.3);
				world.y+=dot(h,1.)+size*(r+.28*r*r);
				o.world=world;
				o.depth=-mul(_View,float4(world,1.)).z;
				o.clip=mul(_ViewProj,float4(world,1.));
				return o;
			}
			float2 turn(float2 a,float2 b,float2 v){return a*v.x+b*v.y;}
			float behind(float2 at){return Far(_Deep.SampleLevel(POINT_,at,0.));}

			float4 Frag(Vary i):SV_Target
			{
				float2 uv=i.world.xz,slope=i.wave.xy;
				float crest=i.wave.z,t=water_time;
				float3 look=_Eye.xyz-i.world;
				float dist=length(look);
				look/=dist;
				const float2 A0=float2(.8,.6),A1=float2(-.6,.8),B0=float2(.28,-.96),B1=float2(.96,.28);
				float4 wide=ripple.SampleBias(sampler_ripple,turn(B0,B1,uv)/57.-float2(.0061,.0043)*t,1.2);
				float4 mid=ripple.SampleBias(sampler_ripple,uv/21.+float2(-.017,.013)*t,2.1);
				float4 fine=ripple.SampleBias(sampler_ripple,turn(A0,A1,uv)/8.6+float2(.031,.043)*t,1.6);
				float2 lace=float2(ripple.Sample(sampler_ripple,uv/17.+float2(-.004,.003)*t).b,ripple.Sample(sampler_ripple,turn(A0,A1,uv)/6.3+float2(.006,.004)*t).b);
				// Ripples smaller than a pixel only roughen the mirror.
				float2 small=float2(dot(fine.rg-.5,A0),dot(fine.rg-.5,A1));
				float2 chop=((wide.rg-.5)*3.4+(mid.rg-.5)*2.*(1.-.72*smoothstep(35.,190.,dist))+small*1.2*(1.-.9*smoothstep(12.,70.,dist)))*(.55+.42*swell);
				float2 tilt=slope+chop*.62;
				float3 norm=normalize(float3(-tilt.x,1.,-tilt.y));
				float far=smoothstep(18.,190.,dist);
				float facing=max(dot(norm,look),.02+.13*far);
				float fresnel=.02+.98*pow(saturate(1.-facing),5.);

				// How much water lies between the eye and the ground, seen through the moving surface.
				float2 screen=i.clip.xy*_Screen.zw;
				float ray=dist/max(i.depth,.01);
				float gap=behind(screen)-i.depth;
				float2 bend=tilt*.085*saturate(gap)/(1.+dist*.045);
				float bent=behind(screen+bend)-i.depth;
				float2 at=screen;
				if(bent>.02){at+=bend;gap=bent;}
				gap=max(gap,0.);
				float path=min(gap*ray,90.);
				float fall=path*max(look.y,.03);
				float3 bed=_Behind.SampleLevel(CLAMP,at,0.).rgb;
				float3 clear=exp(-float3(.36,.072,.058)*(path+fall*.9));
				float3 light=sunlight.rgb*max(sun.y,.12)*.8+skylight.rgb;
				// Turquoise over sand, ink over the abyss.
				float3 body=lerp(float3(.012,.112,.118),float3(.0022,.0165,.0315),smoothstep(1.4,11.,fall));
				float glow=pow(saturate(dot(-look,normalize(sun.xyz+float3(0.,.35,0.)))),3.)*smoothstep(.02,.34,crest+(mid.a-.5)*.4);
				body+=float3(.004,.05,.044)*(glow*1.4+max(crest,0.)*.12);
				body*=lerp(1.,float3(.75,.86,.84),storm);
				float3 color=bed*clear+body*light*(1.-clear.g*clear.g);

				// Mirror of the sky, and of ships and quays close by.
				float3 back=reflect(-look,normalize(float3(-tilt.x*.55,1.,-tilt.y*.55)));
				back.y=abs(back.y)+.02;
				back=normalize(back);
				// Further out one pixel mirrors many clouds. Their mean replaces the single ones, which would cut hard spots.
				float level=lerp(3.6,8.,smoothstep(12.,110.,dist));
				float4 clouds=cloud_layer(normalize(back+float3(0.,.12*far,0.)),float3(max(level-2.25,3.6),level,level+1.),(level-3.6)*.14);
				float3 sky=lerp(clear_sky(back),clouds.rgb,clouds.a);
				[branch]if(mirror>.5)
				{
					float2 image_uv=float2(1.-screen.x,screen.y)+tilt*float2(.055,.075);
					float3 image=mirror_map.SampleLevel(CLAMP,clamp(image_uv,.002,.998),0.).rgb;
					sky=lerp(sky,image,.86*(1.-smoothstep(38.,120.,dist)));
				}
				float edge=smoothstep(.0,.16,gap);
				color=lerp(color,sky,fresnel*edge);

				// Sun and moon on the ripples: a hard glint close by, a broad road further out.
				float shine=max(dot(reflect(-look,norm),normalize(sun.xyz)),0.);
				float rough=lerp(900.,60.,sqrt(far));
				float glitter=pow(shine,rough)*rough*.006+pow(shine,lerp(90.,18.,low_sun))*.05;
				color+=sunlight.rgb*glitter*(.5+fresnel*4.)*edge*(1.-storm*.8);

				// Foam.
				float grain=lace.x*.62+lace.y*.55;
				float froth=0.;
				if(gap<3.5)
				{
					float surge=.5+.5*sin(t*.72+dot(uv,float2(.21,.17))+wide.a*7.);
					float wash=.1+.42*surge;
					float rim=1.-smoothstep(wash*.35,wash,fall+(fine.a-.5)*.16);
					float lines_=0.;
					[unroll]for(int k=0;k<2;k++)
					{
						float phase=frac(t*.085+float(k)*.5+wide.a*.7);
						float where_=lerp(1.35,.12,phase);
						lines_+=(1.-smoothstep(.02,.2,abs(fall-where_+(mid.a-.5)*.32)))*sin(phase*3.1416);
					}
					froth=rim*(.38+.9*grain)+lines_*(.12+1.05*grain)*.85;
				}
				float whitecap=smoothstep(.3-.12*storm,.52,crest*.9+(wide.a-.5)*.7+(mid.a-.5)*.5-(1.-storm)*.13);
				froth+=whitecap*(.12+grain)*(.3+.8*storm);
				float trail=0.;
				if(wake_range>.1)
				{
					float2 rel=uv-wake.xy;
					float back_=dot(rel,-heading.xy);
					float side=abs(dot(rel,float2(heading.y,-heading.x)));
					float spread=max(0.,back_+stern)*.27+beam*.56;
					float fade=1.-smoothstep(stern,stern+6.+wake_range,back_);
					float arm=1.-smoothstep(.06,.6+.09*max(0.,back_),abs(side-spread+(fine.a-.5)*1.4));
					float lane=(1.-smoothstep(0.,spread*.86,side))*smoothstep(.2*stern,stern,back_);
					trail=saturate(arm+lane*.85)*fade*smoothstep(-stern-.55,-stern+.57,back_)*min(1.,wake_range*.4);
					froth+=trail*(.2+1.1*grain+.35*smoothstep(.45,.7,fine.a));
				}
				froth=saturate(froth);
				color=lerp(color,float3(.74,.79,.8)*light*.62,froth*.92);
				color+=sea_glow.rgb*trail*grain*night*.5;

				// Air between the eye and the water, ending in the exact colour of the horizon.
				float haze=1.-exp(-max(0.,dist-26.)*fog_power*.62);
				float3 air=lerp(mist.rgb,horizon_glow(-look),smoothstep(.35*reach,.8*reach,dist));
				haze=max(haze,smoothstep(.45*reach,.93*reach,dist));
				return float4(lerp(color,air,saturate(haze)),1.);
			}
			ENDHLSL
		}
	}
}
