#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>People from assets/world/people.glb. Chosen parts are dyed and joined into one skinned surface.</summary>
public sealed class ArtFolk : RefCounted
{
	// Second UV map: bone a + 32 * bone b and the weight of b. Dye slots: 1 skin, 2 hair, 3 coat, 4 accent.
	public static readonly Var PATH="res://assets/world/people.glb";
	// Bones of the left side for parts that were modelled for the right one.
	public static readonly Var LEFT=A(0,1,2,5,6,5,6,9,10,9,10,11,13,13,14,15,18,19,18,19);
	public static readonly Var LEVELS=A("","_mid","_far");
	public static Var parts=D();

	public ArtFolk()
	{
	}
	public static ArtFolk New()=>new ArtFolk();

	public static Var ready()
	{
		if(T(parts.is_empty()))gather(load(PATH).instantiate());
		return default;
	}

	public static Var gather(Var scene)
	{
		foreach(Var n in Iter(scene.get_children())){
			if(!((n.O_ is MeshInstance3D)))continue;
			Var list=A();
			foreach(Var i in Iter(n.mesh_.get_surface_count()))list.append(n.mesh_.surface_get_arrays(i));
			parts[str(n.name_)]=list;
		}
		scene.free();
		return default;
	}

	public static Var has(Var key)
	{
		ready();
		return tobool(parts.has(key));
	}

	// The next finer level stands in where a coarse one is missing. Lashes and brows end with the near one.
	public static Var level(Var key,Var lod)
	{
		lod=toint(lod);
		for(long _i=L(lod),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			if(T(parts.has(key+LEVELS[i])))return key+LEVELS[i];
		}
		return key;
	}

	// items: [part, mirrored]. dyes: colour per slot, white where missing.
	public static Var join(Var items,Var dyes)=>join(items,dyes,((Var)0));
	public static Var join(Var items,Var dyes,Var lod)
	{
		lod=toint(lod);
		ready();
		Var pos=Pack3();
		Var nor=Pack3();
		Var uv=Pack2();
		Var col=PackC();
		Var bones=PackI();
		Var weights=PackF();
		Var idx=PackI();
		Var linear=A();
		for(long _i=0,_ie=8;_i<_ie;_i++){
			Var i=_i;
			linear.append((i<dyes.size()&&dyes[i]!=Nil?dyes[i].srgb_to_linear():Color.WHITE));
		}
		foreach(Var item in Iter(items)){
			Var key=level(item[0],lod);
			if(!T(parts.has(key)))continue;
			Var mirrored=item.size()>1&&T(item[1]);
			foreach(Var a in Iter(parts[key])){
				Var @base=pos.size();
				Var p=Pack3(a[Mesh.ARRAY_VERTEX]);
				Var n=Pack3(a[Mesh.ARRAY_NORMAL]);
				Var c=PackC(a[Mesh.ARRAY_COLOR]);
				Var b=Pack2(a[Mesh.ARRAY_TEX_UV2]);
				uv.append_array(a[Mesh.ARRAY_TEX_UV]);
				foreach(Var i2 in Iter(p.size())){
					Var v=p[i2];
					Var m=n[i2];
					if(T(mirrored)){
						v.x=-v.x;
						m.x=-m.x;
					}
					pos.append(v);
					nor.append(m);
					Var code=toint(round(c[i2].a*255.0));
					Var slot=Shr(code,5);
					Var tone=c[i2];
					if(slot>0&&slot<7){
						tone=c[i2].srgb_to_linear()*linear[slot];
						tone=tone.linear_to_srgb();
						code&=31;
					}
					tone.a=code/255.0;
					col.append(tone);
					Var pair=toint(round(b[i2].x));
					Var first=pair&31;
					Var second=Shr(pair,5);
					if(T(mirrored)){
						first=LEFT[first];
						second=LEFT[second];
					}
					Var w=clampf(b[i2].y,0.0,1.0);
					bones.append_array(A(first,second,0,0));
					weights.append_array(A(1.0-w,w,0.0,0.0));
				}
				Var order=PackI(a[Mesh.ARRAY_INDEX]);
				if(T(mirrored)){
					for(long _i3=0,_i3e=L(order.size());_i3<_i3e;_i3+=3){
						Var i3=_i3;
						idx.append_array(A(order[i3]+@base,order[i3+2]+@base,order[i3+1]+@base));
					}
				}
				else{
					foreach(Var i4 in Iter(order.size()))idx.append(order[i4]+@base);
				}
			}
		}
		Var @out=A();
		@out.resize(Mesh.ARRAY_MAX);
		@out[Mesh.ARRAY_VERTEX]=pos;
		@out[Mesh.ARRAY_NORMAL]=nor;
		@out[Mesh.ARRAY_TEX_UV]=uv;
		@out[Mesh.ARRAY_COLOR]=col;
		@out[Mesh.ARRAY_BONES]=bones;
		@out[Mesh.ARRAY_WEIGHTS]=weights;
		@out[Mesh.ARRAY_INDEX]=idx;
		return @out;
	}
}
}
