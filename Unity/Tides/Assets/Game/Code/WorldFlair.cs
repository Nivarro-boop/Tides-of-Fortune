#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Rauch, Mündungsfeuer, Gischt, Glut, Funkeln und Blitze.</summary>
public sealed class WorldFlair : Node3D
{
	public static Var B=>script(typeof(SimBook));
	public static Var ATLAS=>load("res://assets/tide.png");
	public const double PUFF=0.0;
	public const double DISC=1.0;
	public const double RING=2.0;
	public const double STAR=3.0;
	public static readonly Var CAPS=A(A(110,70),A(200,130),A(340,210),A(460,290));
	public static readonly Var AMOUNT=A(0.4,0.65,1.0,1.3);
	public Var soft;
	public Var glow;
	public Var grade=2;
	public Var m=1.0;
	public Var wind;
	public Var lights=A();
	public Var light_cursor=0;
	public Var pending=A();
	public Var bolt;
	public Var bolt_time=0.0;
	// Time and strength of the waves, so that splashes start on the surface.
	public Var tide=0.0;
	public Var rough=0.0;
	public Var smoke_mat=(Var)new ShaderMaterial();
	public Var flare_mat=(Var)new ShaderMaterial();

	public WorldFlair()
	{
		wind=Vec3(0.8,0.0,0.3);
	}
	public static WorldFlair New()=>new WorldFlair();

	public Var setup(Var q)
	{
		q=toint(q);
		name="Flair";
		smoke_mat.shader=load("res://shaders/puff.shader");
		flare_mat.shader=load("res://shaders/flare.shader");
		foreach(Var mat in Iter(A(smoke_mat,flare_mat)))mat.set_shader_parameter("tide_noise",ATLAS);
		// Nach dem Wasser zeichnen, sonst überdeckt die Wasseroberfläche die Partikel.
		smoke_mat.render_priority=10;
		flare_mat.render_priority=11;
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var l=(Var)new OmniLight3D();
			l.shadow_enabled=false;
			l.visible=false;
			l.omni_attenuation=1.6;
			add_child(l);
			lights.append(D("node",l,"t",0.0,"span",1.0,"energy",0.0));
		}
		bolt=(Var)new MeshInstance3D();
		bolt.name_="Lightning";
		bolt.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		bolt.layers=4;
		Var mat2=(Var)new StandardMaterial3D();
		mat2.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		mat2.blend_mode=BaseMaterial3D.BLEND_MODE_ADD;
		mat2.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA;
		mat2.cull_mode=BaseMaterial3D.CULL_DISABLED;
		mat2.vertex_color_use_as_albedo=true;
		mat2.disable_fog=true;
		mat2.render_priority=12;
		bolt.material_override=mat2;
		bolt.visible=false;
		add_child(bolt);
		quality(q);
		return default;
	}

	public Var quality(Var q)
	{
		q=toint(q);
		grade=q;
		m=AMOUNT[q];
		foreach(Var layer in Iter(A(soft,glow))){
			if(T(layer))layer.node_.queue_free();
		}
		soft=_layer(smoke_mat,CAPS[q][0]);
		glow=_layer(flare_mat,CAPS[q][1]);
		return default;
	}

	public Var _layer(Var mat,Var cap)
	{
		cap=toint(cap);
		Var layer=(Var)WorldFlair_Layer.New();
		layer.cap_=cap;
		layer.mm=(Var)new MultiMesh();
		{Var t1_=layer.mm;t1_.transform_format=MultiMesh.TRANSFORM_3D;}
		{Var t2_=layer.mm;t2_.use_colors=true;}
		{Var t3_=layer.mm;t3_.use_custom_data=true;}
		Var quad=(Var)new QuadMesh();
		quad.size_=Vector2.ONE;
		{Var t4_=layer.mm;t4_.mesh_=quad;}
		{Var t5_=layer.mm;t5_.instance_count=cap;}
		{Var t6_=layer.mm;t6_.visible_instance_count=0;}
		{Var t7_=layer.mm;t7_.custom_aabb=Box3(Vec3(-4000,-200,-4000),Vec3(8000,600,8000));}
		layer.node_=(Var)new MultiMeshInstance3D();
		{Var t8_=layer.node_;t8_.multimesh=layer.mm;}
		{Var t9_=layer.node_;t9_.material_override=mat;}
		{Var t10_=layer.node_;t10_.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;}
		{Var t11_=layer.node_;t11_.layers=4;}
		add_child(layer.node_);
		foreach(Var list in Iter(A(layer.pos,layer.vel,layer.col,layer.form_,layer.left_,layer.span,layer.size_,layer.phys)))list.resize(cap);
		return layer;
	}

	// Ein Partikel. drift: wie stark der Wind ihn mitnimmt.
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape)=>_emit(layer,p,v,c,life,s0,s1,shape,((Var)0.0),((Var)0.0),((Var)0.0),((Var)false),((Var)0.0));
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape,Var drag)=>_emit(layer,p,v,c,life,s0,s1,shape,drag,((Var)0.0),((Var)0.0),((Var)false),((Var)0.0));
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape,Var drag,Var gravity)=>_emit(layer,p,v,c,life,s0,s1,shape,drag,gravity,((Var)0.0),((Var)false),((Var)0.0));
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape,Var drag,Var gravity,Var spin)=>_emit(layer,p,v,c,life,s0,s1,shape,drag,gravity,spin,((Var)false),((Var)0.0));
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape,Var drag,Var gravity,Var spin,Var flat)=>_emit(layer,p,v,c,life,s0,s1,shape,drag,gravity,spin,flat,((Var)0.0));
	public Var _emit(Var layer,Var p,Var v,Var c,Var life,Var s0,Var s1,Var shape,Var drag,Var gravity,Var spin,Var flat,Var drift)
	{
		life=tofloat(life);s0=tofloat(s0);s1=tofloat(s1);shape=tofloat(shape);drag=tofloat(drag);gravity=tofloat(gravity);spin=tofloat(spin);flat=tobool(flat);drift=tofloat(drift);
		Var i=layer.n;
		if(i>=layer.cap_)i=randi()%layer.cap_;
		else {layer.n+=1;}
		{Var t12_=layer.pos;t12_[i]=p;}
		{Var t13_=layer.vel;t13_[i]=v;}
		{Var t14_=layer.col;t14_[i]=c;}
		{Var t15_=layer.form_;t15_[i]=Col(randf()*TAU,(T(flat)?((Var)1.0):((Var)0.0)),shape,randf());}
		{Var t16_=layer.left_;t16_[i]=life;}
		{Var t17_=layer.span;t17_[i]=life;}
		{Var t18_=layer.size_;t18_[i]=Vec3(s0,s1,drift);}
		{Var t19_=layer.phys;t19_[i]=Vec3(drag,gravity,spin);}
		return default;
	}

	public static Var _scatter(Var r)
	{
		r=tofloat(r);
		return Vec3(randf_range(-1,1),randf_range(-0.5,0.5),randf_range(-1,1))*r;
	}

	public Var _count(Var n)
	{
		n=tofloat(n);
		return toint(maxi(1,roundi(n*m)));
	}

	public Var _later(Var delay,Var action)
	{
		delay=tofloat(delay);
		pending.append(A(delay,action));
		return default;
	}

	public Var _flash(Var p,Var c,Var energy,Var reach,Var time)
	{
		energy=tofloat(energy);reach=tofloat(reach);time=tofloat(time);
		if(grade<1)return default;
		Var slot=lights[light_cursor];
		light_cursor=(light_cursor+1)%lights.size();
		Var l=slot.node_;
		l.position_=p;
		l.light_color=c;
		l.omni_range=reach;
		l.light_energy=energy;
		l.visible=true;
		slot.t=time;
		slot.span=time;
		slot.energy_=energy;
		return default;
	}

	// Effekt aus der Simulation: Art, Position, Höhe und Zusatzwert.
	// carry: Fahrt des Schiffs, von dem der Effekt ausgeht. span: dessen Länge.
	public Var fx(Var kind,Var at,Var y,Var arg)=>fx(kind,at,y,arg,Vector3.ZERO,((Var)0.0));
	public Var fx(Var kind,Var at,Var y,Var arg,Var carry)=>fx(kind,at,y,arg,carry,((Var)0.0));
	public Var fx(Var kind,Var at,Var y,Var arg,Var carry,Var span)
	{
		y=tofloat(y);arg=tofloat(arg);
		Var p=SimBook.vec(at,y);
		{
			Var t20_=kind;
			if(t20_=="northstar"){
				Var dir=SimBook.vec(SimBook.fwd(arg),0.0);
				_emit(glow,p,dir*2.7,Col(1.0,0.72,0.24),0.135,0.94,0.13,STAR);
				foreach(Var i in Iter(_count(4))){
					_emit(soft,p+dir*0.24,dir*3.1+_scatter(0.48)+Vector3.UP*0.59,Col(0.94,0.88,0.79,0.51),0.64,0.25,0.86,PUFF,0.83,-0.35);
				}
				_flash(p,Col(1.0,0.69,0.32),2.3,4.0,0.14);
			}
			else if(t20_=="blast"){
				if(y>=1.0)broadside(p,arg,carry,span);
				else {impact(p,1.0,carry);}
			}
			else if(t20_=="splash"){
				if(y>=0.5)column(p);
				else {ripple(p);}
			}
			else if(t20_=="wood"){
				if(arg>0)impact(p,0.6,carry);
				else {dust(p);}
			}
			else if(t20_=="slam")sheet(at,y,arg);
			else if(t20_=="scrape"){
				if(arg>0)impact(p,0.22,carry);
				else {dust(p);}
			}
			else if(t20_=="sink")sink(p);
			else if(t20_=="smoke")smoke(p);
			else if(t20_=="treasure")treasure(p);
			else if(t20_=="heal")twinkle(p,Col(0.45,1.0,0.62),10,-1.4);
			else if(t20_=="gather")twinkle(p,Col(0.85,1.0,0.55),5,-0.8);
			else if(t20_=="strike")strike_fx(p);
			else if(t20_=="slash")slash_fx(p,arg);
			else if(t20_=="level")level(p);
		}
		return default;
	}

	// The bow falls into a wave: water is thrown up on both sides.
	public Var sheet(Var at,Var power,Var yaw)
	{
		Var ahead=SimBook.fwd(yaw);
		Var side=ahead.orthogonal();
		double up=Lift(at.x,at.y);
		foreach(Var i in Iter(_count(9))){
			foreach(Var k in Iter(A(-1.0,1.0))){
				Var spot=at+ahead*randf_range(-1.2,1.0)+side*k*randf_range(0.5,1.3);
				spray(SimBook.vec(spot,0.35+up),SimBook.vec(side*k*randf_range(1.6,4.4)*power+ahead*randf_range(0.5,3.0),randf_range(2.6,5.4)*power),minf(1.0,power));
			}
		}
		_emit(soft,SimBook.vec(at,0.28+up),Vector3.ZERO,Col(0.9,1.0,1.0,0.6),1.3,1.4,5.5*power,RING,0.0,0.0,0.0,true);
		return default;
	}

	// Breitseite: Mündungsfeuer nacheinander entlang der Bordwand, dann Pulverdampf.
	public Var broadside(Var p,Var heading,Var carry,Var span)
	{
		heading=tofloat(heading);span=tofloat(span);
		Var dir=SimBook.vec(SimBook.fwd(heading),0.0);
		Var along=Vec3(-dir.z,0.0,dir.x);
		Var guns=1;
		if(grade>=1)guns=(In(span,SimBook.LENGTH)?SimBook.GUNS[SimBook.LENGTH.find(span)]:(span>0.0?clampi(roundi(span/4.5),1,6):((Var)3)));
		Var gap=(span>0.0?span*0.6/maxf(guns-1,1):((Var)2.4));
		foreach(Var k in Iter(guns)){
			Var spot=p+along*(k-(guns-1)*0.5)*gap;
			if(k==0)muzzle(spot,dir,carry);
			else {_later(0.06*k,fn("muzzle").bind(spot,dir,carry));}
		}
		_flash(p+dir*1.5,Col(1.0,0.68,0.33),6.0,16.0,0.3);
		return default;
	}

	public Var muzzle(Var p,Var dir)=>muzzle(p,dir,Vector3.ZERO);
	public Var muzzle(Var p,Var dir,Var carry)
	{
		_emit(glow,p+dir*1.4,carry+dir*3.5,Col(1.0,0.68,0.28,1.0),0.34,4.2,1.8,DISC);
		_emit(glow,p+dir*0.9,carry,Col(1.0,0.96,0.82,1.0),0.2,3.1,0.8,STAR);
		foreach(Var i in Iter(_count(9))){
			_emit(glow,p+dir*0.8,carry+dir*randf_range(13.0,24.0)+_scatter(3.4)+Vector3.UP*randf_range(0.0,3.2),Col(1.0,0.62,0.22,1.0),randf_range(0.32,0.58),0.24,0.05,DISC,1.2,7.0);
		}
		// Der Pulverdampf behält zuerst die Fahrt des Schiffs und bleibt dann im Wind zurück.
		foreach(Var i2 in Iter(_count(8))){
			_emit(soft,p+dir*randf_range(0.8,2.8)+_scatter(0.5),carry*0.9+dir*randf_range(4.0,10.0)+_scatter(1.5)+Vector3.UP*randf_range(0.4,1.4),Col(0.94,0.94,0.91,0.82),randf_range(2.9,4.3),randf_range(1.3,1.9),randf_range(4.4,6.4),PUFF,0.9,-0.25,randf_range(-0.4,0.4),false,0.9);
		}
		return default;
	}

	// Treffer: Feuerball, Glut und dunkler Qualm.
	public Var impact(Var p,Var scale)=>impact(p,scale,Vector3.ZERO);
	public Var impact(Var p,Var scale,Var carry)
	{
		scale=tofloat(scale);
		_emit(glow,p,carry+Vector3.UP*1.5,Col(1.0,0.58,0.22,1.0),0.34,3.8*scale,0.9,DISC);
		_emit(glow,p,carry,Col(1.0,0.93,0.65,1.0),0.19,2.8*scale,0.5,STAR);
		foreach(Var i in Iter(_count(14*scale))){
			_emit(glow,p,carry+_scatter(1.0).normalized()*randf_range(3.5,9.5)+Vector3.UP*randf_range(2.2,8.0),Col(1.0,randf_range(0.45,0.75),0.2,1.0),randf_range(0.6,1.25),0.22,0.04,DISC,0.8,9.0);
		}
		foreach(Var i2 in Iter(_count(6*scale))){
			_emit(soft,p+_scatter(0.5),carry*0.8+Vector3.UP*randf_range(1.0,2.4)+_scatter(0.9),Col(0.32,0.3,0.29,0.78),randf_range(2.1,3.2),1.2*scale,3.8*scale,PUFF,0.9,-0.6,randf_range(-0.4,0.4),false,0.7);
		}
		_flash(p,Col(1.0,0.55,0.25),5.2*scale,13.0,0.32);
		return default;
	}

	public Var strike_fx(Var p)
	{
		_emit(glow,p,Vector3.ZERO,Col(1.0,0.95,0.78,0.95),0.18,1.7,0.35,STAR);
		foreach(Var i in Iter(_count(6))){
			_emit(glow,p,_scatter(1.0).normalized()*randf_range(2.5,5.5)+Vector3.UP*randf_range(0.5,2.5),Col(1.0,randf_range(0.7,0.92),0.35,0.95),randf_range(0.24,0.42),0.14,0.03,DISC,1.4,8.0);
		}
		return default;
	}

	public Var slash_fx(Var p,Var heading)
	{
		heading=tofloat(heading);
		Var arc=heading;
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var a=arc-0.65+0.65*i;
			Var pos=p+SimBook.vec(SimBook.fwd(a)*1.05,0.12-0.12*i);
			_emit(glow,pos,SimBook.vec(SimBook.fwd(a)*1.5,0.0),Col(1.0,0.92,0.68,0.65),0.14,0.55,0.1,STAR);
		}
		return default;
	}

	// Kugel schlägt ins Wasser: Fontäne, Gischtnebel und Ring auf dem Wasser.
	public Var column(Var p)
	{
		double up=Lift(p.x,p.z);
		Var @base=Vec3(p.x,0.3+up,p.z);
		foreach(Var i in Iter(_count(12))){
			_emit(soft,@base+_scatter(0.3),Vec3(randf_range(-1.6,1.6),randf_range(6.0,10.5),randf_range(-1.6,1.6)),Col(0.86,0.97,1.0,0.9),randf_range(0.9,1.3),randf_range(0.3,0.45),randf_range(0.6,0.95),DISC,0.3,13.0);
		}
		foreach(Var i2 in Iter(_count(3))){
			_emit(soft,@base+Vector3.UP*randf_range(0.5,2.0),Vector3.UP*randf_range(0.8,1.6)+_scatter(0.6),Col(0.92,0.98,1.0,0.5),randf_range(1.2,1.8),0.9,2.8,PUFF,1.5,0.0,0.3,false,0.6);
		}
		_emit(soft,Vec3(p.x,0.28+up,p.z),Vector3.ZERO,Col(0.9,1.0,1.0,0.75),1.4,1.2,6.0,RING,0.0,0.0,0.0,true);
		_emit(soft,Vec3(p.x,0.27+up,p.z),Vector3.ZERO,Col(0.86,1.0,1.0,0.55),1.0,0.6,3.5,DISC,0.0,0.0,0.0,true);
		return default;
	}

	// Kleiner Spritzer beim Schwimmen oder Springen.
	public double Lift(Var x,Var z)=>SimSailing.Level(x.R,z.R,tide.R,rough.R);
	public Var lift(Var p)=>Lift(p.x,p.y);

	public Var ripple(Var p)
	{
		double up=Lift(p.x,p.z);
		Var @base=Vec3(p.x,0.25+up,p.z);
		foreach(Var i in Iter(_count(4))){
			_emit(soft,@base,Vec3(randf_range(-1,1),randf_range(2.5,4.0),randf_range(-1,1)),Col(0.88,0.98,1.0,0.8),randf_range(0.45,0.7),0.12,0.25,DISC,0.3,11.0);
		}
		_emit(soft,Vec3(p.x,0.28+up,p.z),Vector3.ZERO,Col(0.9,1.0,1.0,0.55),0.9,0.4,2.2,RING,0.0,0.0,0.0,true);
		return default;
	}

	public Var sink(Var p)
	{
		double up=Lift(p.x,p.z);
		Var water=Vec3(p.x,0.28+up,p.z);
		for(long _k=0,_ke=2;_k<_ke;_k++){
			Var k=_k;
			_emit(soft,water,Vector3.ZERO,Col(0.9,1.0,1.0,0.7),2.0+k*0.8,2.0+k,12.0+k*4.0,RING,0.0,0.0,0.0,true);
		}
		foreach(Var i in Iter(_count(18))){
			_emit(soft,water+_scatter(1.5),Vec3(randf_range(-2.5,2.5),randf_range(5.0,9.0),randf_range(-2.5,2.5)),Col(0.86,0.97,1.0,0.9),randf_range(1.0,1.4),0.4,1.0,DISC,0.3,12.0);
		}
		foreach(Var i2 in Iter(_count(8))){
			_emit(soft,Vec3(p.x,1.0+up,p.z)+_scatter(1.5),Vector3.UP*randf_range(1.5,3.5)+_scatter(0.6),Col(0.25,0.24,0.24,0.7),randf_range(3.5,5.0),1.6,5.0,PUFF,0.6,-1.0,randf_range(-0.3,0.3),false,1.0);
		}
		foreach(Var i3 in Iter(_count(12))){
			_emit(glow,p+Vector3.UP,_scatter(1.0).normalized()*randf_range(2.0,6.0)+Vector3.UP*randf_range(3.0,7.0),Col(1.0,randf_range(0.45,0.7),0.2,1.0),randf_range(0.6,1.2),0.16,0.03,DISC,0.6,8.0);
		}
		_flash(p+Vector3.UP*1.5,Col(1.0,0.6,0.3),6.0,16.0,0.4);
		return default;
	}

	public Var smoke(Var p)
	{
		foreach(Var i in Iter(_count(6))){
			_emit(soft,p+_scatter(0.5),Vector3.UP*randf_range(0.6,1.4)+_scatter(0.5),Col(0.72,0.72,0.7,0.6),randf_range(1.6,2.4),0.6,2.2,PUFF,1.2,-0.4,randf_range(-0.4,0.4),false,0.6);
		}
		return default;
	}

	public Var dust(Var p)
	{
		foreach(Var i in Iter(_count(4))){
			_emit(soft,p+_scatter(0.6),_scatter(1.0)+Vector3.UP*0.6,Col(0.86,0.74,0.56,0.5),randf_range(0.9,1.3),0.4,1.5,PUFF,1.5,0.5,randf_range(-0.4,0.4),false,0.3);
		}
		return default;
	}

	// Beute: goldene Funken springen aus der Truhe.
	public Var treasure(Var p)
	{
		_emit(glow,p,Vector3.ZERO,Col(1.0,0.82,0.35,0.9),0.4,0.6,3.0,DISC);
		foreach(Var i in Iter(_count(16))){
			_emit(glow,p+_scatter(0.2),Vec3(randf_range(-1.8,1.8),randf_range(3.0,6.0),randf_range(-1.8,1.8)),Col(1.0,randf_range(0.75,0.9),0.3,1.0),randf_range(1.0,1.6),randf_range(0.22,0.34),0.05,STAR,0.6,5.5,randf_range(-3.0,3.0));
		}
		_flash(p,Col(1.0,0.8,0.4),3.5,9.0,0.6);
		return default;
	}

	public Var twinkle(Var p,Var c,Var count,Var gravity)
	{
		count=toint(count);gravity=tofloat(gravity);
		foreach(Var i in Iter(_count(count))){
			_emit(glow,p+_scatter(0.5),Vec3(randf_range(-0.6,0.6),randf_range(0.8,2.0),randf_range(-0.6,0.6)),c,randf_range(0.9,1.5),0.22,0.04,STAR,0.5,gravity,randf_range(-2.0,2.0));
		}
		return default;
	}

	// Neue Stufe: zwei feine goldene Ringe am Boden und eine Säule aus Funken.
	public Var level(Var p)
	{
		Var ground=p+Vector3.UP*0.1;
		_emit(glow,ground,Vector3.ZERO,Col(1.0,0.82,0.35,0.68),1.2,0.9,6.2,RING,0.0,0.0,0.6,true);
		_later(0.22,Lam(_q2=>{_emit(glow,ground,Vector3.ZERO,Col(1.0,0.9,0.52,0.56),1.0,0.6,4.5,RING,0.0,0.0,-0.6,true);return default;}));
		foreach(Var i in Iter(_count(26))){
			_emit(glow,p+Vec3(randf_range(-0.7,0.7),randf_range(0.0,0.4),randf_range(-0.7,0.7)),Vec3(0,randf_range(2.5,6.0),0)+_scatter(0.4),Col(1.0,randf_range(0.78,0.95),0.4,0.92),randf_range(1.2,1.9),0.22,0.04,STAR,0.7,-0.4,randf_range(-3.0,3.0));
		}
		_flash(p+Vector3.UP,Col(1.0,0.85,0.45),3.2,9.0,0.85);
		return default;
	}

	// Gischt am Bug eines schnellen Schiffs.
	public Var spray(Var p,Var v,Var strength)
	{
		strength=tofloat(strength);
		_emit(soft,p,v,Col(0.95,0.99,1.0,0.55*strength),randf_range(0.7,1.0),0.6,2.3,PUFF,1.4,4.0,randf_range(-0.6,0.6),false,0.4);
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			_emit(soft,p,v*randf_range(1.0,1.4)+Vector3.UP*randf_range(1.0,2.5),Col(0.9,0.98,1.0,0.85),randf_range(0.5,0.75),0.16,0.26,DISC,0.4,10.0);
		}
		return default;
	}

	// Rauchfahne und Glut hinter einer Kanonenkugel.
	public Var trail(Var p)
	{
		_emit(soft,p,Vector3.UP*0.3,Col(0.86,0.86,0.84,0.34),0.55,0.24,0.78,PUFF,1.0,-0.2,0.0,false,0.3);
		_emit(glow,p,Vector3.ZERO,Col(1.0,0.68,0.28,0.72),0.16,0.34,0.08,DISC);
		return default;
	}

	// Blitz in der Ferne: gezackte Linie vom Himmel zum Wasser.
	public Var strike(Var ground,Var right)
	{
		Var mesh=(Var)new ImmediateMesh();
		mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLES);
		Var top=ground+Vector3.UP*randf_range(62.0,80.0);
		Var points=A(top);
		for(long _k=1,_ke=13;_k<_ke;_k++){
			Var k=_k;
			Var t=k/13.0;
			points.append(top.lerp(ground,t)+right*randf_range(-4.5,4.5)*(1.0-t*0.4)+Vec3(randf_range(-1.5,1.5),0,randf_range(-1.5,1.5)));
		}
		points.append(ground);
		_zigzag(mesh,points,right,0.75,Col(0.82,0.9,1.0,1.0));
		Var fork=A(points[5]);
		for(long _k2=1,_k2e=6;_k2<_k2e;_k2++){
			Var k2=_k2;
			fork.append(fork[-1]+Vec3(0,-randf_range(4.0,7.0),0)+right*randf_range(1.0,4.5));
		}
		_zigzag(mesh,fork,right,0.45,Col(0.7,0.82,1.0,0.8));
		mesh.surface_end();
		bolt.mesh_=mesh;
		bolt.visible=true;
		bolt_time=0.34;
		_flash(ground+Vector3.UP*30.0,Col(0.75,0.85,1.0),8.0,140.0,0.3);
		return default;
	}

	public static Var _zigzag(Var mesh,Var points,Var right,Var width,Var c)
	{
		width=tofloat(width);
		foreach(Var k in Iter(points.size()-1)){
			Var a=points[k];
			Var b=points[k+1];
			Var wa=right*width*(1.0-tofloat(k)/points.size()*0.5);
			Var wb=right*width*(1.0-tofloat(k+1)/points.size()*0.5);
			foreach(Var v in Iter(A(a-wa,a+wa,b+wb,a-wa,b+wb,b-wb))){
				mesh.surface_set_color(c);
				mesh.surface_add_vertex(v);
			}
		}
		return default;
	}

	public Var animate(Var dt,Var breeze,Var daylight)=>animate(dt,breeze,daylight,Color.WHITE);
	public Var animate(Var dt,Var breeze,Var daylight,Var ambient)
	{
		dt=tofloat(dt);daylight=tofloat(daylight);
		wind=breeze;
		smoke_mat.set_shader_parameter("light",0.34+0.66*daylight);
		smoke_mat.set_shader_parameter("smoke_tint",ambient.lerp(Color.WHITE,0.38));
		for(long _i=L(pending.size()-1),_ie=-1;_i>_ie;_i+=-1){
			Var i=_i;
			{Var t21_=pending[i];t21_[0]-=dt;}
			if(pending[i][0]<=0.0){
				Var action=pending[i][1];
				pending.remove_at(i);
				action.call();
			}
		}
		_update(soft,dt,0.12,1.4);
		_update(glow,dt,0.03,1.2);
		foreach(Var _slot in Iter(lights)){
			Var slot=_slot;
			if(slot.t<=0.0)continue;
			slot.t-=dt;
			Var k=maxf(0.0,slot.t/slot.span);
			{Var t22_=slot.node_;t22_.light_energy=slot.energy_*k*k;}
			if(slot.t<=0.0){{Var t23_=slot.node_;t23_.visible=false;}}
		}
		if(bolt_time>0.0){
			bolt_time-=dt;
			bolt.visible=bolt_time>0.0&&fmod(bolt_time*26.0,1.0)>0.28;
		}
		return default;
	}

	public Var _update(Var layer,Var dt,Var rise,Var power)
	{
		dt=tofloat(dt);rise=tofloat(rise);power=tofloat(power);
		Var i=0;
		Var mm=layer.mm;
		while(i<layer.n){
			Var rest=layer.left_[i]-dt;
			if(rest<=0.0){
				Var last=layer.n-1;
				if(i!=last){
					{Var t24_=layer.pos;t24_[i]=layer.pos[last];}
					{Var t25_=layer.vel;t25_[i]=layer.vel[last];}
					{Var t26_=layer.col;t26_[i]=layer.col[last];}
					{Var t27_=layer.form_;t27_[i]=layer.form_[last];}
					{Var t28_=layer.left_;t28_[i]=layer.left_[last];}
					{Var t29_=layer.span;t29_[i]=layer.span[last];}
					{Var t30_=layer.size_;t30_[i]=layer.size_[last];}
					{Var t31_=layer.phys;t31_[i]=layer.phys[last];}
				}
				layer.n=last;
				continue;
			}
			{Var t32_=layer.left_;t32_[i]=rest;}
			Var ph=layer.phys[i];
			Var v=layer.vel[i];
			if(ph.x>0.0)v*=maxf(0.0,1.0-ph.x*dt);
			v.y-=ph.y*dt;
			{Var t33_=layer.vel;t33_[i]=v;}
			Var sz=layer.size_[i];
			Var p=layer.pos[i]+(v+wind*sz.z)*dt;
			{Var t34_=layer.pos;t34_[i]=p;}
			Var t=1.0-rest/layer.span[i];
			Var s=lerpf(sz.x,sz.y,1.0-(1.0-t)*(1.0-t));
			Var c=layer.col[i];
			Var f=layer.form_[i];
			if(ph.z!=0.0){
				f.r+=ph.z*dt;
				{Var t35_=layer.form_;t35_[i]=f;}
			}
			mm.set_instance_transform(i,Xform(Basis.from_scale(Vec3(s,s,s)),p));
			mm.set_instance_color(i,Col(c.r,c.g,c.b,c.a*minf(1.0,t/rise)*pow(1.0-t,power)));
			mm.set_instance_custom_data(i,f);
			i+=1;
		}
		mm.visible_instance_count=layer.n;
		return default;
	}
}

public sealed class WorldFlair_Layer : RefCounted
{
	public Var node;
	public Var mm;
	public Var cap=0;
	public Var n=0;
	public Var pos;
	public Var vel;
	public Var col;
	public Var form;
	public Var left;
	public Var span;
	public Var size;
	public Var phys;

	public WorldFlair_Layer()
	{
		pos=Pack3();
		vel=Pack3();
		col=PackC();
		form=PackC();
		left=PackF();
		span=PackF();
		size=Pack3();
		phys=Pack3();
	}
	public static WorldFlair_Layer New()=>new WorldFlair_Layer();
}
}
