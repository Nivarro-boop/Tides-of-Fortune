#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Stoff und Haar der Figuren: Mantelschöße, Schärpenenden, Haarsträhnen, Bart und Feder. Alles entsteht in der Ruhelage der Figur. Die Gewichte auf die Schwungknochen (Sailor.LABELS ab 16)</summary>
public sealed class ArtTailor : RefCounted
{
	// ergeben sich aus der Lage der Punkte, damit Besatz und Knöpfe dem Stoff folgen.
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var GOLD=Col("f8ba46");
	public static readonly Var BRASS=Col("ed9e39");
	public const double COAT_LENGTH=0.56;
	public const double COAT_TOP=0.085;
	public static readonly Var CENTER=Vec3(0,0.285,0.022);
	public static readonly Var DOME=Vec3(0.292,0.262,0.262);

	public ArtTailor()
	{
	}
	public static ArtTailor New()=>new ArtTailor();

	public static Var _corner(Var m,Var a,Var b,Var c,Var na,Var nb,Var nc,Var col,Var ua,Var ub,Var uc)
	{
		m._vertex(a,na,col,ua);
		if((((c-a)).cross(b-a)).dot(na+nb+nc)<0.0){
			m._vertex(c,nc,col,uc);
			m._vertex(b,nb,col,ub);
		}
		else{
			m._vertex(b,nb,col,ub);
			m._vertex(c,nc,col,uc);
		}
		return default;
	}

	// Glatte Fläche aus einem Punktgitter (Zeilen nach unten). lining: Farbe der Innenseite.
	public static Var sheet(Var m,Var grid,Var col,Var lining,Var thick,Var outward)
	{
		thick=tofloat(thick);
		Var rows=grid.size();
		Var cols=grid[0].size();
		Var dirs=A();
		foreach(Var r in Iter(rows)){
			Var line=A();
			foreach(Var c in Iter(cols)){
				Var du=grid[r][mini(c+1,cols-1)]-grid[r][maxi(c-1,0)];
				Var dv=grid[mini(r+1,rows-1)][c]-grid[maxi(r-1,0)][c];
				Var n=du.cross(dv).normalized();
				Var away=Vec3(grid[r][c].x-outward.x,0.0,grid[r][c].z-outward.z);
				line.append((n.dot(away)>=0.0?n:-n));
			}
			dirs.append(line);
		}
		foreach(Var side in Iter((thick>0.0?A(1,-1):A(1)))){
			Var paint=(side==1?col:lining);
			foreach(Var r2 in Iter(rows-1)){
				foreach(Var c2 in Iter(cols-1)){
					Var p=A();
					Var n2=A();
					Var uv=A();
					foreach(Var q in Iter(A(A(r2,c2),A(r2,c2+1),A(r2+1,c2+1),A(r2+1,c2)))){
						Var at=grid[q[0]][q[1]];
						Var dir=dirs[q[0]][q[1]];
						p.append((side==1?at:at-dir*thick));
						n2.append(dir*side);
						uv.append(Vec2(q[1]*0.055,q[0]*0.08));
					}
					_corner(m,p[0],p[1],p[2],n2[0],n2[1],n2[2],paint,uv[0],uv[1],uv[2]);
					_corner(m,p[0],p[2],p[3],n2[0],n2[2],n2[3],paint,uv[0],uv[2],uv[3]);
				}
			}
		}
		return default;
	}

	public static Var piping(Var m,Var points,Var radius,Var col)=>piping(m,points,radius,col,((Var)5));
	public static Var piping(Var m,Var points,Var radius,Var col,Var sides)
	{
		radius=tofloat(radius);sides=toint(sides);
		for(long _i=1,_ie=L(points.size());_i<_ie;_i++){
			Var i=_i;
			m.tube(points[i-1],points[i],radius,radius,col,sides,i==1||i==points.size()-1);
		}
		return default;
	}

	public static Var _curve(Var points,Var t)
	{
		t=tofloat(t);
		Var f=clampf(t,0.0,1.0)*(points.size()-1);
		Var i=mini(toint(f),points.size()-2);
		return points[i].cubic_interpolate(points[i+1],points[maxi(i-1,0)],points[mini(i+2,points.size()-1)],f-i);
	}

	// Haarsträhne: abgeflachter Schlauch entlang einer Kurve, vorn voll, zur Spitze schmal.
	public static Var @lock(Var m,Var points,Var width,Var flat,Var col,Var away)=>@lock(m,points,width,flat,col,away,((Var)7),((Var)6),((Var)0.1));
	public static Var @lock(Var m,Var points,Var width,Var flat,Var col,Var away,Var steps)=>@lock(m,points,width,flat,col,away,steps,((Var)6),((Var)0.1));
	public static Var @lock(Var m,Var points,Var width,Var flat,Var col,Var away,Var steps,Var sides)=>@lock(m,points,width,flat,col,away,steps,sides,((Var)0.1));
	public static Var @lock(Var m,Var points,Var width,Var flat,Var col,Var away,Var steps,Var sides,Var tip)
	{
		width=tofloat(width);flat=tofloat(flat);steps=toint(steps);sides=toint(sides);tip=tofloat(tip);
		Var last=A();
		Var before=A();
		Var run=0.0;
		Var spot=points[0];
		for(long _i=0,_ie=L(steps+1);_i<_ie;_i++){
			Var i=_i;
			Var t=tofloat(i)/steps;
			Var p=_curve(points,t);
			Var along=((_curve(points,minf(t+0.05,1.0))-_curve(points,maxf(t-0.05,0.0)))).normalized();
			Var @out=Vec3(p.x-away.x,(p.y-away.y)*0.35,p.z-away.z);
			@out=((@out-along*@out.dot(along))).normalized();
			Var across=along.cross(@out).normalized();
			Var girth=width*(0.72+0.42*sin(PI*minf(t*1.35,1.0)))*lerpf(1.0,tip,smoothstep(0.52,1.0,t));
			run+=p.distance_to(spot);
			spot=p;
			Var row=A();
			Var dirs=A();
			for(long _k=0,_ke=L(sides+1);_k<_ke;_k++){
				Var k=_k;
				Var a=TAU*k/sides;
				row.append(p+across*cos(a)*girth+@out*sin(a)*girth*flat);
				dirs.append(((across*cos(a)*flat+@out*sin(a))).normalized());
			}
			if(i>0){
				Var shade=col.darkened(0.16*(1.0-t)*(1.0-t));
				foreach(Var k2 in Iter(sides)){
					Var u0=tofloat(k2)/sides;
					Var u1=tofloat(k2+1)/sides;
					_corner(m,last[k2],last[k2+1],row[k2+1],before[k2],before[k2+1],dirs[k2+1],shade,Vec2(u0,run-0.1),Vec2(u1,run-0.1),Vec2(u1,run));
					_corner(m,last[k2],row[k2+1],row[k2],before[k2],dirs[k2+1],dirs[k2],shade,Vec2(u0,run-0.1),Vec2(u1,run),Vec2(u0,run));
				}
			}
			last=row;
			before=dirs;
		}
		return default;
	}

	// Punkt auf dem Mantelschoß: a = Winkel von vorn (rad), t = 0 Gürtel … 1 Saum.
	public static Var _skirt(Var hip,Var side,Var a,Var t,Var length,Var flare)
	{
		side=toint(side);a=tofloat(a);t=tofloat(t);length=tofloat(length);flare=tofloat(flare);
		Var cut=lerpf(0.80,1.0,smoothstep(0.85,1.75,a));
		Var pleat=0.020*t*cos(a*9.0);
		Var rx=lerpf(0.322,0.322+0.125*flare,pow(t,0.85))+pleat;
		Var rz=lerpf(0.232,0.232+0.175*flare,pow(t,0.9))+pleat;
		return hip+Vec3(side*sin(a)*rx,COAT_TOP-t*length*cut,-cos(a)*rz);
	}

	public static Var coat(Var m,Var hip,Var outfit,Var cloth,Var lining,Var low)
	{
		outfit=toint(outfit);low=tobool(low);
		if(outfit==1)return default;
		Var @long=In(outfit,A(0,3));
		Var length=(T(@long)?((Var)COAT_LENGTH):((Var)0.17));
		Var flare=(T(@long)?((Var)1.0):((Var)0.42));
		Var rows=(!T(low)?(T(@long)?((Var)7):((Var)2)):(T(@long)?((Var)3):((Var)1)));
		Var cols=(!T(low)?((Var)11):((Var)5));
		Var start=(T(@long)?((Var)0.88):((Var)0.62));
		foreach(Var side in Iter(A(-1,1))){
			Var grid=A();
			for(long _r=0,_re=L(rows+1);_r<_re;_r++){
				Var r=_r;
				Var line=A();
				for(long _c=0,_ce=L(cols+1);_c<_ce;_c++){
					Var c=_c;
					Var a=lerpf(start,PI+(side==1?((Var)0.05):((Var)(-0.012))),tofloat(c)/cols);
					line.append(_skirt(hip,side,a,tofloat(r)/rows,length*(side==1?((Var)1.0):((Var)0.99)),flare));
				}
				grid.append(line);
			}
			sheet(m,grid,cloth,lining,(T(low)?((Var)0.0):((Var)0.014)),hip);
			if(T(low))continue;
			Var trim=(T(@long)?GOLD:cloth.darkened(0.3));
			Var edge=A();
			for(long _r2=0,_r2e=L(rows+1);_r2<_r2e;_r2++){
				Var r2=_r2;
				edge.append(grid[r2][0]);
			}
			piping(m,edge,(T(@long)?((Var)0.012):((Var)0.008)),trim);
			piping(m,grid[rows],(T(@long)?((Var)0.012):((Var)0.008)),trim);
			if(!T(@long))continue;
			Var vent=A();
			for(long _r3=2,_r3e=L(rows+1);_r3<_r3e;_r3++){
				Var r3=_r3;
				vent.append(grid[r3][cols]);
			}
			piping(m,vent,0.009,trim);
			// Taschenklappe mit Knöpfen auf der Hüfte, zwei Knöpfe über dem Rückenschlitz.
			Var flap=A();
			for(long _r4=0,_r4e=3;_r4<_r4e;_r4++){
				Var r4=_r4;
				Var line2=A();
				for(long _c2=0,_c2e=5;_c2<_c2e;_c2++){
					Var c2=_c2;
					line2.append(_skirt(hip,side,1.32+c2*0.13,0.20+r4*0.075,length,flare)*1.0+Vec3(side*0.016,0.0,0.004));
				}
				flap.append(line2);
			}
			sheet(m,flap,cloth.darkened(0.12),lining,0.0,hip);
			piping(m,flap[2],0.008,GOLD,4);
			foreach(Var c3 in Iter(A(0,2,4)))m.ball(flap[2][c3]+Vec3(side*0.008,0.022,0.0),Vector3.ONE*0.017,GOLD,6,3);
			m.ball(_skirt(hip,side,PI-0.27,0.06,length,flare)+Vec3(0,0,0.014),Vec3(0.024,0.024,0.014),GOLD,7,3);
		}
		return default;
	}

	// Gewicht am Mantel: [Knochen, zweiter Knochen, Anteil des zweiten].
	public static Var coat_weight(Var p,Var hip,Var right)
	{
		right=toint(right);
		Var t=(hip.y+COAT_TOP-p.y)/COAT_LENGTH;
		Var bone=(p.x<hip.x?right:right+2);
		if(t<0.34)return A(0,bone,smoothstep(0.02,0.30,t));
		return A(bone,bone+1,smoothstep(0.36,0.80,t));
	}

	public static Var sash(Var m,Var knot,Var accent,Var low)
	{
		low=tobool(low);
		foreach(Var s in Iter((!T(low)?A(-1,1):A(1)))){
			Var grid=A();
			Var rows=(!T(low)?((Var)6):((Var)2));
			for(long _r=0,_re=L(rows+1);_r<_re;_r++){
				Var r=_r;
				Var t=tofloat(r)/rows;
				Var mid=knot+Vec3(-0.045-0.055*t-0.018*sin(t*5.0+s),-0.40*t*(s==1?((Var)1.0):((Var)0.82)),s*(0.02+0.055*t)+0.02*sin(t*4.0));
				Var half=lerpf(0.030,0.062,t);
				Var line=A();
				for(long _c=0,_ce=4;_c<_ce;_c++){
					Var c=_c;
					Var x=c/3.0*2.0-1.0;
					line.append(mid+Vec3(-0.012*cos(x*4.0+t*3.0),(r<rows?((Var)0.0):-0.05*absf(x)),x*half));
				}
				grid.append(line);
			}
			sheet(m,grid,accent.darkened((s==1?((Var)0.05):((Var)0.14))),accent.darkened(0.2),(T(low)?((Var)0.0):((Var)0.008)),knot+RT*0.6);
			if(!T(low)){
				piping(m,grid[rows],0.009,GOLD,4);
				for(long _c2=0,_c2e=4;_c2<_c2e;_c2++){
					Var c2=_c2;
					m.tube(grid[rows][c2],grid[rows][c2]-UP*0.045,0.008,0.013,GOLD,4);
				}
			}
		}
		return default;
	}

	// Punkt auf dem Haaransatz: a = Winkel von vorn (rad, + nach +x), e = Winkel vom Scheitel nach unten.
	public static Var _dome(Var a,Var e)=>_dome(a,e,((Var)1.0));
	public static Var _dome(Var a,Var e,Var lift)
	{
		a=tofloat(a);e=tofloat(e);lift=tofloat(lift);
		return CENTER+Vec3(sin(a)*sin(e),cos(e),-cos(a)*sin(e))*DOME*lift;
	}

	public static Var _tone(Var col,Var i)
	{
		i=toint(i);
		Var k=fposmod(i*0.618,1.0);
		return (k>0.5?col.lightened(0.10*(k-0.5)*2.0):col.darkened(0.16*(0.5-k)*2.0));
	}

	// Frisuren in Kopfmaßen: 0 kurz, 1 Zopf, 2 lang. bare = kein Hut, dann auch der Oberkopf.
	public static Var hair(Var m,Var style,Var col,Var accent,Var bare)
	{
		style=toint(style);bare=tobool(bare);
		Var i=0;
		if(T(bare)){
			// Oberkopf: vom Seitenscheitel nach hinten gekämmt, vorn eine Tolle.
			for(long _k=0,_ke=9;_k<_ke;_k++){
				Var k=_k;
				Var x=(k-4)/4.0;
				Var a=x*0.95;
				Var root=_dome(a*0.75,1.02-0.10*absf(x),1.02);
				Var rise=0.075*(1.0-0.55*absf(x));
				Var top=_dome(a*0.72+0.10,0.52,1.12)+UP*rise*0.7;
				Var back=_dome(PI-x*0.62,0.62,1.10);
				Var end=_dome(PI-x*0.72,1.28,1.08);
				@lock(m,A(root,root+Vec3(x*0.012,rise,-0.022),top,_dome(PI-x*1.2,0.12,1.13),back,end),0.066,0.62,_tone(col,i),CENTER,9);
				i+=1;
			}
			foreach(Var side in Iter(A(-1,1))){
				for(long _k2=0,_k2e=4;_k2<_k2e;_k2++){
					Var k2=_k2;
					Var a2=side*(1.05+0.27*k2);
					@lock(m,A(_dome(a2*0.92,0.80,1.07),_dome(a2+side*0.18,1.12,1.10),_dome(a2+side*0.36,1.42,1.07),_dome(a2+side*0.48,1.72,1.02)),0.058,0.6,_tone(col,i),CENTER,6);
					i+=1;
				}
			}
		}
		// Nacken und Seiten unter dem Hutrand.
		Var ring=(style==2?((Var)11):((Var)9));
		for(long _k3=0,_k3e=L(ring);_k3<_k3e;_k3++){
			Var k3=_k3;
			Var a3=lerpf(1.34,TAU-1.34,tofloat(k3)/(ring-1));
			Var root2=_dome(a3,1.18,1.04);
			Var side2=sin(a3);
			if(style==2){
				Var wave=0.024*(T(k3%2)?((Var)1):((Var)(-1)));
				Var drop=0.36+0.13*(1.0-absf(side2))+0.025*sin(k3*2.4);
				Var hang=_dome(a3,1.66,1.13);
				@lock(m,A(root2,hang,hang+Vec3(side2*0.016+wave,-drop*0.36,0.016-0.030*cos(a3)),hang+Vec3(side2*0.004-wave,-drop*0.72,0.040),hang+Vec3(-side2*0.035+wave*0.6,-drop,0.026)),0.074,0.55,_tone(col,i),CENTER-UP*0.12,10);
			}
			else if(style==1){
				Var knot=Vec3(0,0.150,0.292);
				@lock(m,A(root2,_dome(a3,1.52,1.07),knot+Vec3(side2*0.055,0.012,-0.030),knot),0.058,0.55,_tone(col,i),CENTER,6,6,0.5);
			}
			else{
				Var hang2=_dome(a3,1.64,1.06);
				@lock(m,A(root2,hang2,hang2+Vec3(side2*0.004,-0.075-0.02*(k3%2),0.010-0.008*cos(a3))),0.062,0.5,_tone(col,i),CENTER,6);
			}
			i+=1;
		}
		if(style==2){
			// Zweite Lage füllt die Lücken, zwei Strähnen fallen vor die Schultern.
			for(long _k4=0,_k4e=8;_k4<_k4e;_k4++){
				Var k4=_k4;
				Var a4=lerpf(1.75,TAU-1.75,(k4+0.5)/8.0);
				Var hang3=_dome(a4,1.6,1.20);
				@lock(m,A(_dome(a4,1.12,1.09),hang3,hang3+Vec3(0.02*sin(k4*2.1),-0.17,0.035),hang3+Vec3(-sin(a4)*0.02,-0.34-0.05*(k4%3),0.015)),0.060,0.6,_tone(col,i),CENTER-UP*0.12,9);
				i+=1;
			}
			foreach(Var side3 in Iter(A(-1,1))){
				Var hang4=_dome(side3*1.22,1.50,1.06);
				@lock(m,A(_dome(side3*1.12,1.0,1.05),hang4,hang4+Vec3(side3*0.035,-0.16,-0.010),hang4+Vec3(side3*0.010,-0.31,-0.055),hang4+Vec3(side3*0.030,-0.40,-0.075)),0.050,0.62,_tone(col,i),CENTER-UP*0.12,10);
				m.cylinder(hang4+Vec3(side3*0.016,-0.315,-0.050),0.030,0.036,GOLD,8);
				i+=1;
			}
		}
		if(style==1){
			Var knot2=Vec3(0,0.150,0.292);
			m.ball(knot2+Vec3(0,0.0,0.004),Vec3(0.052,0.046,0.050),accent,9,5);
			m.ring(knot2,Vec3(0,0.45,-1).normalized(),0.050,0.014,accent.lightened(0.1),12);
			for(long _k5=0,_k5e=7;_k5<_k5e;_k5++){
				Var k5=_k5;
				Var a5=TAU*k5/7.0;
				Var off=(k5<6?Vec3(cos(a5)*0.034,sin(a5)*0.026,0.0):Vector3.ZERO);
				@lock(m,A(knot2+off*0.5,knot2+Vec3(off.x*1.5,off.y+0.020,0.075),knot2+Vec3(off.x*1.9,-0.13+off.y,0.115),knot2+Vec3(off.x*1.4+0.02*sin(k5*2.0),-0.26,0.085),knot2+Vec3(off.x*0.4,-0.36-0.03*(k5%3),0.055)),0.044,0.75,_tone(col,k5+3),knot2+Vec3(0,-0.1,-0.1),10);
			}
			foreach(Var s in Iter(A(-1,1))){
				Var end2=knot2+Vec3(s*0.10,-0.15,0.06);
				m.quad(knot2+Vec3(-0.012,0,0.03),knot2+Vec3(0.012,0,0.03),end2+Vec3(0.022,0,0),end2-Vec3(0.022,0,0),accent,Vector3.BACK);
			}
		}
		return default;
	}

	// Gewicht am Haar: Ansatz fest am Kopf, Längen am ersten, Spitzen am zweiten Knochen.
	public static Var hair_weight(Var p,Var head,Var bone)
	{
		bone=toint(bone);
		Var y=((p-head)).y;
		if(y>(-0.045))return A(2,bone,1.0-smoothstep(-0.045,0.12,y));
		return A(bone,bone+1,1.0-smoothstep(-0.24,-0.05,y));
	}

	// 1 = Schnurrbart mit kurzem Vollbart, 2 = langer Kapitänsbart mit Ringen.
	public static Var beard(Var m,Var style,Var col)
	{
		style=toint(style);
		Var core=CENTER-UP*0.12;
		// Untergrund, damit zwischen den Strähnen keine Haut blitzt.
		m.hoops(A(Vec3(0,-0.048,-0.090),Vec3(0,0.012,-0.052),Vec3(0,0.082,-0.024),Vec3(0,0.108,-0.010)),A(Vec2(0.075,0.085),Vec2(0.176,0.170),Vec2(0.236,0.194),Vec2(0.238,0.196)),A(col.darkened(0.28)),16);
		Var count=13;
		for(long _layer=0,_layere=2;_layer<_layere;_layer++){
			Var layer=_layer;
			foreach(Var k in Iter(count-layer)){
				Var x=((k+layer*0.5)/(count-1.0))*2.0-1.0;
				Var a=x*1.52;
				Var y=lerpf(0.090,0.190,pow(absf(x),1.7))-0.034*layer;
				Var root=Vec3(sin(a)*0.247,y,-cos(a)*0.214-0.004);
				Var length=(style==1?((Var)0.150):((Var)0.300))*(1.0-0.50*absf(x))+0.012*sin(k*2.3)-0.03*(1-layer);
				Var pull=1.0-(style==1?((Var)0.30):((Var)0.52))*(1.0-0.3*absf(x));
				Var end=Vec3(root.x*pull,y-length,root.z*lerpf(0.93,0.78,absf(x))-0.022*(1.0-absf(x)));
				Var mid=root.lerp(end,0.45)+Vec3(sin(a)*0.012,0.0,-0.030*cos(a));
				@lock(m,A(root+UP*0.012,mid,end),0.040,0.66,_tone(col,k+layer*5),core,6,6);
			}
		}
		foreach(Var s in Iter(A(-1,1))){
			for(long _k2=0,_k2e=2;_k2<_k2e;_k2++){
				Var k2=_k2;
				Var lift=0.018*k2;
				@lock(m,A(Vec3(s*0.006,0.150-lift*0.5,-0.258),Vec3(s*0.060,0.150-lift,-0.268),Vec3(s*0.128,0.112-lift*0.4,-0.236),Vec3(s*0.190,0.122+0.02*k2,-0.196),Vec3(s*0.218,0.158+0.02*k2,-0.176)),0.030-0.005*k2,0.85,_tone(col.lightened(0.05),k2*3),core,9,7,0.08);
			}
		}
		if(style==2){
			foreach(Var s2 in Iter(A(-1,0,1))){
				Var y2=(s2==0?((Var)(-0.155)):((Var)(-0.095)));
				m.tube(Vec3(s2*0.074,y2,-0.178+0.012*absi(s2)),Vec3(s2*0.071,y2-0.030,-0.175+0.012*absi(s2)),0.030,0.028,GOLD,9);
			}
		}
		return default;
	}

	public static Var plume(Var m,Var col)
	{
		Var spine=A(Vec3(0.200,0.075,0.035),Vec3(0.300,0.215,0.085),Vec3(0.380,0.375,0.170),Vec3(0.395,0.505,0.300),Vec3(0.345,0.560,0.430));
		Var steps=13;
		foreach(Var side in Iter(A(-1,1))){
			Var grid=A();
			for(long _i=0,_ie=L(steps+1);_i<_ie;_i++){
				Var i=_i;
				Var t=tofloat(i)/steps;
				Var p=_curve(spine,t);
				Var along=((_curve(spine,minf(t+0.04,1.0))-_curve(spine,maxf(t-0.04,0.0)))).normalized();
				Var across=along.cross(Vec3(0.9,-0.2,-0.35)).normalized();
				Var wide=0.098*pow(sin(PI*clampf(t*0.90+0.07,0.0,1.0)),0.7)*(1.0-0.16*tofloat(i%3==2));
				Var droop=Vec3(0.0,-0.035,0.0)*absf(sin(t*PI));
				grid.append(A(p,p+across*side*wide*0.55+droop*0.3-along*0.012,p+across*side*wide+droop-along*0.040));
			}
			sheet(m,grid,(side==1?col:col.darkened(0.10)),col.lightened(0.12),0.004,Vec3(0.15,0,0.2));
		}
		Var quill=A();
		for(long _i2=0,_i2e=9;_i2<_i2e;_i2++){
			Var i2=_i2;
			quill.append(_curve(spine,i2/8.0));
		}
		for(long _i3=1,_i3e=9;_i3<_i3e;_i3++){
			Var i3=_i3;
			m.tube(quill[i3-1],quill[i3],0.010*(1.0-(i3-1)/9.0)+0.002,0.010*(1.0-i3/9.0)+0.002,Col("fff0cf"),5,false);
		}
		return default;
	}
}
}
