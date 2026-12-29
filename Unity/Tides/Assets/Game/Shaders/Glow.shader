Shader "Tides/Glow"
{
	Properties
	{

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

		// Window panes and lantern glass: dark reflecting glass by day, candle light from inside after dusk.
		#define PAINT Paint
		void Paint(Vary i,bool front,inout Stuff s,inout float alpha)
		{
			float3 warm=pow(max(i.color.rgb,0.),2.2);
			float face=saturate(dot(s.normal,normalize(_Eye.xyz-i.world)));
			// Alpha 0.5 marks lava, crystals and stars: they shine at any hour.
			float lit=abs(i.color.a-.5)<.03?max(dusk,.8):dusk;
			s.albedo=lerp(float3(.012,.016,.018),warm*.3,lit);
			s.emission=warm*warm*2.6*lit*(.55+.45*face);
			s.rough=.09;s.spec=.8;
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
