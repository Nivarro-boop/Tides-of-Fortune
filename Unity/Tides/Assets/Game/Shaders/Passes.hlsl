// Vertex and pixel programs. The shader defines PAINT (colours a pixel) and, if needed,
// BEND (moves vertices) and CUT (drops a pixel in the depth pass) before including this file.
#ifndef TIDES_PASSES
#define TIDES_PASSES
Vary Vert(Vin v)
{
	Vary o=(Vary)0;
	Pose(v);
	float4x4 m=ModelOf(v);
#if defined(CROWD)
	if(_CrowdMore.x>.5)v.color*=_Tints[v.id*2];
#endif
	o.root=float3(m._14,m._24,m._34);
	o.uv=float4(v.uv,v.uv2);
	o.color=v.color;
#ifdef BEND
	BEND(v,m,o);
#endif
	o.world=mul(m,float4(v.at,1.)).xyz;
	o.normal=TurnNormal(m,v.normal);
	o.tangent=float4(mul((float3x3)m,v.tangent.xyz),v.tangent.w);
	o.clip=mul(_ViewProj,float4(o.world,1.));
	return o;
}

void Below(float3 world){if(_Eye.w>.5&&world.y<-.03)discard;}

void Depth(Vary i,bool front:SV_IsFrontFace)
{
	Below(i.world);
#ifdef CUT
	CUT(i,front);
#endif
}
float4 Color(Vary i,bool front:SV_IsFrontFace):SV_Target
{
	Below(i.world);
	Stuff s=NewStuff();
	s.normal=normalize(i.normal);
#ifndef ONE_SIDED
	if(!front)s.normal=-s.normal;
#endif
	float alpha=1.;
	PAINT(i,front,s,alpha);
#if defined(OWN_COLOR)
	return Finish(s,i,alpha);
#elif defined(UNSHADED)
	return float4(Haze(s.albedo+s.emission,i.world),alpha);
#else
	return float4(Shine(s,i.world,i.clip),alpha);
#endif
}
#endif
