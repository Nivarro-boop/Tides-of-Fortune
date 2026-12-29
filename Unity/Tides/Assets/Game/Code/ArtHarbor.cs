#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class ArtHarbor : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var UP=Vector3.UP;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var CREAM=Col("f7dea4",ArtMatter.PAINT/255.0);
	public static readonly Var ROOF=Col("b6452b",ArtMatter.TILES/255.0);
	public static readonly Var DARK=Col("402d32",ArtMatter.BEAM/255.0);
	public static readonly Var IRON=Col("273b49",ArtMatter.IRON/255.0);
	public static readonly Var WOOD=Col("865139",ArtMatter.BEAM/255.0);
	public static readonly Var OAK=Col("ac693d",ArtMatter.BEAM/255.0);
	public static readonly Var PINE=Col("cf9053",ArtMatter.BEAM/255.0);
	public static readonly Var GOLD=Col("eeb452",ArtMatter.BRASS/255.0);
	public static readonly Var INK=Col("185257",ArtMatter.PAINT/255.0);
	public static readonly Var RED=Col("c7422e",ArtMatter.PAINT/255.0);
	public static readonly Var RED2=Col("e76035",ArtMatter.TILES/255.0);
	public static readonly Var ROPE=Col("805237",ArtMatter.ROPE/255.0);
	public static readonly Var WINDOW=Col("ffc059");
	public static readonly Var CANOPY=A(Col("a63c2b",ArtMatter.LINEN/255.0),Col("2f7470",ArtMatter.LINEN/255.0),Col("34588a",ArtMatter.LINEN/255.0),Col("7d4a5c",ArtMatter.LINEN/255.0));
	// Lime washes, burnt clay and paints of the towns.
	public static readonly Var WALLS=A(Col("e2c08f"),Col("ddd2ba"),Col("c98f6e"),Col("a9b8a4"),Col("d9bc82"),Col("9fb0b4"),Col("cfa58f"));
	public static readonly Var ROOFS=A(Col("a8573a"),Col("b0664a"),Col("75685c"),Col("8c5a40"),Col("964a35"));
	public static readonly Var TRIMS=A(Col("7c3326"),Col("2f5f5c"),Col("34506f"),Col("5b4038"));
	public Var m;
	public Var glow;
	public Var flags;
	public Var detail=0;
	public Var lamps=A();
	public Var occlude=A();
	// Blender models of this island: [name, place] or [name, place, wall, roof, trim]. Rendered by WorldStream.cs.
	public Var props=A();
	public Var a=D();

	public ArtHarbor()
	{
		m=(Var)ArtForge.New();
		glow=(Var)ArtForge.New();
		flags=(Var)ArtForge.New();
	}
	public static ArtHarbor New()=>new ArtHarbor();

	public Var make(Var isle,Var lod)
	{
		lod=toint(lod);
		a=isle;
		detail=lod;
		if(a.kind==0){
			_dock();
			_shipyard();
			_lighthouse();
			Var inn=SimChart.inn(a);
			Var lots=A();
			foreach(Var k in Iter(a["lots"]))lots.append(a.huts[k]);
			foreach(Var place in Iter(a.huts)){
				// Das Gasthaus (eigenes Modell, ArtInn.cs) steht anstelle dieses Hauses.
				if(detail<2&&!T(inn.is_empty())&&place==a.huts[inn.hut])continue;
				// Auf diesen Grundstücken baut der Spieler selbst (ArtSettlement).
				if(detail<2&&T(In(place,lots)))continue;
				Var tier=detail;
				if(place[2]>=13&&detail<2)detail+=1;
				_house(place[0]-a.p,(place[2]!=12?-place[1]:((Var)0.0)),place[2]);
				detail=tier;
			}
			if(lod<2){
				foreach(Var i in Iter(a.stalls.size()))_stall(i,a.stalls[i]-a.p);
				_bunting(Vec3(-7,_y(-7,a.r*0.68)+5.6,a.r*0.68),Vec3(7,_y(7,a.r*0.68)+5.6,a.r*0.68),14);
				if(lod==0){
					_market_lane();
					foreach(Var x in Iter(A(-7,7))){
						Var floor_=_y(x,a.r*0.68);
						m.cylinder(Vec3(x,floor_-0.66,a.r*0.68),6.31,0.102,WOOD,7);
						m.cylinder(Vec3(x,floor_+5.52,a.r*0.68),0.17,0.146,GOLD,7);
					}
				}
			}
		}
		else{
			if(!T(a.landmark))_ruins();
			_village();
		}
		if(T(a.has("camp"))&&lod<2)_camp();
		Var panes=glow.colors.size();
		((Var)ArtLandmarks.New(Me)).form();
		// Alpha 0,5 kennzeichnet Lava, Kristalle und Sterne. Sie leuchten in glow.shader auch am Tag.
		if(a.kind!=0){
			for(long _i2=L(panes),_i2e=L(glow.colors.size());_i2<_i2e;_i2++){
				Var i2=_i2;
				{Var t1_=glow.colors;t1_[i2]=Col(glow.colors[i2],0.5);}
			}
		}
		if(lod==0)_wreck();
		return A(m.arrays(),glow.arrays(),flags.arrays(),lamps,occlude,props);
	}

	// Place a Blender model relative to the current frame of the batch.
	public Var prop(Var key)=>prop(key,Z,((Var)0.0),((Var)1.0));
	public Var prop(Var key,Var p)=>prop(key,p,((Var)0.0),((Var)1.0));
	public Var prop(Var key,Var p,Var yaw)=>prop(key,p,yaw,((Var)1.0));
	public Var prop(Var key,Var p,Var yaw,Var s)
	{
		yaw=tofloat(yaw);s=tofloat(s);
		props.append(A(key,m.transform*Xform(Frame3(UP,yaw).scaled(Vector3.ONE*s),p)));
		return default;
	}

	public Var _y(Var x,Var z)
	{
		x=tofloat(x);z=tofloat(z);
		return tofloat(SimChart.land(a,a.p+Vec2(x,z)));
	}

	public Var _post(Var p,Var h)=>_post(p,h,((Var)false));
	public Var _post(Var p,Var h,Var light)
	{
		h=tofloat(h);light=tobool(light);
		m.tube(p-UP*(h+0.6),p+UP*0.56,0.168,0.151,WOOD,8);
		m.tube(p+UP*0.56,p+UP*0.594,0.142,0.14,PINE,8);
		if(detail==0){
			foreach(Var i in Iter(A(0.196,0.272,0.354)))m.tube(p+UP*i,p+UP*(i+0.063),0.178,0.178,Col("d6af75",ArtMatter.ROPE/255.0),8);
		}
		if(T(light))_lamp(p+UP*0.6,1.15);
		return default;
	}

	public Var _lamp(Var pos)=>_lamp(pos,((Var)1.0));
	public Var _lamp(Var pos,Var s)
	{
		s=tofloat(s);
		prop("Lantern",pos,0.0,s);
		lamps.append(m.transform*(pos+UP*0.32*s));
		return default;
	}

	public Var _dock()
	{
		Var start=a.r*0.71;
		Var end=a.r+15;
		Var y=SimBook.PIERY;
		Var len=end-start;
		Var center=Vec3(0,y,(start+end)*0.5);
		m.box(center-UP*0.29,Vec3(3.47,0.37,len),WOOD);
		foreach(Var side in Iter(A(-1,1)))m.box(center+Vec3(side*1.67,-0.26,0),Vec3(0.28,0.46,len+0.2),DARK);
		if(detail==0){
			Var boards=ceili(len/0.49);
			Var dy=len/boards;
			foreach(Var i in Iter(boards)){
				Var c=A(PINE,Col("bb7946",ArtMatter.BEAM/255.0),Col("ce8647",ArtMatter.BEAM/255.0),Col("b97542",ArtMatter.BEAM/255.0),Col("c28246",ArtMatter.BEAM/255.0))[i%5];
				Var p=Vec3(0,y-0.09,start+dy*(i+0.5));
				m.box(p,Vec3(3.78+0.08*sin(i*7.32),0.18,dy-0.019),c);
				foreach(Var side2 in Iter(A(-1,1))){
					if(i%2==0)m.cylinder(p+UP*0.09+RT*side2*1.46,0.012,0.041,DARK,5);
				}
			}
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				Var p2=Vec3(0,y+0.015,end-3.0-j*0.48);
				foreach(Var side3 in Iter(A(-1,1)))m.beam(p2-RT*side3*0.43,p2+BK*0.285,0.033,CREAM,0.077);
			}
		}
		else {m.box(center-UP*0.09,Vec3(3.81,0.17,len),PINE);}
		foreach(Var side4 in Iter(A(-1,1))){
			Var prev=Z;
			for(long _i2=0,_i2e=8;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var p3=Vec3(1.81*side4,y,start+len*(i2/7.0));
				_post(p3,maxf(0.45,y-_y(p3.x,p3.z)),detail<2&&In(i2,A(3,7)));
				if(In(i2,A(1,2,3,7))&&detail==0)m.rope(prev+UP*0.35,p3+UP*0.35,0.042,0.19,ROPE,6);
				prev=p3;
			}
			if(detail==0){
				foreach(Var i3 in Iter(A(0,2,4,6))){
					Var p4=Vec3(side4*1.92,y-0.42,start+len*i3/7.0);
					m.beam(p4-BK*1.57,p4+BK*0.09-UP*1.86,0.18,WOOD);
				}
			}
		}
		if(detail==0){
			prop("Barrel",Vec3(-1.27,y,end-1.09),0.85*9.0,0.85);
			prop("Crate",Vec3(1.29,y,start+9.2),0.0,0.81*1.06);
			prop("Crate",Vec3(1.28,y,start+10.14),0.0,0.66*1.06);
			prop("Barrel",Vec3(-1.24,y,start+9.2),0.85*9.0,0.85);
			prop("Coil",Vec3(-1.19,y,end-2.46));
			prop("Sacks",Vec3(1.05,y,end-7.4),1.9);
			Var s=Vec3(-1.71,y,start+7.0);
			m.tube(s,s+UP*3.86,0.105,0.081,WOOD,8);
			m.beam(s+UP*3.4,s+UP*3.4-RT*1.54,0.095,WOOD);
			m.box(s+UP*2.35-RT*0.78,Vec3(1.34,1.87,0.043),INK);
			foreach(Var side5 in Iter(A(-1,1)))m.star(s+UP*2.46-RT*0.78+BK*0.032*side5,RT*0.541,UP*0.686,8,GOLD);
			m.cylinder(s+UP*3.81,0.17,0.135,GOLD,8);
		}
		return default;
	}

	// Werftsteg nach Ostsüdost, links und rechts davon je ein Hellingbecken mit Pfählen und Schwimmbaum.
	public Var _shipyard()
	{
		Var axis=SimChart.yard_axis();
		Var d=Vec3(axis.x,0,axis.y);
		Var across=Vec3(axis.orthogonal().x,0,axis.orthogonal().y);
		Var rot=Vec3(0,atan2(d.x,d.z),0);
		Var y=SimBook.PIERY;
		Var start=a.r-3.0;
		Var end=a.r+SimChart.SLIP_FAR;
		Var len=end-start;
		Var half=SimChart.YARD_HALF;
		m.box(d*(start+end)*0.5+UP*(y-0.29),Vec3(half*2.0-0.1,0.37,len),WOOD,rot);
		foreach(Var s in Iter(A(-1,1)))m.box(d*(start+end)*0.5+across*s*(half-0.12)+UP*(y-0.26),Vec3(0.26,0.46,len+0.2),DARK,rot);
		if(detail==0){
			Var boards=ceili(len/0.52);
			Var dy=len/boards;
			foreach(Var i in Iter(boards)){
				Var c=A(PINE,Col("bb7946",ArtMatter.BEAM/255.0),Col("ce8647",ArtMatter.BEAM/255.0),Col("b97542",ArtMatter.BEAM/255.0))[i%4];
				m.box(d*(start+dy*(i+0.5))+UP*(y-0.09),Vec3(half*2.0+0.1+0.08*sin(i*5.1),0.18,dy-0.02),c,rot);
			}
		}
		else {m.box(d*(start+end)*0.5+UP*(y-0.09),Vec3(half*2.0+0.1,0.17,len),PINE,rot);}
		foreach(Var s2 in Iter(A(-1,1))){
			for(long _i2=0,_i2e=9;_i2<_i2e;_i2++){
				Var i2=_i2;
				Var p=d*(start+len*i2/8.0)+across*s2*(half+0.1)+UP*y;
				_post(p,maxf(0.45,y-_y(p.x,p.z)),detail<2&&In(i2,A(2,8)));
			}
		}
		// Hellingbecken: Pfähle an den Ecken und an der Außenkante, dazwischen ein Schwimmbaum.
		Var near=a.r+SimChart.SLIP_NEAR;
		Var far=end;
		Var wide=half+SimChart.SLIP_WIDE;
		foreach(Var s3 in Iter(A(-1,1))){
			Var corners=A(d*near+across*s3*(half+0.3),d*near+across*s3*wide,d*far+across*s3*wide);
			Var piles=A();
			for(long _k=0,_ke=2;_k<_ke;_k++){
				Var k=_k;
				Var from=corners[k];
				Var to=corners[k+1];
				Var steps=maxi(1,roundi(from.distance_to(to)/6.5));
				foreach(Var j in Iter(steps))piles.append(from.lerp(to,tofloat(j)/steps));
			}
			piles.append(corners[2]);
			piles.append(d*far+across*s3*(half+0.3));
			foreach(Var j2 in Iter(piles.size())){
				Var p2=piles[j2];
				Var top=1.05+0.25*tofloat(j2%2);
				m.tube(p2-UP*2.4,p2+UP*top,0.2,0.17,WOOD,(detail==0?((Var)7):((Var)5)));
				if(detail==0)m.tube(p2+UP*(top-0.05),p2+UP*(top+0.04),0.21,0.21,Col("d6af75",ArtMatter.ROPE/255.0),7);
				if(j2>0){
					Var q=piles[j2-1];
					m.tube(q+UP*0.08,p2+UP*0.08,0.17,0.17,A(OAK,WOOD)[j2%2],6);
					if(detail==0)m.rope(q+UP*(top-0.2),p2+UP*(top-0.2),0.03,0.28,ROPE,5);
				}
			}
		}
		if(detail<2){
			// Kran am Kopf des Stegs.
			Var @base=d*(end-2.2)+UP*y;
			m.box(@base+UP*0.2,Vec3(2.4,0.4,2.4),DARK,rot);
			m.tube(@base+UP*0.4,@base+UP*8.2,0.26,0.2,WOOD,8);
			Var tip=@base+UP*7.4+across*9.0-d*6.0;
			m.beam(@base+UP*2.0,tip,0.24,OAK);
			m.beam(@base+UP*8.0,tip,0.08,ROPE);
			m.rope(tip,tip-UP*4.6,0.035,0.0,ROPE,2);
			m.box(tip-UP*4.8,Vec3(0.9,0.36,0.9),IRON,rot);
			foreach(Var s4 in Iter(A(-1,1)))m.beam(@base+UP*0.4+across*s4*1.05,@base+UP*4.4,0.13,WOOD);
			_lamp(@base+UP*8.2,1.1);
			// Holzlager und Werkzeug an der Wurzel des Stegs.
			Var store=d*(start+4.0)+UP*y;
			for(long _row=0,_rowe=3;_row<_rowe;_row++){
				Var row=_row;
				foreach(Var j3 in Iter(4-row)){
					Var p3=store+across*(-1.0+0.62*j3+0.31*row)*0.85+UP*(0.16+row*0.27);
					m.tube(p3-d*1.5,p3+d*1.5,0.14,0.14,A(OAK,WOOD,PINE)[(j3+row)%3],7);
				}
			}
			prop("Crate",store+d*3.2+across*0.7,0.0,0.8*1.06);
			prop("Barrel",store+d*3.3-across*0.75,0.8*9.0,0.8);
			Var sign_=d*(start+1.0)-across*(half+0.4)+UP*y;
			m.tube(sign_,sign_+UP*3.2,0.1,0.08,WOOD,8);
			m.box(sign_+UP*2.5+across*0.0-across*0.05,Vec3(1.3,0.9,0.05),INK,rot+Vec3(0,PI*0.5,0));
			m.star(sign_+UP*2.5-across*0.09,d*0.36,UP*0.36,6,GOLD);
		}
		return default;
	}

	public Var _lighthouse()
	{
		Var pos=a.beacon-a.p;
		Var p=Vec3(pos.x,SimChart.land(a,a.beacon),pos.y);
		prop("Lighthouse",p,PI*0.25);
		Var top=p+UP*19.53;
		flags.tri(top,top-UP*1.08,top+RT*3.4-UP*0.36,RED);
		lamps.append(p+UP*14.15);
		occlude.append(A(p+UP*5.4,Vec3(2.46,10.45,2.46)));
		return default;
	}

	public Var _house(Var pos,Var yaw,Var i)
	{
		yaw=tofloat(yaw);i=toint(i);
		Var p=Vec3(pos.x,_y(pos.x,pos.y),pos.y);
		Var height=SimChart.house_height(i);
		Var turn=Frame3(UP,yaw);
		props.append(A(((Var)("House%d"))%(i%12),Xform(turn,p),WALLS[(i+a.id*3)%7],ROOFS[(i+a.region_+a.faction)%5],TRIMS[(a.id+i)%4]));
		if(detail==0)lamps.append(p+turn*Vec3(0.86,2.0,2.35));
		occlude.append(A(p+UP*height*0.47,Vec3(2.76,height*0.99,2.62)));
		return default;
	}

	public Var _stall(Var i,Var pos)
	{
		i=toint(i);
		Var side=signf(pos.x);
		Var p=Vec3(pos.x+side,_y(pos.x,pos.y),pos.y);
		prop(((Var)("Stall%d"))%i,p,-PI*0.5*side);
		lamps.append(p+UP*2.6);
		return default;
	}

	public Var _bunting(Var from,Var to,Var count)
	{
		count=toint(count);
		Var prev=from;
		for(long _i=1,_ie=L(count+1);_i<_ie;_i++){
			Var i=_i;
			Var t=tofloat(i)/count;
			Var next=from.lerp(to,t)-UP*(t*(1-t)*(count==11?((Var)2.06):((Var)3.2)));
			m.tube(prev,next,0.026,0.026,ROPE,4,false);
			flags.tri(prev.lerp(next,0.107),prev.lerp(next,0.88),prev.lerp(next,0.49)-UP*(count==11?((Var)0.51):((Var)0.72)),(T(i%3)?CANOPY[i%4]:CREAM));
			prev=next;
		}
		return default;
	}

	// Dorf auf einer Insel ohne Hafen: Häuser, Feuerstelle mit Bänken, Brunnen, Fischgestell, Beet und Boot.
	public Var _village()
	{
		foreach(Var home in Iter(a.homes))_house(home[0]-a.p,-home[1],home[2]);
		if(detail>1)return default;
		Var q=a.plaza-a.p;
		Var c=Vec3(q.x,a.level_,q.y);
		for(long _i=0,_ie=11;_i<_ie;_i++){
			Var i=_i;
			Var spin=TAU*i/11.0;
			m.ball(c+Vec3(cos(spin)*0.72,0.07,sin(spin)*0.72),Vec3(0.19,0.15,0.17),Col("6f675d",ArtMatter.ROCK/255.0),6,3);
		}
		for(long _i2=0,_i2e=5;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var spin2=TAU*i2/5.0;
			m.tube(c+Vec3(cos(spin2)*0.5,0.06,sin(spin2)*0.5),c+Vec3(-cos(spin2)*0.07,0.6,-sin(spin2)*0.07),0.075,0.06,DARK,6);
		}
		// Alpha 0,5 leuchtet auch am Tag (glow.shader).
		for(long _i3=0,_i3e=5;_i3<_i3e;_i3++){
			Var i3=_i3;
			Var spin3=TAU*i3/5.0+0.4;
			Var foot=c+Vec3(cos(spin3)*0.2,0.1,sin(spin3)*0.2);
			glow.tube(foot,foot+Vec3(-cos(spin3)*0.09,0.62+0.17*(i3%3),-sin(spin3)*0.09),0.17,0.0,A(Col("ff7a24",0.5),Col("ffb23c",0.5),Col("ff5a1f",0.5))[i3%3],5);
		}
		if(detail==0){
			for(long _i4=0,_i4e=4;_i4<_i4e;_i4++){
				Var i4=_i4;
				Var spin4=TAU*i4/4.0+PI*0.25;
				Var seat=c+Vec3(cos(spin4)*2.45,0.0,sin(spin4)*2.45);
				Var along=Vec3(-sin(spin4),0,cos(spin4));
				m.tube(seat-along*0.95+UP*0.2,seat+along*0.95+UP*0.2,0.23,0.21,Col("7b5236",ArtMatter.BARK/255.0),8);
			}
		}
		foreach(Var item in Iter(a.wares)){
			Var off=item[1]-a.p;
			Var p=Vec3(off.x,_y(off.x,off.y),off.y);
			{
				Var t2_=item[0];
				if(t2_=="Rack")_fish_rack(p,item[2]);
				else if(t2_=="Garden"){
					if(detail==0)_garden(p,item[2]);
				}
				else{
					if(detail==0||In(item[0],A("Well","Rowboat")))prop(item[0],p,item[2],item[3]);
				}
			}
		}
		return default;
	}

	public Var _fish_rack(Var p,Var yaw)
	{
		yaw=tofloat(yaw);
		m.push(p,UP*yaw);
		foreach(Var side in Iter(A(-1,1))){
			m.beam(Vec3(side*1.15,-0.3,-0.4),Vec3(side*1.15,1.75,0.0),0.09,WOOD);
			m.beam(Vec3(side*1.15,-0.3,0.4),Vec3(side*1.15,1.75,0.0),0.09,WOOD);
		}
		for(long _row=0,_rowe=2;_row<_rowe;_row++){
			Var row=_row;
			Var y=1.68-row*0.62;
			m.beam(Vec3(-1.32,y,0),Vec3(1.32,y,0),0.07,OAK);
			if(detail==0){
				for(long _i=0,_ie=7;_i<_ie;_i++){
					Var i=_i;
					Var x=-0.96+i*0.32;
					m.ball(Vec3(x,y-0.27,0),Vec3(0.055,0.2,0.1),Col("9fb4b6",ArtMatter.PAINT/255.0),6,4);
					m.tri(Vec3(x,y-0.42,0),Vec3(x-0.02,y-0.56,-0.09),Vec3(x+0.02,y-0.56,0.09),Col("7d969b",ArtMatter.PAINT/255.0),RT);
				}
			}
		}
		m.pop();
		return default;
	}

	public Var _garden(Var p,Var yaw)
	{
		yaw=tofloat(yaw);
		m.push(p,UP*yaw);
		m.box(UP*0.03,Vec3(2.9,0.18,2.1),Col("5a3d2b",ArtMatter.MOSS/255.0));
		foreach(Var side in Iter(A(-1,1))){
			m.beam(Vec3(-1.5,0.1,side*1.08),Vec3(1.5,0.1,side*1.08),0.12,WOOD);
			m.beam(Vec3(side*1.48,0.1,-1.08),Vec3(side*1.48,0.1,1.08),0.12,WOOD);
		}
		for(long _i=0,_ie=15;_i<_ie;_i++){
			Var i=_i;
			Var at=Vec3(-1.16+(i%5)*0.58,0.2,-0.66+toint(i/5)*0.66);
			m.ball(at,Vec3(0.17,0.15,0.17),A(Col("5f8f3c",ArtMatter.MOSS/255.0),Col("7fa348",ArtMatter.MOSS/255.0),Col("4c7c40",ArtMatter.MOSS/255.0))[i%3],7,4);
			if(i%2==0)m.ball(at+Vec3(0.05,0.13,0.04),Vector3.ONE*0.06,A(RED,GOLD)[toint(i/2)%2],5,3);
		}
		m.pop();
		return default;
	}

	public Var _camp()
	{
		Var offset=a.camp-a.p;
		Var center=SimBook.vec(offset,_y(offset.x,offset.y));
		Var top=center+UP*3.03-BK*1.27;
		foreach(Var side in Iter(A(-1,1))){
			Var pin=top+RT*side*1.67;
			m.tube(pin-UP*4.38,pin+UP*0.25,0.105,0.079,DARK,8);
			m.cylinder(pin-UP*0.3,0.19,0.117,ROPE,8);
			m.cylinder(pin,0.089,0.111,GOLD,8);
			Var store=offset+Vec2(1.11*side,-0.92);
			Var floor_pos=SimBook.vec(store,_y(store.x,store.y));
			if(side<0)prop("Barrel",floor_pos,1.08*9.0,1.08);
			else{
				prop("Crate",floor_pos,0.0,0.87*1.06);
				prop("Crate",floor_pos+UP*0.85,0.0,0.57*1.06);
			}
			Var peak=top+RT*side*1.77+UP*0.18;
			Var edge=peak-UP*0.82-BK*1.44;
			Var end=top+RT*side*1.77+BK*1.37-UP*0.1;
			m.beam(peak,edge,0.063,WOOD);
			m.beam(peak,end,0.063,WOOD);
		}
		m.beam(top-RT*1.84,top+RT*1.84,0.12,OAK);
		for(long _i=0,_ie=12;_i<_ie;_i++){
			Var i=_i;
			Var mid=top+RT*(-1.78+i*0.297)+UP*0.18;
			Var front=mid+BK*1.37-UP*0.28;
			Var back=mid-BK*1.44-UP*0.82;
			Var width=RT*0.299;
			Var cloth=(T(i%2)?Col("97392c",ArtMatter.CANVAS/255.0):ROOF);
			m.quad(mid,mid+width,front+width,front,cloth,UP);
			m.quad(back,back+width,mid+width,mid,cloth,UP);
			m.tri(front,front+width,front+width*0.5-UP*0.17,cloth,BK);
		}
		Var mast=top+RT*1.67;
		m.cylinder(mast,2.4,0.064,DARK,8);
		flags.tri(mast+UP*2.35,mast+UP*1.46,mast+UP*2.12+RT*1.89,RED,BK);
		flags.star(mast+UP*1.97+RT*0.45+BK*0.015,RT*0.236,UP*0.24,4,CREAM,0.34);
		if(detail==0){
			_lamp(top-RT*1.68+BK*0.15-UP*0.93,0.93);
			m.beam(top-RT*1.68-UP*0.95,top-RT*1.68-UP*0.93+BK*0.35,0.082,IRON);
		}
		return default;
	}

	public Var _ruins()
	{
		Var stone=Col("928975",ArtMatter.ASHLAR/255.0);
		Var @base=Col("675f53",ArtMatter.MASONRY/255.0);
		if(In(a.kind,A(1,3,5))){
			Var old=Z;
			for(long _i=0,_ie=7;_i<_ie;_i++){
				Var i=_i;
				Var pos=Vector2.UP.rotated(TAU*i/8.0)*a.r*0.28;
				Var y=_y(pos.x,pos.y);
				Var p=Vec3(pos.x,y,pos.y);
				Var h=2.1+((i*3+a.id)%5)*1.13;
				m.cylinder(p-UP*1.34,1.78,1.37,@base,6,1.21);
				m.cylinder(p+UP*0.44,h,0.94,stone,8,0.711);
				m.cylinder(p+UP*(h+0.4),0.4,0.94,Col("b4a891",ArtMatter.ASHLAR/255.0),8,1.1);
				if(i%2==1)m.beam(old,p+UP*(h+0.91),0.91,stone,1.37);
				old=p+UP*(h+0.91);
				if(detail<2){
					m.cylinder(p+UP*0.94,0.21,0.982,Col("4e8850",ArtMatter.MOSS/255.0),8);
					m.cylinder(p+UP*h,0.17,0.88,GOLD,8);
				}
				occlude.append(A(p+UP*(h*0.5),Vec3(0.87,h,0.87)));
			}
			if(a.kind==3){
				Var h2=_y(0,0);
				glow.cylinder(UP*(h2+0.46),0.47,a.r*0.107,Col("ff682e",0.5),14);
				lamps.append(UP*(h2+2.3));
			}
			else{
				Var h3=_y(0,0);
				for(long _i2=0,_i2e=4;_i2<_i2e;_i2++){
					Var i2=_i2;
					m.box(UP*(h3+i2*0.498-0.47),Vec3(6-i2,0.58,6-i2),stone);
				}
				Var center=UP*(h3+2.86);
				m.tube(center-UP*1.69,center,0.18,0.94,INK,5);
				m.tube(center,center+UP*1.84,0.94,0.0,Col("43ccab",ArtMatter.PLAIN/255.0),5);
			}
		}
		else if(a.kind==4){
			Var p2=a.cache-a.p;
			foreach(Var k in Iter(A(-1,1))){
				Var q=Vec3(p2.x+k*2.1,0,p2.y+1.35);
				q.y=_y(q.x,q.z);
				m.tube(q-UP*1.66,q+UP*2.75,0.55,0.43,stone,6);
				m.tube(q+UP*2.68,q+UP*2.91,0.59,0.59,@base,6);
				m.tube(q+UP*2.91,q+UP*3.12,0.42,0.29,GOLD,6);
				if(detail==0)_lamp(q+UP*3.12,1.3);
			}
		}
		return default;
	}

	public Var _wreck()
	{
		Var off=a.wreck-a.p;
		Var loc=Vec3(off.x,_y(off.x,off.y)+0.27,off.y);
		m.push(loc,Vec3(0.15,0.5,0.26));
		m.box(Z,Vec3(3.11,0.274,7.44),WOOD);
		foreach(Var side in Iter(A(-1,1))){
			for(long _i=0,_ie=8;_i<_ie;_i++){
				Var i=_i;
				Var p=Vec3(1.45*side,-0.14,i-3.5);
				Var to=p+Vec3(0.5*side,1.12+0.45*sin(i*7),0.04);
				m.beam(p,to,0.14,DARK);
			}
			m.box(Vec3(side*1.59,0.36,0.28),Vec3(0.24,0.76,6.41),WOOD);
		}
		m.tube(Vec3(0,0,1.62),Vec3(0.61,7.0,2.21),0.18,0.11,WOOD,7);
		m.beam(Vec3(-0.75,5.25,2.04),Vec3(2.03,5.11,2.12),0.125,WOOD);
		prop("Coffer",UP*0.156,0.0,1.3);
		m.pop();
		return default;
	}

	public Var _market_lane()
	{
		Var z=a.r*0.47;
		foreach(Var side in Iter(A(-1,1))){
			for(long _j=0,_je=3;_j<_je;_j++){
				Var j=_j;
				Var q=Vec3(side*3.86,0,z-6.2*j);
				q.y=_y(q.x,q.z);
				prop("LampPost",q,(side>0?PI:((Var)0.0)));
				lamps.append(q+UP*2.75-RT*0.63*side);
			}
			Var shop=Vec3(side*5.55,0,z-4.3);
			shop.y=_y(shop.x,shop.z);
			prop("Crate",shop,0.0,0.77*1.06);
			prop("Barrel",shop+BK*0.88,0.87*9.0,0.87);
			prop("Sacks",shop-BK*1.05,side*1.1);
		}
		for(long _j2=0,_j2e=2;_j2<_j2e;_j2++){
			Var j2=_j2;
			Var dep=z-j2*12.4;
			Var left=Vec3(-3.85,_y(-3.85,dep)+5.07,dep);
			Var right=Vec3(3.85,_y(3.85,dep)+5.07,dep);
			_bunting(left,right,11);
		}
		return default;
	}
}
}
