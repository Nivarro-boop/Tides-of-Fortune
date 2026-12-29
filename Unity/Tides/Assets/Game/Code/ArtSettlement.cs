#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtSettlement : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var OAK=Col("72442e",ArtMatter.BEAM/255.0);
	public static readonly Var BRASS=Col("edb450",ArtMatter.BRASS/255.0);
	public static readonly Var STONE=Col("88796a",ArtMatter.MASONRY/255.0);
	public static readonly Var WHITE=Col("ffeaad",ArtMatter.BEAM/255.0);
	public static readonly Var DARK=Col("25353c",ArtMatter.IRON/255.0);
	public static readonly Var WALLS=A(Col("a98a63"),Col("ddd2ba"),Col("c98f6e"),Col("9a7f5e"),Col("b9a07a"),Col("8f7a5c"),Col("7fa0a0"),Col("d5cbb4"),Col("a69b86"),Col("ead9b4"));
	public static readonly Var ROOFS=A(Col("75685c"),Col("a8573a"),Col("8c5a40"),Col("6f6256"),Col("7a6a58"),Col("6d6053"),Col("66615a"),Col("4f6f7a"),Col("8f4a35"),Col("a8573a"));
	public Var signal_lamp;
	public Var grade=2;

	public ArtSettlement()
	{
	}
	public static ArtSettlement New()=>new ArtSettlement();

	// Fahnenmast eines Hafens. colors: Wappenfarben der Besitzer, siehe SimBook.flags.
	public Var build(Var a,Var d,Var studio,Var colors)
	{
		if(SimBook.errand(d,a.id)==3)_signal(a);
		Var m=(Var)ArtForge.New();
		Var flag=(Var)ArtForge.New();
		Var conquered=colors.size()>0;
		Var home=a.id==0;
		Var point=SimChart.flag_point(a);
		Var p=SimBook.vec(point-a.p,SimChart.land(a,point));
		m.cylinder(p-UP*0.34,0.57,0.53,STONE,12,0.46);
		m.cylinder(p,5.25,0.078,OAK,10,0.056);
		m.ball(p+UP*5.25,Vector3.ONE*0.133,BRASS,10,5);
		for(int n=0;n<System.Math.Max(1,(int)colors.size().I);n++)for(long _j=0,_je=8;_j<_je;_j++){
			Var color=(T(conquered)?Col(SimBook.COLORS[colors[n]]):DARK);
			Var j=_j;
			Var x=j*0.255;
			Var left=p+RT*x+UP*(5.08-1.42*n);
			Var right=left+RT*0.255;
			Var h=(j<7?((Var)1.31):((Var)0.96));
			flag.quad(left,left-UP*1.31,right-UP*h,right,color,BK);
			flag.quad(left,left-UP*0.078,right-UP*0.078,right,BRASS,BK);
		}
		for(int n=0;n<System.Math.Max(1,(int)colors.size().I);n++)foreach(Var side in Iter(A(-1,1)))flag.star(p+UP*(4.44-1.42*n)+RT*0.93+BK*0.023*side,RT*0.43,UP*0.52,8,WHITE,0.35);
		if(!T(home)&&T(conquered)){
			foreach(Var s in Iter(A(-1,1))){
				Var q=p+RT*s*1.6;
				m.cylinder(q-UP*0.65,1.24,0.32,STONE,8);
				m.cylinder(q+UP*0.59,0.15,0.39,BRASS,8);
				m.ball(q+UP*0.89,Vector3.ONE*0.22,BRASS,8,5);
			}
		}
		ArtForge.render(Me,m.mesh(studio.timber),"District");
		ArtForge.render(Me,flag.mesh(studio.flag),"Colours",false);
		return default;
	}

	/// Ein Dorf im Heimathafen. owner: Profil oder öffentliche Daten eines Spielers, leer für freie Bauplätze.
	/// Zwischen den Häusern der Stadt zeigt nur das eigene Dorf leere Bauplätze.
	public Var village(Var a,Var q,Var owner,Var mine,Var studio)
	{
		Var color=(T(owner.is_empty())?DARK:Col(SimBook.COLORS[owner.look_[4]]));
		foreach(Var i in Iter(SimBook.DISTRICTS.size())){
			Var level=SimBook.built(owner,i);
			if(q==0||T(mine)||level>0)_works(a,i,level,color,studio,q);
		}
		return default;
	}

	// Bauwerke des Heimatdorfs (tools/world/village.py): Jede Stufe setzt ein weiteres Modell auf das vorige.
	public Var _works(Var a,Var i,Var level,Var color,Var studio,Var q)
	{
		Var site=SimChart.district_site(a,i,q);
		Var turn=Frame3(UP,SimChart.district_yaw(a,i,q));
		// Die ersten drei Bauwerke sind für die kleinen Plätze am Fahnenmast gebaut.
		if(q>0&&i<3&&level>0)turn=turn.scaled(Vector3.ONE*1.3);
		Var at=SimBook.vec(site-a.p,SimChart.land(a,site));
		if(level<=0){
			studio.works.place(Me,"Plot",Xform(T(i<3)&&q==0?turn.scaled(Vec3(0.78,0.78,0.78)):turn,at),0,grade,A(WALLS[i],ROOFS[i],color));
			return default;
		}
		foreach(Var n in Iter(mini(level,SimBook.GRADES)))studio.works.place(Me,((Var)("Works%d%s"))%A(i,A("","b","c")[n]),Xform(turn,at),0,grade,A(WALLS[i],ROOFS[i],color));
		return default;
	}

	/// Werfthafen am Fuß des Werftstegs (tools/world/shipyard.py). level: Stufe, heaps: Lagen je Ware im Depot. Liefert die Laternen.
	public Var yard(Var a,int level,Var heaps,Var color,Var studio)
	{
		Var axis=SimChart.yard_axis(),side=axis.orthogonal();
		Var dyes=A(Col("a98a63"),Col("6f6256"),color);
		void put(string key,double k,double s,Var face,double up=0.0)
		{
			Var spot=SimStaff.at(a,k,s);
			studio.works.place(Me,key,Xform(Frame3(UP,atan2(face.x,face.y)),SimBook.vec(spot-a.p,SimChart.land(a,spot)+up)),0,grade,dyes);
		}
		put(level>=1?"Yard1":"YardLot1",SimStaff.HALL[0],SimStaff.HALL[1],-side,level>=1?0.12:0.0);
		put(level>=2?"Yard2":"YardLot2",SimStaff.CRANE[0],SimStaff.CRANE[1],axis);
		put(level>=3?"Yard3":"YardLot3",SimStaff.SLIP[0],SimStaff.SLIP[1],axis,level>=3?0.2:0.0);
		if(level>=1)put("YardGate",SimStaff.GATE[0],SimStaff.GATE[1],-axis);
		put("WorkDesk",SimStaff.DESK[0],SimStaff.DESK[1],-side);
		for(int i=0;i<SimStaff.KINDS;i++)put("Work"+i,SimStaff.BENCH[i,0],SimStaff.BENCH[i,1],i==SimStaff.BUILDER?-side:side);
		for(int i=0;i<heaps.size();i++)for(int n=0;n<heaps[i];n++)put("Goods"+i,SimStaff.stack(i),n%2==0?5.3:6.2,-side,0.52*(n/2));
		Var lamps=A();
		if(level>=1)foreach(var q in new[]{(SimStaff.GATE[0],2.2,2.7),(SimStaff.HALL[0]+2.9,7.2,2.4),(SimStaff.DESK[0],4.0,1.5)}){
			Var spot=SimStaff.at(a,q.Item1,q.Item2);
			lamps.append(SimBook.vec(spot,SimChart.land(a,spot)+q.Item3));
		}
		return lamps;
	}

	public Var _signal(Var a)
	{
		Var shape=(Var)new CylinderMesh();
		shape.top_radius=2.3;
		shape.bottom_radius=0.59;
		shape.height_=29.0;
		shape.radial_segments=16;
		Var material=(Var)new StandardMaterial3D();
		material.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		material.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA;
		material.blend_mode=BaseMaterial3D.BLEND_MODE_ADD;
		material.albedo_color=Col(1.0,0.79,0.32,0.115);
		shape.material=material;
		signal_lamp=(Var)new MeshInstance3D();
		signal_lamp.mesh_=shape;
		signal_lamp.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		Var rotor=(Var)new Node3D();
		add_child(rotor);
		rotor.position_=SimBook.vec(a.beacon-a.p,SimChart.land(a,a.beacon)+14.22);
		rotor.add_child(signal_lamp);
		{Var t1_=signal_lamp.rotation;t1_.x=PI*0.5+0.064;signal_lamp.rotation=t1_;}
		signal_lamp.position_=Vec3(0,-0.96,15.25);
		Var spin=rotor.create_tween().set_loops();
		spin.tween_property(rotor,"rotation:y",TAU,9.5).from(0.0);
		return default;
	}
}
}
