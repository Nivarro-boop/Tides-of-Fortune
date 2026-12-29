#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Flatten the imported parts into the existing single-surface batches, preserving</summary>
public sealed class ArtAtelier : RefCounted
{
	// Blender split normals, palette slots and the local origin of each moving part.
	public static Var KIT=>load("res://assets/captain/archipelago.glb");
	// Blender palette slots and the surface each one is made of.
	public static readonly Var SURFACES=D("Gilt",ArtMatter.BRASS,"Sun",ArtMatter.BRASS,"Brass",ArtMatter.BRASS,"Copper",ArtMatter.BRASS,"Iron",ArtMatter.IRON,"Night",ArtMatter.IRON,"Bore",ArtMatter.IRON,"Oak",ArtMatter.BEAM,"Teak",ArtMatter.BEAM,"Honey",ArtMatter.PLANK,"Chestnut",ArtMatter.BEAM,"Seam",ArtMatter.BEAM,"Lacquer",ArtMatter.PAINT,"Stripe",ArtMatter.PAINT,"Skin",ArtMatter.SKIN,"Hair",ArtMatter.HAIR,"Cloth",ArtMatter.WOOL,"Silk",ArtMatter.LINEN,"Linen",ArtMatter.LINEN,"Pants",ArtMatter.WOOL,"Boot",ArtMatter.LEATHER,"Sleeve",ArtMatter.WOOL,"Wrist",ArtMatter.WOOL,"Felt",ArtMatter.WOOL,"Ivory",ArtMatter.PLAIN);
	public static Var parts=D();

	public ArtAtelier()
	{
	}
	static ArtAtelier(){_static_init();}
	public static ArtAtelier New()=>new ArtAtelier();

	public static Var _static_init()
	{
		Var state=KIT.get_state();
		foreach(Var i in Iter(state.get_node_count())){
			foreach(Var j in Iter(state.get_node_property_count(i))){
				if(state.get_node_property_name(i,j)!="mesh")continue;
				Var mesh=state.get_node_property_value(i,j);
				Var batches=A();
				foreach(Var k in Iter(mesh.get_surface_count())){
					Var a=mesh.surface_get_arrays(k);
					Var mat=mesh.surface_get_material(k);
					Var pos=Pack3();
					Var normals=Pack3();
					Var uvs=Pack2();
					Var indices=a[Mesh.ARRAY_INDEX];
					if(indices==Nil)indices=range(a[Mesh.ARRAY_VERTEX].size());
					foreach(Var idx in Iter(indices)){
						pos.append(a[Mesh.ARRAY_VERTEX][idx]);
						normals.append(a[Mesh.ARRAY_NORMAL][idx]);
					}
					// One projection per triangle keeps the grain straight on curved strakes.
					for(long _t=0,_te=L(pos.size());_t<_te;_t+=3){
						Var t=_t;
						Var u=ArtForge.across(((normals[t]+normals[t+1]+normals[t+2])).normalized());
						Var v=u.cross(((normals[t]+normals[t+1]+normals[t+2])).normalized());
						for(long _q=0,_qe=3;_q<_qe;_q++){
							Var q=_q;
							uvs.append(Vec2(pos[t+q].dot(u),pos[t+q].dot(v)));
						}
					}
					batches.append(A(mat.resource_name,ArtMatter.dye(mat.albedo_color,SURFACES.get(mat.resource_name,ArtMatter.PLAIN)),pos,normals,uvs));
				}
				parts[str(state.get_node_name(i))]=batches;
			}
		}
		return default;
	}

	public static Var stamp(Var m,Var key,Var palette)
	{
		foreach(Var batch in Iter(parts[key])){
			Var color=palette.get(batch[0],batch[1]);
			Var pos=batch[2];
			Var normals=batch[3];
			Var uvs=batch[4];
			var forge=(ArtForge)m.O_;
			forge.Points(((List3)pos.O_).a,((List3)normals.O_).a,((List2)uvs.O_).a,(int)L(pos.size()),new F4(color.X_,color.Y_,color.Z_,color.W_));
		}
		return default;
	}
}
}
