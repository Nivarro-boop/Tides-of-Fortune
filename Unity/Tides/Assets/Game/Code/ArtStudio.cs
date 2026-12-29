#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtStudio : RefCounted
{
	// Everything solid: surface library with one layer per vertex (Shaders/matter.shader).
	public Var wood=(Var)new ShaderMaterial();
	public Var timber;
	public Var unlit;
	public Var glass=(Var)new ShaderMaterial();
	public Var flag=(Var)new ShaderMaterial();
	public Var leaf=(Var)new ShaderMaterial();
	public Var cloth=(Var)new ShaderMaterial();
	public Var bark=(Var)new ShaderMaterial();
	public Var awning;
	public Var works;
	public Var folded;
	public Var vessel=(Var)new ShaderMaterial();
	public Var shore=(Var)new ShaderMaterial();
	public Var uniform_mat=(Var)new ShaderMaterial();
	public Var figure_mat=(Var)new ShaderMaterial();
	public Var cache=D();
	public Var frames=D();
	public Var touches=A();
	public Var stop=false;

	public ArtStudio()
	{
		timber=wood;
		unlit=ArtForge.matte(true);
	}
	public static ArtStudio New(){var o=new ArtStudio();o._init();return o;}

	public Var _maps(Var mat,Var key,Var asset)
	{
		Var @base="res://assets/materials/"+asset;
		mat.set_shader_parameter(key,load(@base+"_Diffuse.jpg"));
		mat.set_shader_parameter(key+"_n",load(@base+"_nor_gl.jpg"));
		mat.set_shader_parameter(key+"_r",load(@base+"_Rough.jpg"));
		return default;
	}

	public static Var library(Var mat)
	{
		foreach(Var map in Iter(A("albedo","normal","orm")))mat.set_shader_parameter("matter_"+map,load(((Var)("res://assets/world/matter_%s.jpg"))%map));
		return default;
	}

	public Var _init()
	{
		flag.shader=load("res://shaders/flag.shader");
		leaf.shader=load("res://shaders/foliage.shader");
		leaf.set_shader_parameter("leaves",load("res://assets/world/leaves.png"));
		leaf.set_shader_parameter("leaves_n",load("res://assets/world/leaves_n.png"));
		cloth.shader=load("res://shaders/sailcloth.shader");
		wood.shader=load("res://shaders/matter.shader");
		glass.shader=load("res://shaders/glow.shader");
		vessel.shader=load("res://shaders/carpentry.shader");
		uniform_mat.shader=load("res://shaders/captain.shader");
		shore.shader=load("res://shaders/shore.shader");
		bark.shader=load("res://shaders/bark.shader");
		foreach(Var mat in Iter(A(wood,vessel,cloth,shore,bark)))library(mat);
		awning=wood;
		works=(Var)ArtWorks.New(Me);
		_maps(uniform_mat,"wool","denim_fabric");
		_maps(uniform_mat,"leather","brown_leather");
		figure_mat.shader=load("res://shaders/figure.shader");
		_maps(figure_mat,"wool","denim_fabric");
		_maps(figure_mat,"leather","brown_leather");
		foreach(Var map in Iter(A("figure_c","figure_n")))figure_mat.set_shader_parameter(map,load(((Var)("res://assets/figure/%s.png"))%map));
		folded=cloth.duplicate();
		folded.set_shader_parameter("fold",0.934);
		return default;
	}

	public Var ship_key(Var kind,Var style,Var lod)=>ship_key(kind,style,lod,((Var)4));
	public Var ship_key(Var kind,Var style,Var lod,Var progress)
	{
		kind=toint(kind);lod=toint(lod);progress=toint(progress);
		return ((Var)("ship/%d/%d/%d/%d/%d/%d/%d"))%A(kind,style[0],style[1],style[2],style[3],lod,progress);
	}

	public Var ship_data(Var kind,Var style,Var lod)=>ship_data(kind,style,lod,((Var)4));
	public Var ship_data(Var kind,Var style,Var lod,Var progress)
	{
		kind=toint(kind);lod=toint(lod);progress=toint(progress);
		Var key=ship_key(kind,style,lod,progress);
		if(!T(cache.has(key))){
			Var arrays=((Var)ArtShip.New(kind,style,lod,progress)).build();
			cache[key]=A(ArtForge.mesh_from(arrays[0],vessel),ArtForge.mesh_from(arrays[1],cloth),ArtForge.mesh_from(arrays[2],flag));
			touches.append(key);
			if(touches.size()>42)cache.erase(touches.pop_front());
		}
		return cache[key];
	}

	public Var ship(Var parent,Var kind,Var style)=>ship(parent,kind,style,((Var)0),((Var)4));
	public Var ship(Var parent,Var kind,Var style,Var lod)=>ship(parent,kind,style,lod,((Var)4));
	public Var ship(Var parent,Var kind,Var style,Var lod,Var progress)
	{
		kind=toint(kind);lod=toint(lod);progress=toint(progress);
		Var root=(Var)new Node3D();
		root.name_="Vessel";
		parent.add_child(root);
		Var surfaces=ship_data(kind,style,lod,progress);
		ArtForge.render(root,surfaces[0],"Hull",lod<2);
		ArtForge.render(root,surfaces[1],"Canvas",lod<2);
		ArtForge.render(root,surfaces[2],"Pennants",false);
		return root;
	}
}
}
