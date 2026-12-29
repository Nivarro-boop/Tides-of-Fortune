// One sway for trunks and leaves, so crowns never slide off their stems.
float3 sway(float3 rest,float3 root,float gust)
{
	float reach=clamp(rest.y/6.5,0.,1.6);
	float phase=root.x*.31+root.z*.47;
	float slow=sin(_Now*.83+phase)+.6*sin(_Now*1.47+phase*1.7);
	float quick=sin(_Now*2.3+phase*2.3);
	return float3(slow*.105+quick*.02,0.,slow*.052-quick*.026)*reach*reach*gust;
}
// Moves a vertex by a step given in the world.
float3 into(float4x4 m,float3 d)
{
	float3 x=float3(m._11,m._21,m._31),y=float3(m._12,m._22,m._32),z=float3(m._13,m._23,m._33);
	return float3(dot(d,x)/dot(x,x),dot(d,y)/dot(y,y),dot(d,z)/dot(z,z));
}
