#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Gasthaus der Hafenstädte (Modell aus tools/inn.py, gebaut in Blender). Die Materialfarben aus Blender werden beim ersten Laden in Vertexfarben gebacken: so trägt das Haus dieselbe Holz- und Putzstruktur wie die übrige Stadt (studio.timber), Fenster und Laternen leuchten wie die Stadtfenster (studio.unlit), und jedes Gasthaus</summary>
public sealed class ArtInn : Node3D
{
	// kommt mit zwei Zeichenaufrufen aus. Das Wirtshausschild schwingt leicht im Wind.
	public static Var MODEL=>load("res://assets/captain/inn.glb");
	public static readonly Var WINDOW=Col("ffc059");
	public static readonly Var SURFACES=D("Stone",ArtMatter.MASONRY,"Plaster",ArtMatter.PLASTER,"Wash",ArtMatter.PLASTER,"Timber",ArtMatter.BEAM,"Oak",ArtMatter.BEAM,"Roof",ArtMatter.TILES,"Ridge",ArtMatter.TILES,"Iron",ArtMatter.IRON,"Gilt",ArtMatter.BRASS,"Shutter",ArtMatter.PAINT,"Cloth",ArtMatter.CANVAS,"Linen",ArtMatter.CANVAS,"Moss",ArtMatter.MOSS);
	public Var sign_node;
	public Var phase=0.0;

	public ArtInn()
	{
		hooks|=Hook.process;
	}
	public static ArtInn New()=>new ArtInn();

	public Var setup(Var studio,Var seed_value)
	{
		seed_value=toint(seed_value);
		phase=tofloat(seed_value%97)*0.37;
		if(!T(studio.cache.has("inn/Inn"))){
			Var scene=MODEL.instantiate();
			foreach(Var part in Iter(scene.get_children())){
				if((part.O_ is MeshInstance3D)){{Var t1_=studio.cache;t1_["inn/"+part.name_]=A(bake(part.mesh_,studio),part.transform);}}
			}
			scene.free();
		}
		foreach(Var key in Iter(A("Inn","Sign"))){
			Var entry=studio.cache.get("inn/"+key);
			if(entry==Nil)continue;
			Var part2=(Var)new MeshInstance3D();
			part2.name_=key;
			part2.mesh_=entry[0];
			part2.transform=entry[1];
			part2.visibility_range_end=(key=="Inn"?((Var)230.0):((Var)90.0));
			part2.visibility_range_end_margin=10.0;
			if(key=="Sign"){
				part2.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
				sign_node=part2;
			}
			add_child(part2);
		}
		return default;
	}

	// Alle Flächen eines Blender-Objekts zu höchstens zwei Flächen zusammenfassen: matt mit Vertexfarbe aus der
	// Materialfarbe, leuchtend (Material "Glow") in der Fensterfarbe der Stadt.
	public static Var bake(Var source,Var studio)
	{
		Var @out=(Var)new ArrayMesh();
		foreach(Var glow in Iter(A(false,true))){
			Var verts=Pack3();
			Var normals=Pack3();
			Var colors=PackC();
			Var uvs=Pack2();
			Var index=PackI();
			foreach(Var i in Iter(source.get_surface_count())){
				Var mat=source.surface_get_material(i);
				Var key=(T(mat)?mat.resource_name.get_slice(".",0):((Var)""));
				if(((Var)((key=="Glow")))!=glow)continue;
				Var arrays=source.surface_get_arrays(i);
				Var @base=verts.size();
				Var points=Pack3(arrays[Mesh.ARRAY_VERTEX]);
				verts.append_array(points);
				Var dirs=Pack3(arrays[Mesh.ARRAY_NORMAL]);
				normals.append_array(dirs);
				foreach(Var j in Iter(points.size())){
					Var u=ArtForge.across(dirs[j]);
					uvs.append(Vec2(points[j].dot(u),points[j].dot(u.cross(dirs[j]))));
				}
				Var tint=(T(glow)?WINDOW:ArtMatter.dye((T(mat)?mat.albedo_color:Color.WHITE),SURFACES.get(key,ArtMatter.PLAIN)));
				Var block=PackC();
				block.resize(points.size());
				block.fill(tint);
				colors.append_array(block);
				Var tris=arrays[Mesh.ARRAY_INDEX];
				if(tris==Nil){
					foreach(Var j2 in Iter(points.size()))index.append(@base+j2);
				}
				else{
					foreach(Var j3 in Iter(tris))index.append(@base+j3);
				}
			}
			if(T(verts.is_empty()))continue;
			Var arrays2=A();
			arrays2.resize(Mesh.ARRAY_MAX);
			arrays2[Mesh.ARRAY_VERTEX]=verts;
			arrays2[Mesh.ARRAY_NORMAL]=normals;
			arrays2[Mesh.ARRAY_COLOR]=colors;
			arrays2[Mesh.ARRAY_TEX_UV]=uvs;
			arrays2[Mesh.ARRAY_INDEX]=index;
			@out.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays2);
			@out.surface_set_material(@out.get_surface_count()-1,(T(glow)?studio.glass:studio.timber));
		}
		return @out;
	}

	public override Var _process(Var _dt)
	{
		if(T(sign_node)&&T(sign_node.is_visible_in_tree())){
			Var t=Time.get_ticks_msec()*0.001+phase;
			{Var t2_=sign_node.rotation;t2_.x=0.09*sin(t*1.3)+0.04*sin(t*2.9);sign_node.rotation=t2_;}
		}
		return default;
	}
}
}
