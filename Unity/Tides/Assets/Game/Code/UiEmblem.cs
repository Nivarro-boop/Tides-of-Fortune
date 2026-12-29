#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiEmblem : RefCounted
{

	public UiEmblem()
	{
	}
	public static UiEmblem New()=>new UiEmblem();

	public static Var stamp(Var c,Var mid)=>stamp(c,mid,((Var)1.0));
	public static Var stamp(Var c,Var mid,Var s)
	{
		s=tofloat(s);
		Var color=UiInk.GOLD;
		Var faint=UiInk.alpha(UiInk.BRASS,0.716);
		Var bg=UiInk.alpha(UiInk.INK,0.77);
		foreach(Var r in Iter(A(55.0,59.0))){
			c.draw_arc(mid,r*s,-PI*1.04,PI*0.04,88,(r==55.0?color:faint),1.1*s,true);
			c.draw_arc(mid,r*s,0.14,PI-0.14,80,(r==55.0?color:faint),1.01*s,true);
		}
		for(long _j=0,_je=40;_j<_je;_j++){
			Var j=_j;
			Var v=Vector2.UP.rotated(TAU*j/40.0);
			Var d=(j%5==0?((Var)7.1):((Var)3.6));
			c.draw_line(mid+v*49*s,mid+v*(49+d)*s,faint,1.42*s,true);
		}
		for(long _j2=0,_j2e=8;_j2<_j2e;_j2++){
			Var j2=_j2;
			Var u=Vector2.UP.rotated(j2*PI*0.25);
			Var w=u.orthogonal();
			Var @base=mid+u*(52*s);
			Var tip=mid+u*(j2%2==0?((Var)72):((Var)61))*s;
			c.draw_colored_polygon(Pack2(A(@base-w*5*s,@base,tip)),UiInk.GOLD);
			c.draw_colored_polygon(Pack2(A(@base+w*5*s,@base,tip)),UiInk.BRASS);
		}
		foreach(Var side in Iter(A(-1,1))){
			Var dir=Vector2.RIGHT*side;
			c.draw_line(mid+dir*68*s,mid+dir*161*s,color,1.5*s,true);
			c.draw_line(mid+dir*77*s+Vector2.DOWN*5*s,mid+dir*133*s+Vector2.DOWN*5*s,faint,s,true);
			UiInk.diamond(c,mid+dir*167*s,3.8*s,color);
			UiInk.diamond(c,mid+dir*181*s,2.1*s,color);
		}
		Var ss=s*3.1;
		Var center=mid+Vector2.DOWN*2*s;
		UiInk.path(c,center,ss,A(0,16,6,17,14,17,24,14,19,19,5,20),color,1,true);
		UiInk.path(c,center,ss,A(10,3,9,10,3,10,8,7),UiInk.PALE,1,true);
		UiInk.path(c,center,ss,A(9,10.8,9,16,1.5,15,4,11),UiInk.GOLD,1,true);
		UiInk.path(c,center,ss,A(12.2,3,19.5,8,12,9),UiInk.GOLD,1,true);
		UiInk.path(c,center,ss,A(12,10,18,9,21.5,13.5,12,15.5),UiInk.PALE,1,true);
		UiInk.path(c,center,ss,A(11,1,11,18),UiInk.GOLD,0.55);
		UiInk.path(c,center,ss,A(11,1,4,-0.3,6,1,4,2.2,11,2),UiInk.RED,1,true);
		for(long _i=0,_ie=2;_i<_ie;_i++){
			Var i=_i;
			Var p=center+Vector2.DOWN*(26+i*7)*s;
			Var points=Pack2();
			for(long _j3=0,_j3e=39;_j3<_j3e;_j3++){
				Var j3=_j3;
				Var x=(j3-19)*(1.95-i*0.39);
				points.append(p+Vec2(x,sin((x+i*4)*0.327)*1.99)*s);
			}
			c.draw_polyline(points,(i==0?UiInk.GOLD:UiInk.AQUA),2.33*s,true);
		}
		return default;
	}

	public static Var lettering(Var c,Var mid)
	{
		UiInk.fonts();
		foreach(Var entry in Iter(A(A("TIDES",102,0.0),A("OF FORTUNE",42,70.0)))){
			Var txt=entry[0];
			Var point=mid+Vector2.DOWN*entry[2];
			Var size=entry[1];
			Var font=(entry[2]>0?UiInk.spaced_font:UiInk.title_font);
			UiInk.lettering(c,txt,point+Vec2(1,6),size,Col("020e18"),font,1);
			UiInk.lettering(c,txt,point+Vec2(0,3),size,Col("89532e"),font,1);
			UiInk.lettering(c,txt,point,size,(entry[2]>0?UiInk.PALE:Col("fff0c8")),font,1);
		}
		UiInk.rule(c,mid+Vector2.DOWN*115,154,UiInk.alpha(UiInk.GOLD,0.82));
		return default;
	}
}
}
