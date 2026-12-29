Shader "Tides/Flat"
{
	// Menus and gauges. Colours are mixed the way they are stored, as designers expect.
	Properties
	{
		[HideInInspector] _Unused("",Float)=0
	}
	HLSLINCLUDE
	#pragma target 4.5
	#pragma only_renderers d3d11 metal
	Texture2D<float> _Letters;
	Texture2D _Inner;
	SamplerState flat_clamp_sampler_LinearClamp;
	float4 _FlatScreen;
	struct Corner{float2 at,uv;uint tint;uint item;};
	struct Item{float4 place,tint,clip;};
	StructuredBuffer<Corner> _Corners;
	StructuredBuffer<Item> _Items;
	int _FirstCorner;
	struct Vary{float4 clip:SV_Position;float4 color:COLOR;float2 uv:TEXCOORD0;nointerpolation float4 cut:TEXCOORD1;};
	Vary Vert(uint id:SV_VertexID)
	{
		Vary o;
		Corner c=_Corners[id+_FirstCorner];
		Item k=_Items[c.item];
		float2 p=k.place.xy+c.at*k.place.zw;
		o.clip=float4(p.x*_FlatScreen.z*2.-1.,1.-p.y*_FlatScreen.w*2.,.5,1.);
		o.color=float4(c.tint&255,(c.tint>>8)&255,(c.tint>>16)&255,c.tint>>24)/255.*k.tint;
		o.uv=c.uv;
		o.cut=k.clip;
		return o;
	}
	void Cut(Vary i){if(any(i.clip.xy<i.cut.xy)||any(i.clip.xy>i.cut.zw))discard;}
	ENDHLSL
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline"}
		Cull Off
		ZWrite Off
		ZTest Always
		Blend SrcAlpha OneMinusSrcAlpha,One OneMinusSrcAlpha
		Pass
		{
			Name "Ink"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 Frag(Vary i):SV_Target
			{
				Cut(i);
				float ink=_Letters.SampleLevel(flat_clamp_sampler_LinearClamp,i.uv,0.);
				return float4(i.color.rgb,i.color.a*ink);
			}
			ENDHLSL
		}
		Pass
		{
			// Darkened rim. Blue-green under water, red when life runs low.
			Name "Veil"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float strength,reach;
			float4 tint;
			float4 Frag(Vary i):SV_Target
			{
				float2 p=i.uv-.5;
				float d=length(p*float2(1.,.8));
				return float4(tint.rgb,smoothstep(reach,reach+.42,d)*strength);
			}
			ENDHLSL
		}
		Pass
		{
			Name "Menu"
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float title,edge;
			float4 Frag(Vary i):SV_Target
			{
				float2 v=i.uv;
				float noise=frac(sin(dot(floor(i.clip.xy),float2(12.224,93.471)))*32351.771);
				float vignette=smoothstep(.23,.788,length(v-.5));
				float falloff=1.-smoothstep(.171,.637,v.x);
				float t=.921*falloff+vignette*.53;
				t+=.19*smoothstep(.73,1.,v.y);
				float blue=.52+.38*sin(1.38+v.y*4.18);
				float3 col=lerp(float3(.013,.04,.078),float3(.016,.121,.165),blue);
				t=title>.5?clamp(t,0.,.968):.563+vignette*.259;
				if(title<=.5)col=float3(.01,.052,.079);
				return float4(col+.012*(noise-.5),t*edge);
			}
			ENDHLSL
		}
		Pass
		{
			// Picture of another viewport; its colours are already multiplied by its cover.
			Name "Inner"
			Blend One OneMinusSrcAlpha
			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			float4 Frag(Vary i):SV_Target{Cut(i);return _Inner.SampleLevel(flat_clamp_sampler_LinearClamp,i.uv,0.)*i.color.a;}
			ENDHLSL
		}
	}
}
