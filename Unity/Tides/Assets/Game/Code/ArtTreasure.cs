#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtTreasure : Node3D
{
	// Hinged lid and removable coins. Persistent time comes from the same clock as the loot cooldown.
	public static Var MODEL=>load("res://assets/captain/treasure.glb");
	public static Var B=>script(typeof(SimBook));
	public Var lid;
	public Var hoard;
	public Var movement;
	public Var opened=false;
	public Var known=false;

	public ArtTreasure()
	{
	}
	public static ArtTreasure New()=>new ArtTreasure();

	public Var setup(Var studio)
	{
		Var instance=MODEL.instantiate();
		add_child(instance);
		lid=instance.get_node("Lid");
		hoard=instance.get_node("Hoard");
		hoard.visible=false;
		foreach(Var _part in Iter(instance.get_children())){
			Var part=_part;
			part.visibility_range_end=72.0;
			part.visibility_range_end_margin=4.0;
			foreach(Var i in Iter(part.mesh_.get_surface_count())){
				Var source=part.mesh_.surface_get_material(i);
				Var key=source.resource_name.get_slice(".",0);
				Var cache_id="coffer/"+key;
				if(!T(studio.cache.has(cache_id))){
					Var mat=source.duplicate();
					Var timber=In(key,A("Mahogany","Teak","Ebony"));
					if(T(timber)||In(key,A("Forged","Orichalcum","Gilt"))){
						Var path="res://assets/materials/"+(T(timber)?((Var)"rough_wood"):((Var)"metal_plate"));
						mat.normal_enabled=true;
						mat.normal_texture=load(path+"_nor_gl.jpg");
						mat.normal_scale=0.62;
						mat.roughness_texture=load(path+"_Rough.jpg");
						mat.roughness=0.91;
						mat.texture_filter=BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC;
						if(T(timber)){
							mat.albedo_texture=load(path+"_Diffuse.jpg");
							mat.albedo_color=(key=="Teak"?Col("fbc59e"):(key=="Mahogany"?Col("ce835b"):Col("663635")));
						}
					}
					if(In(key,A("Turquoise","Bullion","Gilt"))){
						mat.emission_enabled=true;
						mat.emission=mat.albedo_color;
						mat.emission_energy_multiplier=(key=="Turquoise"?((Var)0.23):((Var)0.13));
					}
					{Var t1_=studio.cache;t1_[cache_id]=mat;}
				}
				part.set_surface_override_material(i,studio.cache[cache_id]);
			}
		}
		return default;
	}

	public Var sync(Var remaining)
	{
		remaining=tofloat(remaining);
		Var now_open=remaining>0.0;
		if(T(known)&&now_open==opened)return default;
		known=true;
		opened=now_open;
		if(T(movement))movement.kill();
		{Var t2_=hoard.position_;t2_.y=0.0;hoard.position_=t2_;}
		if(!T(opened)||remaining<SimBook.CHEST_COOLDOWN-1.6){
			{Var t3_=lid.rotation;t3_.x=(T(opened)?((Var)(-1.87)):((Var)0.0));lid.rotation=t3_;}
			hoard.visible=false;
			return default;
		}
		hoard.visible=true;
		movement=create_tween();
		movement.tween_property(lid,"rotation:x",-1.96,0.49).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT);
		movement.tween_property(lid,"rotation:x",-1.87,0.21).set_trans(Tween.TRANS_SINE);
		movement.tween_interval(1.35);
		movement.tween_property(hoard,"position:y",-0.31,0.46).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN);
		movement.tween_callback(hoard.hide_);
		return default;
	}
}
}
