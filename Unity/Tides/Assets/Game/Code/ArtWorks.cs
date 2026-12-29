#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtWorks : RefCounted
{
	// Models built in Blender (tools/world/*.py): one mesh per object, one material slot per kind of surface.
	public static readonly Var FILES=A("town","village","shipyard","nature","relics","tavern");
	// Reach of the three levels of detail in metres, by graphics quality.
	public static readonly Var NEAR=A(22.0,34.0,46.0,64.0);
	public static readonly Var FAR=A(70.0,105.0,140.0,190.0);
	// Names used by the simulation and the island plans.
	public static readonly Var ALIAS=D("wood","Firewood","barrel","Barrel","crate","Crate","chest","Coffer");
	public Var shelf=D();
	// Alles, was der Außenkamera die Sicht nehmen kann.
	public WorldSight sight=new WorldSight();

	public ArtWorks()
	{
	}
	public static ArtWorks New(Var p0){var o=new ArtWorks();o._init(p0);return o;}

	public Var _init(Var studio)
	{
		Var slots=D("Matter",studio.wood,"Glass",studio.glass,"Leaf",studio.leaf,"Bark",studio.bark,"Cloth",studio.awning,"Shore",studio.shore_);
		foreach(Var file in Iter(FILES)){
			Var path=((Var)("res://assets/world/%s.glb"))%file;
			if(!T(ResourceLoader.exists(path)))continue;
			Var state=load(path).get_state();
			foreach(Var i in Iter(state.get_node_count())){
				foreach(Var j in Iter(state.get_node_property_count(i))){
					if(state.get_node_property_name(i,j)!="mesh")continue;
					Var mesh=state.get_node_property_value(i,j);
					foreach(Var k in Iter(mesh.get_surface_count())){
						Var label=(T(mesh.surface_get_material(k))?(mesh.surface_get_material(k).resource_name).get_slice(".",0):((Var)"Matter"));
						mesh.surface_set_material(k,slots.get(label,studio.wood));
					}
					shelf[str(state.get_node_name(i))]=mesh;
				}
			}
		}
		return default;
	}

	public Var has(Var key)
	{
		return tobool(shelf.has(key));
	}

	// Best model for a level: the exact one, otherwise the next finer one.
	public Var part(Var key)=>part(key,((Var)0));
	public Var part(Var key,Var lod)
	{
		lod=toint(lod);
		key=ALIAS.get(key,key);
		for(long _level=L(lod),_levele=-1;_level>_levele;_level+=-1){
			Var level=_level;
			Var id=key+A("","_mid","_far")[level];
			if(T(shelf.has(id)))return shelf[id];
		}
		return Nil;
	}

	// Mesh nodes for every level from lod upwards, switched by distance.
	public Var place(Var parent,Var key,Var where,Var lod,Var grade)=>place(parent,key,where,lod,grade,A(),((Var)true));
	public Var place(Var parent,Var key,Var where,Var lod,Var grade,Var dyes)=>place(parent,key,where,lod,grade,dyes,((Var)true));
	public Var place(Var parent,Var key,Var where,Var lod,Var grade,Var dyes,Var shadow)
	{
		lod=toint(lod);grade=toint(grade);shadow=tobool(shadow);
		Var nodes=A();
		for(long _level=L(lod),_levele=3;_level<_levele;_level++){
			Var level=_level;
			Var id=key+A("","_mid","_far")[level];
			Var mesh=shelf.get(id);
			// Ohne eigenes Modell für diese Stufe steht das nächstfeinere.
			if(mesh==Nil&&T(nodes.is_empty()))mesh=part(key,level);
			if(mesh==Nil)continue;
			Var node=(Var)new MeshInstance3D();
			node.mesh_=mesh;
			node.name_=id;
			node.transform=where;
			Var from=(level>lod&&!T(nodes.is_empty())?A(0.0,NEAR[grade],FAR[grade])[level]:((Var)0.0));
			if(from>0.0){
				node.visibility_range_begin=from;
				// Die Stufen haben verschiedene Mittelpunkte. Ohne Überlappung fehlt das Haus kurz beim Wechsel.
				{Var t1_=nodes[-1];t1_.visibility_range_end=from+0.8;}
			}
			if(level==2||!T(shadow)||grade==0)node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
			parent.add_child(node);
			foreach(Var i in Iter(dyes.size()))node.set_instance_shader_parameter(A("dye_wall","dye_roof","dye_trim")[i],dyes[i]);
			nodes.append(node);
			// Der Schatten nah am Betrachter kommt vom einfachen Modell. Das spart im Hafen rund ein Drittel der Dreiecke.
			if(level==0&&T(shadow)&&grade>0&&T(shelf.has(key+"_mid"))){
				Var shade=(Var)new MeshInstance3D();
				shade.mesh_=shelf[key+"_mid"];
				shade.name_=key+"_shade";
				shade.transform=where;
				shade.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY;
				shade.visibility_range_end=NEAR[grade];
				node.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
				parent.add_child(shade);
			}
		}
		if(lod==0&&!T(nodes.is_empty()))sight.Add(nodes[0],shelf.get(key+"_mid",shelf.get(key+"_far",shelf.get(key))),nodes[0].global_transform);
		return nodes;
	}
}
}
