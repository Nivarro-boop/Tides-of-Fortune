Shader "Tides/Outline"
{
	// Shows the own sailor behind walls and sails.
	Properties
	{
		[HideInInspector] _Unused("",Float)=0
	}
	SubShader
	{
		Tags {"RenderPipeline"="TidesPipeline" "Queue"="Transparent+500"}
		Cull Back
		ZWrite Off
		ZTest Always
		Blend SrcAlpha OneMinusSrcAlpha,Zero One
		Pass
		{
			Name "Color"
			Tags {"LightMode"="Color"}
			HLSLPROGRAM
			#pragma target 4.5
			#pragma only_renderers d3d11 metal
			#pragma multi_compile _ BONES
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Light.hlsl"
			cbuffer UnityPerMaterial{float _Unused;};
			#include "Solid.hlsl"
			struct Out{float4 clip:SV_Position;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;nointerpolation float3 root:TEXCOORD2;};
			Out Vert(Vin v)
			{
				Out o;
				Pose(v);
				float4x4 m=ModelOf(v);
				o.world=mul(m,float4(v.at,1.)).xyz;
				o.normal=TurnNormal(m,v.normal);
				o.root=float3(m._14,m._24,m._34);
				o.clip=mul(_ViewProj,float4(o.world,1.));
				return o;
			}
			float4 Frag(Out i):SV_Target
			{
				float3 look=i.world-_Eye.xyz;
				float mine=-mul(_View,float4(i.world,1.)).z,solid=Far(_Deep.SampleLevel(POINT_,i.clip.xy*_Screen.zw,0.));
				float diff=mine-solid;
				float rim=1.-saturate(dot(normalize(i.normal),normalize(-look)));
				// From above, the own hat covers the legs by more than a metre. Only things outside the figure hide it.
				float3 front=_Eye.xyz+look*(solid/mine)-i.root;
				float own=(1.-smoothstep(.72,.88,length(front.xz)))*step(-.3,front.y)*step(front.y,3.1);
				return float4(to_linear(lerp(float3(.13,.65,.63),float3(1.,.94,.58),rim)),smoothstep(.85,1.35,diff)*(1.-own)*(.19+.52*rim));
			}
			ENDHLSL
		}
	}
}
