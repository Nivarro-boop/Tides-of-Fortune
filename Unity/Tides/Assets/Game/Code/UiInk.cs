#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiInk : RefCounted
{
	// Common lettering and hand-drawn nautical symbols. Coordinates use a 24-unit icon grid.
	public static Var SERIF=>load("res://assets/fonts/Cinzel.ttf");
	public static Var TEXT=>load("res://assets/fonts/Lato-Regular.ttf");
	public static Var BOLD=>load("res://assets/fonts/Lato-Bold.ttf");
	public static readonly Var CREAM=Col("f9efd6");
	public static readonly Var PAPER=Col("efe2bf");
	public static readonly Var GOLD=Col("edc481");
	public static readonly Var PALE=Col("ffe2aa");
	public static readonly Var BRASS=Col("bd8a4d");
	public static readonly Var LINE=Col("806245");
	public static readonly Var SUB=Col("98b6b9");
	public static readonly Var INK=Col("061922");
	public static readonly Var DARK=Col("071f2b");
	public static readonly Var NAVY=Col("0c2a36");
	public static readonly Var TEAL=Col("116564");
	public static readonly Var AQUA=Col("73dbc2");
	public static readonly Var COOL=Col("8dccec");
	public static readonly Var RED=Col("f28365");
	public static readonly Var GREEN=Col("76cc96");
	public static readonly Var VIOLET=Col("c2b2ef");
	public static readonly Var TRADE=Col("e1ac55");
	public static readonly Var RIGHT=Vector2.RIGHT;
	public static readonly Var DOWN=Vector2.DOWN;
	public static readonly Var ZERO=Vector2.ZERO;
	public static Var title_font;
	public static Var spaced_font;
	public static Var small_font;

	public UiInk()
	{
	}
	public static UiInk New()=>new UiInk();

	public static Var fonts()
	{
		if(title_font!=Nil)return default;
		title_font=(Var)new FontVariation();
		title_font.base_font=SERIF;
		title_font.variation_opentype=D(TextServerManager.get_primary_interface().name_to_tag("weight"),690);
		title_font.spacing_glyph=1;
		spaced_font=(Var)new FontVariation();
		spaced_font.base_font=SERIF;
		spaced_font.variation_opentype=D(TextServerManager.get_primary_interface().name_to_tag("weight"),620);
		spaced_font.spacing_glyph=4;
		small_font=(Var)new FontVariation();
		small_font.base_font=BOLD;
		small_font.spacing_glyph=2;
		return default;
	}

	public static Var alpha(Var c,Var a)
	{
		a=tofloat(a);
		return Col(c.r,c.g,c.b,a);
	}

	public static Var lettering(Var c,Var txt,Var pos,Var size)=>lettering(c,txt,pos,size,CREAM,BOLD,((Var)0),((Var)(-1)),((Var)0.0));
	public static Var lettering(Var c,Var txt,Var pos,Var size,Var col)=>lettering(c,txt,pos,size,col,BOLD,((Var)0),((Var)(-1)),((Var)0.0));
	public static Var lettering(Var c,Var txt,Var pos,Var size,Var col,Var font)=>lettering(c,txt,pos,size,col,font,((Var)0),((Var)(-1)),((Var)0.0));
	public static Var lettering(Var c,Var txt,Var pos,Var size,Var col,Var font,Var align)=>lettering(c,txt,pos,size,col,font,align,((Var)(-1)),((Var)0.0));
	public static Var lettering(Var c,Var txt,Var pos,Var size,Var col,Var font,Var align,Var width)=>lettering(c,txt,pos,size,col,font,align,width,((Var)0.0));
	public static Var lettering(Var c,Var txt,Var pos,Var size,Var col,Var font,Var align,Var width,Var shadow)
	{
		size=toint(size);align=toint(align);width=tofloat(width);shadow=tofloat(shadow);
		Var baseline=pos.round()+Vec2(0,roundf((font.get_ascent(size)-font.get_descent(size))*0.5));
		Var extent=font.get_string_size(txt,K.HORIZONTAL_ALIGNMENT_LEFT,-1,size).x;
		if(width<0){
			if(align==1)baseline.x-=roundf(extent*0.5);
			else if(align==2)baseline.x-=roundf(extent);
		}
		if(shadow>0)c.draw_string(font,baseline+Vec2(1,2),txt,align,width,size,Col(0.012,0.041,0.058,shadow));
		c.draw_string(font,baseline,txt,align,width,size,col);
		return default;
	}

	public static Var fit(Var text,Var font,Var size,Var width)
	{
		size=toint(size);width=tofloat(width);
		if(T(text.is_empty())||width<=0)return (Var)("");
		if(font.get_string_size(text,K.HORIZONTAL_ALIGNMENT_LEFT,-1,size).x<=width)return text;
		Var @short=text;
		while(@short.length()>1&&font.get_string_size(@short+"…",K.HORIZONTAL_ALIGNMENT_LEFT,-1,size).x>width)@short=@short.left(-1);
		return @short+"…";
	}

	public static Var shape(Var r,Var cut)
	{
		cut=tofloat(cut);
		Var p=r.position_;
		Var q=r.end_;
		Var a=minf(cut,minf(r.size_.x,r.size_.y)*0.46);
		return Pack2(Pack2(A(p+RIGHT*a,Vec2(q.x-a,p.y),Vec2(q.x,p.y+a),q-DOWN*a,q-RIGHT*a,Vec2(p.x+a,q.y),Vec2(p.x,q.y-a),p+DOWN*a)));
	}

	public static Var plate(Var c,Var r,Var col)=>plate(c,r,col,Color.TRANSPARENT,((Var)7.0),((Var)1.0));
	public static Var plate(Var c,Var r,Var col,Var edge)=>plate(c,r,col,edge,((Var)7.0),((Var)1.0));
	public static Var plate(Var c,Var r,Var col,Var edge,Var cut)=>plate(c,r,col,edge,cut,((Var)1.0));
	public static Var plate(Var c,Var r,Var col,Var edge,Var cut,Var lw)
	{
		cut=tofloat(cut);lw=tofloat(lw);
		Var pts=shape(r,cut);
		if(col.a>0)c.draw_colored_polygon(pts,col);
		if(edge.a>0){
			pts.append(pts[0]);
			c.draw_polyline(pts,edge,lw,true);
		}
		return default;
	}

	public static Var panel(Var c,Var r)=>panel(c,r,((Var)true),Col("091f2af9"));
	public static Var panel(Var c,Var r,Var primary)=>panel(c,r,primary,Col("091f2af9"));
	public static Var panel(Var c,Var r,Var primary,Var fill)
	{
		primary=tobool(primary);
		plate(c,Box2(r.position_+Vec2(0,7),r.size_),Col(0.0,0.018,0.025,0.35),Color.TRANSPARENT,12.0);
		plate(c,r,fill,(T(primary)?BRASS:alpha(GOLD,0.39)),(T(primary)?((Var)12):((Var)6)),1.35);
		if(T(primary)){
			plate(c,r.grow(-5.0),Color.TRANSPARENT,alpha(BRASS,0.49),9.0);
			foreach(Var a in Iter(A(0,1))){
				foreach(Var b in Iter(A(0,1))){
					Var p=r.position_+r.size_*Vec2(a,b);
					Var x=RIGHT*(1-2*a);
					Var y=DOWN*(1-2*b);
					c.draw_line(p+x*14,p+x*72,GOLD,1.5,true);
					c.draw_line(p+y*14,p+y*65,GOLD,1.5,true);
					c.draw_polyline(Pack2(A(p+x*35+y*5,p+(x+y)*12,p+x*5+y*35)),alpha(GOLD,0.72),1.2,true);
					diamond(c,p+(x+y)*10.0,3.8,GOLD);
				}
			}
		}
		return default;
	}

	public static Var diamond(Var c,Var p,Var r,Var col)=>diamond(c,p,r,col,((Var)false));
	public static Var diamond(Var c,Var p,Var r,Var col,Var open)
	{
		r=tofloat(r);open=tobool(open);
		Var pts=Pack2(A(p-DOWN*r,p+RIGHT*r,p+DOWN*r,p-RIGHT*r));
		if(!T(open))c.draw_colored_polygon(pts,col);
		else{
			pts.append(pts[0]);
			c.draw_polyline(pts,col,1.4,true);
		}
		return default;
	}

	public static Var rule(Var c,Var mid,Var half)=>rule(c,mid,half,GOLD);
	public static Var rule(Var c,Var mid,Var half,Var col)
	{
		half=tofloat(half);
		foreach(Var k in Iter(A(-1,1))){
			Var d=RIGHT*k;
			c.draw_line(mid+d*9,mid+d*half,col,1,true);
			c.draw_line(mid+d*16+DOWN*3,mid+d*half*0.69+DOWN*3,alpha(col,0.38),1,true);
			diamond(c,mid+d*half,2.4,col);
		}
		diamond(c,mid,5.5,col,true);
		diamond(c,mid,2.2,col);
		return default;
	}

	public static Var rose(Var c,Var p,Var r,Var col)=>rose(c,p,r,col,((Var)0.0),Color.TRANSPARENT);
	public static Var rose(Var c,Var p,Var r,Var col,Var rot)=>rose(c,p,r,col,rot,Color.TRANSPARENT);
	public static Var rose(Var c,Var p,Var r,Var col,Var rot,Var accent)
	{
		r=tofloat(r);rot=tofloat(rot);
		for(long _j=0,_je=8;_j<_je;_j++){
			Var j=_j;
			Var a=Vector2.UP.rotated(j*PI*0.25+rot);
			Var b=a.orthogonal();
			Var end=p+a*r*(j%2==0?((Var)1.0):((Var)0.62));
			Var side=r*(j%2==0?((Var)0.146):((Var)0.079));
			Var front=(accent.a>0&&j==0?accent:col);
			c.draw_colored_polygon(Pack2(A(p,p+b*side,end)),front);
			c.draw_colored_polygon(Pack2(A(p,p-b*side,end)),front.darkened(0.4));
		}
		c.draw_circle(p,r*0.18,INK,true,-1,true);
		c.draw_circle(p,r*0.103,col,true,-1,true);
		return default;
	}

	public static Var keycap(Var c,Var key,Var p)=>keycap(c,key,p,((Var)25.0),((Var)24.0),((Var)false));
	public static Var keycap(Var c,Var key,Var p,Var w)=>keycap(c,key,p,w,((Var)24.0),((Var)false));
	public static Var keycap(Var c,Var key,Var p,Var w,Var ht)=>keycap(c,key,p,w,ht,((Var)false));
	public static Var keycap(Var c,Var key,Var p,Var w,Var ht,Var lit)
	{
		w=tofloat(w);ht=tofloat(ht);lit=tobool(lit);
		Var rect=Box2(p-Vec2(w,ht)*0.5,Vec2(w,ht));
		plate(c,rect,(T(lit)?PALE:alpha(INK,0.96)),(T(lit)?GOLD:alpha(CREAM,0.64)),3.7);
		lettering(c,key,p,(key.length()<5?((Var)13):((Var)11)),(T(lit)?DARK:CREAM),BOLD,1);
		return default;
	}

	public static Var bar(Var c,Var r,Var level,Var col)
	{
		level=tofloat(level);
		Var f=clampf(level,0.0,1.0);
		plate(c,r,Col("031319e9"),alpha(PALE,0.34),2.5);
		if(f<0.009)return default;
		Var inside=r.grow(-1.5);
		{Var t1_=inside.size_;t1_.x*=f;inside.size_=t1_;}
		if(inside.size_.x<=1||inside.size_.y<=0)return default;
		plate(c,inside,col,Color.TRANSPARENT,1.75);
		c.draw_line(inside.position_+Vec2(1,1),inside.position_+Vec2(inside.size_.x-1,1),col.lightened(0.28),1.0);
		return default;
	}

	public static Var path(Var c,Var p,Var s,Var series,Var col)=>path(c,p,s,series,col,((Var)1.65),((Var)false));
	public static Var path(Var c,Var p,Var s,Var series,Var col,Var width)=>path(c,p,s,series,col,width,((Var)false));
	public static Var path(Var c,Var p,Var s,Var series,Var col,Var width,Var fill)
	{
		s=tofloat(s);width=tofloat(width);fill=tobool(fill);
		Var points=Pack2();
		for(long _i=0,_ie=L(series.size());_i<_ie;_i+=2){
			Var i=_i;
			points.append(p+Vec2(series[i]-12,series[i+1]-12)*s);
		}
		if(T(fill))c.draw_colored_polygon(points,col);
		else {c.draw_polyline(points,col,maxf(1.0,width*s),true);}
		return default;
	}

	public static Var icon(Var c,Var what,Var p)=>icon(c,what,p,((Var)22.0),GOLD);
	public static Var icon(Var c,Var what,Var p,Var d)=>icon(c,what,p,d,GOLD);
	public static Var icon(Var c,Var what,Var p,Var d,Var col)
	{
		d=tofloat(d);
		Var s=d/24.0;
		Var w=maxf(1.25,1.65*s);
		Var pts=A();
		{
			Var t2_=what;
			if(t2_=="duck"){
				path(c,p,s,A(2,11,7,14,17,10,21,14,19,19,15,21,8,21,4,18),col,1,true);
				c.draw_circle(p+Vec2(3.2,-4.2)*s,5.9*s,col,true,-1,true);
				path(c,p,s,A(19,7,24,9,23,11,18,11),Col("ff9324"),1,true);
				c.draw_circle(p+Vec2(4.5,-5.1)*s,1.12*s,INK,true,-1,true);
				c.draw_arc(p+Vec2(-1.5,2.4)*s,3.8*s,0.4,2.7,10,col.darkened(0.28),w,true);
			}
			else if(t2_=="gold"||t2_=="coin"){
				c.draw_circle(p,9.0*s,col.darkened(0.39),true,-1,true);
				c.draw_circle(p-DOWN*s,8.69*s,col,true,-1,true);
				c.draw_arc(p-DOWN*s,6.83*s,0,TAU,24,col.darkened(0.32),w*0.81,true);
				diamond(c,p-DOWN*s,4.0*s,col.darkened(0.29));
				c.draw_line(p+Vec2(-4,-6)*s,p+Vec2(1,-8)*s,col.lightened(0.61),1.5*s,true);
			}
			else if(t2_=="compass"){
				c.draw_arc(p,8.7*s,0,TAU,36,col,w,true);
				rose(c,p,11.4*s,col,0.52);
			}
			else if(t2_=="anchor"){
				c.draw_arc(p+Vec2(0,-7.2)*s,2.42*s,0,TAU,16,col,w,true);
				pts=A(A(12,7,12,22),A(6,9,18,9),A(2,14,4,18,12,22,20,18,22,14),A(1,19,2,14,7,16),A(17,16,22,14,23,19));
			}
			else if(t2_=="helm"||t2_=="wheel"){
				c.draw_arc(p,7.7*s,0,TAU,36,col,w,true);
				c.draw_circle(p,2.81*s,col,true,-1,true);
				for(long _i=0,_ie=8;_i<_ie;_i++){
					Var i=_i;
					Var a=RIGHT.rotated(i*TAU/8);
					c.draw_line(p,p+a*11.4*s,col,w*0.8,true);
					c.draw_circle(p+a*11.2*s,1.22*s,col);
				}
			}
			else if(t2_=="ship"||t2_=="sail"){
				path(c,p,s,A(1,15,8,17,15,17,23,14,19,20,6,20),col,1,true);
				path(c,p,s,A(10,3,10,14,3,13,7,9),col,1,true);
				path(c,p,s,A(13,5,21,12,13,14),col,1,true);
				pts=A(A(12,2,12,18),A(3,22,9,21,15,22,21,21));
			}
			else if(t2_=="back"||t2_=="left")pts=A(A(15,4,7,12,15,20));
			else if(t2_=="right"||t2_=="forward")pts=A(A(9,4,17,12,9,20));
			else if(t2_=="down")pts=A(A(4,8,12,16,20,8));
			else if(t2_=="plus")pts=A(A(12,4,12,20),A(4,12,20,12));
			else if(t2_=="minus")pts=A(A(4,12,20,12));
			else if(t2_=="cross"||t2_=="close")pts=A(A(5,5,19,19),A(19,5,5,19));
			else if(t2_=="tick"||t2_=="ok")pts=A(A(3,12,10,19,22,5));
			else if(t2_=="lock")pts=A(A(6,10,6,6,9,3,15,3,18,6,18,10),A(4,10,20,10,20,21,4,21,4,10),A(12,14,12,18));
			else if(t2_=="settings"){
				c.draw_arc(p,8*s,0,TAU,24,col,w*1.53,true);
				c.draw_arc(p,3.5*s,0,TAU,16,col,w,true);
				for(long _i2=0,_i2e=8;_i2<_i2e;_i2++){
					Var i2=_i2;
					Var v=RIGHT.rotated(i2*PI*0.25);
					c.draw_line(p+v*7.9*s,p+v*11.4*s,col,w*1.88,true);
				}
			}
			else if(t2_=="sword"||t2_=="attack"||t2_=="blade")pts=A(A(3,21,9,15),A(3,13,11,21),A(7,15,17,4,22,2,20,7,9,17),A(2,19,5,22));
			else if(t2_=="axes"||t2_=="combat"){
				icon(c,"sword",p,d,col);
				pts=A(A(3,3,8,5,11,9),A(3,3,5,8,9,11),A(14,14,21,21),A(14,21,21,14));
				c.draw_circle(p+Vec2(9,9)*s,1.7*s,col);
			}
			else if(t2_=="bag"||t2_=="inventory"){
				pts=A(A(5,7,7,4,17,4,20,8,21,19,18,22,6,22,3,19,4,9,5,7),A(9,4,9,2,15,2,15,4),A(4,9,12,13,20,9),A(8,14,8,18,16,18,16,14));
				diamond(c,p+DOWN*1.56*s,2.2*s,col);
			}
			else if(t2_=="map")pts=A(A(2,6,9,3,15,6,22,3,22,18,15,21,9,18,2,21,2,6),A(9,3,9,18),A(15,6,15,21));
			else if(t2_=="book"||t2_=="quest"||t2_=="log")pts=A(A(6,3,20,3,20,21,5,21,3,19,3,6,6,3),A(7,4,7,21),A(10,8,17,8),A(10,12,16,12),A(11,3,11,6));
			else if(t2_=="mic")pts=A(A(9,4,11,2,13,2,15,4,15,12,13,14,11,14,9,12,9,4),A(5,10,5,13,8,17,12,18,16,17,19,13,19,10),A(12,18,12,22),A(8,22,16,22));
			else if(t2_=="crew"||t2_=="group"){
				c.draw_arc(p-Vec2(3,5)*s,3.9*s,0,TAU,18,col,w,true);
				c.draw_arc(p+Vec2(4.0,-4)*s,3.75*s,-1.7,1.89,17,col,w,true);
				pts=A(A(1,21,2,16,6,13,12,13,16,16,17,21,1,21),A(16,13,21,15,23,20,20,20));
			}
			else if(t2_=="pirate"||t2_=="hat"){
				pts=A(A(1,11,2,5,8,8,12,3,16,8,22,5,23,11,20,13,4,13,1,11),A(6,13,7,18,12,22,17,18,18,13));
				diamond(c,p+Vec2(0,-3)*s,2.05*s,col);
				c.draw_circle(p+Vec2(-2,4)*s,0.89*s,col);
				c.draw_circle(p+Vec2(2,4)*s,0.89*s,col);
			}
			else if(t2_=="exit")pts=A(A(14,5,14,3,4,3,4,21,14,21,14,19),A(10,12,23,12),A(17,6,23,12,17,18));
			else if(t2_=="crate"||t2_=="goods"||t2_=="hold")pts=A(A(2,7,12,2,22,7,22,18,12,23,2,18,2,7,12,12,22,7),A(12,12,12,22),A(7,5,17,10,17,14));
			else if(t2_=="treasure"){
				pts=A(A(2,9,4,5,20,5,22,9,22,20,2,20,2,9),A(2,11,22,11),A(7,5,7,20),A(17,5,17,20));
				diamond(c,p,2.94*s,col);
			}
			else if(t2_=="flag"||t2_=="port")pts=A(A(5,23,5,2),A(5,4,11,2,18,4,22,3,20,9,22,14,16,15,11,13,5,14));
			else if(t2_=="heart")path(c,p,s,A(12,21,2,11,2,6,5,3,9,3,12,6,15,3,19,3,22,6,22,11),col,1,true);
			else if(t2_=="shield")pts=A(A(12,2,21,5,20,14,17,18,12,22,7,18,4,14,3,5,12,2),A(12,6,12,17));
			else if(t2_=="lightning")path(c,p,s,A(14,1,4,14,11,14,9,23,21,9,14,9),col,1,true);
			else if(t2_=="star"||t2_=="level"){
				Var poly=Pack2();
				for(long _i3=0,_i3e=10;_i3<_i3e;_i3++){
					Var i3=_i3;
					poly.append(p+Vector2.UP.rotated(i3*PI/5.0)*s*(i3%2==0?((Var)11):((Var)5.3)));
				}
				c.draw_colored_polygon(poly,col);
			}
			else if(t2_=="sun"||t2_=="day"){
				c.draw_circle(p,5.44*s,col,true,-1,true);
				for(long _i4=0,_i4e=8;_i4<_i4e;_i4++){
					Var i4=_i4;
					Var dir=RIGHT.rotated(i4*PI/4);
					c.draw_line(p+dir*7.72*s,p+dir*11.0*s,col,w,true);
				}
			}
			else if(t2_=="night")pts=A(A(16,2,10,4,6,8,5,14,8,19,13,21,19,20,22,16,17,17,12,13,11,8,13,4,16,2));
			else if(t2_=="wind")pts=A(A(1,9,15,9,18,7,17,4,13,4,12,6),A(4,13,20,13,22,11,21,8),A(2,17,13,17,15,19,13,22,10,21));
			else if(t2_=="hammer"||t2_=="repair"||t2_=="craft")pts=A(A(5,21,3,19,13,9,16,12,6,22,5,21),A(7,6,11,2,16,3,22,9,18,13,11,6,7,6));
			else if(t2_=="food"){
				c.draw_arc(p+Vec2(2,-2)*s,6.8*s,0,TAU,19,col,w,true);
				pts=A(A(13,6,18,9),A(10,16,5,22,2,22,1,19,7,13));
			}
			else if(t2_=="pistol"){
				path(c,p,s,A(2,6,6,7,9,10,20,5,22,9,10,14,9,17,5,21,2,19,6,14,5,11,2,10,2,6),col,1.6,true);
				path(c,p,s,A(8,11,6,6,8,4,10,5),col,1.6);
				path(c,p,s,A(9,15,12,17,15,15,14,12),col,1.35);
			}
			else if(t2_=="cannon"){
				c.draw_circle(p+Vec2(0,1)*s,8.07*s,col,true,-1,true);
				c.draw_arc(p+Vec2(0,1)*s,5.34*s,3.8,4.79,11,INK,w,true);
				pts=A(A(17,7,20,3,22,5));
			}
			else if(t2_=="target"){
				c.draw_arc(p,7.8*s,0,TAU,24,col,w,true);
				c.draw_circle(p,s*1.83,col,true,-1,true);
				pts=A(A(12,0,12,6),A(12,18,12,24),A(0,12,6,12),A(18,12,24,12));
			}
			else if(t2_=="pin"){
				pts=A(A(12,22,5,12,5,7,8,3,16,3,19,7,19,12,12,22));
				c.draw_circle(p+Vec2(0,-3)*s,2.7*s,col);
			}
			else if(t2_=="trade")pts=A(A(2,8,21,8,15,2),A(22,16,3,16,9,22));
			else if(t2_=="volume")pts=A(A(2,9,7,9,13,4,13,20,7,15,2,15,2,9),A(16,8,18,12,16,16),A(19,5,22,12,19,19));
			else if(t2_=="trophy")pts=A(A(5,3,19,3,17,11,12,16,7,11,5,3),A(5,5,1,5,3,10,8,12),A(19,5,23,5,21,10,16,12),A(12,16,12,21),A(6,22,18,22));
			else if(t2_=="letter")pts=A(A(4,3,19,3,22,5,22,8,18,8,18,20,16,22,4,22,2,20,2,16,14,16,14,20,17,21),A(5,16,5,5,4,3),A(8,8,15,8),A(8,12,13,12));
			else if(t2_=="refresh"){
				c.draw_arc(p,8.4*s,-1.18,3.89,36,col,w,true);
				pts=A(A(19,1,15,4,19,8));
			}
			else if(t2_=="save")pts=A(A(3,3,17,3,21,7,21,21,3,21,3,3),A(7,3,7,10,16,10,16,4),A(7,21,7,14,17,14,17,21));
			else if(t2_=="eye"){
				pts=A(A(1,12,5,7,12,4,19,7,23,12,19,17,12,20,5,17,1,12));
				c.draw_circle(p,s*4,col);
			}
			else if(t2_=="chat")pts=A(A(2,4,22,4,22,17,11,17,5,22,5,17,2,17,2,4),A(6,9,18,9),A(6,13,14,13));
			else if(t2_=="gem")pts=A(A(2,9,7,3,17,3,22,9,12,22,2,9,22,9),A(8,9,12,3,16,9,12,22,8,9));
			else if(t2_=="plank"||t2_=="wood")pts=A(A(2,15,17,3,22,9,7,21,2,15),A(5,18,20,6),A(7,20,5,22));
			else if(t2_=="wave")pts=A(A(1,9,6,6,12,9,18,6,23,9),A(1,14,6,11,12,14,18,11,23,14),A(1,19,6,16,12,19,18,16,23,19));
			else if(t2_=="leaf")pts=A(A(3,21,13,11),A(6,18,4,10,9,5,21,2,20,13,15,18,6,18));
			else if(t2_=="ring"){
				c.draw_arc(p+DOWN*s*2.7,6.53*s,0,TAU,21,col,w*1.26,true);
				diamond(c,p-DOWN*6.49*s,4.1*s,col);
			}
			else if(t2_=="info"){
				c.draw_arc(p,9.68*s,0,TAU,28,col,w,true);
				c.draw_circle(p-DOWN*4.4*s,s*1.16,col);
				pts=A(A(12,11,12,18));
			}
			else {rose(c,p,d*0.47,col);}
		}
		foreach(Var line in Iter(pts))path(c,p,s,line,col);
		return default;
	}

	public static Var item(Var id)
	{
		id=toint(id);
		return A("wood","gem","leaf","food","ring","crate","flag","gem","food","plank","sword","shield","gem","sword","anchor","map","cannon","ring","food","compass")[id];
	}

	public static Var item_color(Var id)
	{
		id=toint(id);
		return A(Col("dc9961"),SUB,GREEN,Col("ce9b71"),CREAM,RED,COOL,GREEN,Col("f1ac6d"),Col("eabc8b"),COOL,AQUA,VIOLET,AQUA,GOLD,PALE,SUB,GREEN,Col("d9b469"),GOLD)[id];
	}
}
}
