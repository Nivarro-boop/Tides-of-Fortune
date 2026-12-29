Shader "Tides/Words"
{
	// Letters standing in the world.
	Properties
	{
		_Cull("Cull",Float)=2
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Transparent"}
		Cull [_Cull]
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha,Zero One
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			HLSLPROGRAM
			#pragma target 4.5
			#pragma only_renderers d3d11 metal
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Light.hlsl"
			cbuffer UnityPerMaterial{float _Cull;};
			Texture2D _Letters;
			struct Vin{float3 at:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
			struct Vary{float4 clip:SV_Position;float4 color:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
			Vary Vert(Vin v)
			{
				Vary o;
				o.world=mul(unity_ObjectToWorld,float4(v.at,1.)).xyz;
				o.clip=mul(_ViewProj,float4(o.world,1.));
				o.color=v.color;o.uv=v.uv;
				return o;
			}
			float4 Frag(Vary i):SV_Target{return float4(Haze(to_linear(i.color.rgb),i.world),i.color.a*_Letters.Sample(CLAMP,i.uv).r);}
			ENDHLSL
		}
	}
}
