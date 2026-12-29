#pragma warning disable
using System;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Modelling primitives of the code-built world. Vertices are baked once into index-free batches.</summary>
public sealed class ArtForge : RefCounted
{
	public static readonly Var UP=Vector3.UP;
	public static readonly Var RT=Vector3.RIGHT;
	public static readonly Var BK=Vector3.BACK;
	public static readonly Var Z=Vector3.ZERO;
	public static readonly Var ONE=Vector3.ONE;
	// Surfaces whose figure runs along the part. Alpha 1 (no surface given) counts as timber.
	public static readonly Var GRAINED=D(ArtMatter.PLANK,true,ArtMatter.BEAM,true,ArtMatter.BARK,true,ArtMatter.PALM,true,ArtMatter.ROPE,true,ArtMatter.HAIR,true,ArtMatter.PAINT,true,255,true);
	public Var verts;
	public Var normals;
	public Var colors;
	public Var tex;
	public Var transform;
	public Var xform=false;
	public Var transforms=A();
	public Var tint;
	// Flags and sails store pivots in their UVs instead of metres.
	public Var metric=true;
	// Round parts get rounded normals. Switch off for octagonal roofs and cut stone.
	public Var smooth=true;
	// Chamfer of all boxes in metres, only worth it close to the camera.
	public Var bevel=0.0;
	// Multiplier for the sides of round parts.
	public Var refine=1.0;
	public Var soft_curves=true;

	public ArtForge()
	{
		verts=Pack3();
		normals=Pack3();
		colors=PackC();
		tex=Pack2();
		transform=Transform3D.IDENTITY;
		tint=Color.WHITE;
	}
	public static ArtForge New()=>new ArtForge();

	public Var push()=>push(Z,Z,ONE);
	public Var push(Var p)=>push(p,Z,ONE);
	public Var push(Var p,Var rot)=>push(p,rot,ONE);
	public Var push(Var p,Var rot,Var scale)
	{
		transforms.append(transform);
		transform=transform*Xform(Basis.from_euler(rot).scaled_local(scale),p);
		xform=true;
		return default;
	}

	public Var pop()
	{
		transform=transforms.pop_back();
		xform=!T(transforms.is_empty());
		return default;
	}

	public Var _vertex(Var p,Var n,Var c,Var uv)
	{
		Point(p.P3,n.P3,new F4(c.X_,c.Y_,c.Z_,c.W_),uv.P2);
		return default;
	}

	// The same without wrapped values: every corner of every model comes through here.
	internal void Point(F3 p,F3 n,F4 c,F2 uv)
	{
		if(xform.N_!=0){
			float[] m=transform.M;
			p=Mats.Apply(m,p);
			n=Mats.Norm(Mats.Turn(m,n));
		}
		((List3)verts.O_).Push(p);
		((List3)normals.O_).Push(n);
		((ListC)colors.O_).Push(new F4(c.x*tint.X_,c.y*tint.Y_,c.z*tint.Z_,c.w*tint.W_));
		((List2)tex.O_).Push(uv);
	}

	// Many corners of one colour at once.
	internal void Points(F3[] p,F3[] n,F2[] uv,int count,F4 c)
	{
		var a=(List3)verts.O_;var b=(List3)normals.O_;var d=(ListC)colors.O_;var e=(List2)tex.O_;
		int from=a.Count;
		a.Resize(from+count);b.Resize(from+count);d.Resize(from+count);e.Resize(from+count);
		Array.Copy(uv,0,e.a,from,count);
		c=new F4(c.x*tint.X_,c.y*tint.Y_,c.z*tint.Z_,c.w*tint.W_);
		F4[] paint=d.a;
		for(int i=0;i<count;i++)paint[from+i]=c;
		if(xform.N_==0){
			Array.Copy(p,0,a.a,from,count);
			Array.Copy(n,0,b.a,from,count);
			return;
		}
		float[] m=transform.M;
		F3[] at=a.a,dir=b.a;
		for(int i=0;i<count;i++){
			at[from+i]=Mats.Apply(m,p[i]);
			dir[from+i]=Mats.Norm(Mats.Turn(m,n[i]));
		}
	}

	// Finished arrays of a Blender part, placed with the current transform.
	public Var stamp(Var points,Var dirs,Var paint,Var uvs)=>stamp(points,dirs,paint,uvs,Transform3D.IDENTITY);
	public Var stamp(Var points,Var dirs,Var paint,Var uvs,Var at)
	{
		points=Pack3(points);dirs=Pack3(dirs);paint=PackC(paint);uvs=Pack2(uvs);
		Var frame=transform*at;
		verts.append_array(frame*points);
		normals.append_array(Xform(frame.basis.orthonormalized(),Z)*dirs);
		colors.append_array(paint);
		tex.append_array(uvs);
		return default;
	}

	public static Var across(Var n)
	{
		return (absf(n.y)>0.985?RT:UP.cross(n).normalized());
	}

	public Var tri(Var a,Var b,Var c,Var col)=>tri(a,b,c,col,Z);
	public Var tri(Var a,Var b,Var c,Var col,Var hint)
	{
		face(a,b,c,col,col,col,hint);
		return default;
	}

	public Var face(Var a,Var b,Var c,Var co,Var co2,Var co3)=>face(a,b,c,co,co2,co3,Z);
	public Var face(Var a,Var b,Var c,Var co,Var co2,Var co3,Var hint)
	{
		Var n=(((c-a)).cross(b-a)).normalized();
		if(T(n.is_zero_approx()))return default;
		Var flip=n.dot(hint)<0;
		if(T(flip))n=-n;
		Var ua=Vector2.ZERO;
		Var ub=Vector2.DOWN;
		Var uc=Vector2.ONE;
		if(T(metric)){
			Var t=across(n);
			Var d=t.cross(n);
			ua=Vec2(a.dot(t),a.dot(d));
			ub=Vec2(b.dot(t),b.dot(d));
			uc=Vec2(c.dot(t),c.dot(d));
		}
		_vertex(a,n,co,ua);
		if(T(flip)){
			_vertex(c,n,co3,uc);
			_vertex(b,n,co2,ub);
		}
		else{
			_vertex(b,n,co2,ub);
			_vertex(c,n,co3,uc);
		}
		return default;
	}

	public Var quad(Var a,Var b,Var c,Var d,Var col)=>quad(a,b,c,d,col,Z,Color.TRANSPARENT);
	public Var quad(Var a,Var b,Var c,Var d,Var col,Var hint)=>quad(a,b,c,d,col,hint,Color.TRANSPARENT);
	public Var quad(Var a,Var b,Var c,Var d,Var col,Var hint,Var other)
	{
		Var end=(other.a!=0?other:col);
		face(a,b,c,col,col,end,hint);
		if(T(metric))face(a,c,d,col,end,end,hint);
		else{
			Var from=tex.size();
			face(a,c,d,col,end,end,hint);
			if(tex.size()>from){
				Var flip=normals[from].dot(((d-a)).cross(c-a))<0;
				tex[from]=Vector2.ZERO;
				tex[from+1]=(T(flip)?Vector2.RIGHT:Vector2.ONE);
				tex[from+2]=(T(flip)?Vector2.ONE:Vector2.RIGHT);
			}
		}
		return default;
	}

	// Quad with a known outward normal and its own texture frame. u and v are unit vectors in the plane.
	public Var _panel(Var a,Var b,Var c,Var d,Var n,Var col,Var u,Var v,Var shift)
	{
		Var ua=Vec2(a.dot(u),a.dot(v))+shift;
		Var ub=Vec2(b.dot(u),b.dot(v))+shift;
		Var uc=Vec2(c.dot(u),c.dot(v))+shift;
		Var ud=Vec2(d.dot(u),d.dot(v))+shift;
		if((((c-a)).cross(b-a)).dot(n)<0){
			_vertex(a,n,col,ua);
			_vertex(c,n,col,uc);
			_vertex(b,n,col,ub);
			_vertex(a,n,col,ua);
			_vertex(d,n,col,ud);
			_vertex(c,n,col,uc);
		}
		else{
			_vertex(a,n,col,ua);
			_vertex(b,n,col,ub);
			_vertex(c,n,col,uc);
			_vertex(a,n,col,ua);
			_vertex(c,n,col,uc);
			_vertex(d,n,col,ud);
		}
		return default;
	}

	public Var box(Var p,Var size,Var col)=>box(p,size,col,Z);
	public Var box(Var p,Var size,Var col,Var rot)
	{
		_block(p,Basis.from_euler(rot),size*0.5,col);
		return default;
	}

	public Var _block(Var p,Var axes,Var h,Var col)
	{
		Var grain=T(metric)&&T(GRAINED.has(roundi(col.a*255.0)));
		Var @long=(h.x>=h.y&&h.x>=h.z?((Var)0):(h.y>=h.z?((Var)1):((Var)2)));
		// Neighbouring boards must not share the same knots.
		Var shift=(T(grain)?Vec2(fposmod(p.x*3.71+p.z*1.37+p.y*2.9,7.0),fposmod(p.z*2.33+p.x*0.71+p.y*1.7,7.0)):Vector2.ZERO);
		Var cut=(minf(h.x,minf(h.y,h.z))>bevel*2.2?bevel:((Var)0.0));
		Var inner=h-Vector3.ONE*cut;
		for(long _i=0,_ie=3;_i<_ie;_i++){
			Var i=_i;
			Var j=(i+1)%3;
			Var k=(i+2)%3;
			Var u=axes[j];
			Var v=axes[k];
			Var pu=u*inner[j];
			Var pv=v*inner[k];
			foreach(Var s in Iter(A(-1.0,1.0))){
				Var n=axes[i]*s;
				Var o=p+n*h[i];
				Var tu=u;
				Var tv=v;
				if(T(grain)){
					if(@long==j){
						tu=v;
						tv=u;
					}
				}
				else{
					tu=across(n);
					tv=tu.cross(n);
				}
				_panel(o-pu-pv,o+pu-pv,o+pu+pv,o-pu+pv,n,col,tu,tv,shift);
			}
		}
		if(cut<=0.0)return default;
		for(long _i2=0,_i2e=3;_i2<_i2e;_i2++){
			Var i2=_i2;
			Var j2=(i2+1)%3;
			Var k2=(i2+2)%3;
			Var run=axes[k2]*inner[k2];
			foreach(Var s2 in Iter(A(-1.0,1.0))){
				foreach(Var t in Iter(A(-1.0,1.0))){
					Var n2=((axes[i2]*s2+axes[j2]*t)).normalized();
					Var one=p+axes[i2]*s2*h[i2]+axes[j2]*t*inner[j2];
					Var two=p+axes[i2]*s2*inner[i2]+axes[j2]*t*h[j2];
					_panel(one-run,two-run,two+run,one+run,n2,col,axes[k2].cross(n2),axes[k2],shift);
				}
			}
		}
		foreach(Var s3 in Iter(A(-1.0,1.0))){
			foreach(Var t2 in Iter(A(-1.0,1.0))){
				foreach(Var w in Iter(A(-1.0,1.0))){
					Var x=axes.x*s3;
					Var y=axes.y*t2;
					Var z=axes.z*w;
					Var a=p+x*h.x+y*inner.y+z*inner.z;
					Var b=p+x*inner.x+y*h.y+z*inner.z;
					Var c=p+x*inner.x+y*inner.y+z*h.z;
					Var n3=((x+y+z)).normalized();
					if((((c-a)).cross(b-a)).dot(n3)<0){
						Var q=b;
						b=c;
						c=q;
					}
					_vertex(a,n3,col,shift);
					_vertex(b,n3,col,shift);
					_vertex(c,n3,col,shift);
				}
			}
		}
		return default;
	}

	public Var _basis(Var axis)
	{
		Var y=axis.normalized();
		Var z=(absf(y.z)>0.91?RT:BK);
		Var x=y.cross(z).normalized();
		return Frame3(x,y,x.cross(y));
	}

	public Var beam(Var a,Var b,Var w,Var col)=>beam(a,b,w,col,((Var)(-1)));
	public Var beam(Var a,Var b,Var w,Var col,Var depth)
	{
		w=tofloat(w);depth=tofloat(depth);
		Var span=b-a;
		if(span.length_squared()<0.0000001)return default;
		Var frame=_basis(span);
		// Right-handed frame with Y along the beam.
		_block((a+b)*0.5,Frame3(frame.x,frame.y,frame.x.cross(frame.y)),Vec3(w*0.5,span.length()*0.5,(depth<0?w:depth)*0.5),col);
		return default;
	}

	public Var tube(Var a,Var b,Var ra,Var rb,Var col)=>tube(a,b,ra,rb,col,((Var)8),((Var)true),((Var)0.0),Color.TRANSPARENT,((Var)0.0));
	public Var tube(Var a,Var b,Var ra,Var rb,Var col,Var sides)=>tube(a,b,ra,rb,col,sides,((Var)true),((Var)0.0),Color.TRANSPARENT,((Var)0.0));
	public Var tube(Var a,Var b,Var ra,Var rb,Var col,Var sides,Var caps)=>tube(a,b,ra,rb,col,sides,caps,((Var)0.0),Color.TRANSPARENT,((Var)0.0));
	public Var tube(Var a,Var b,Var ra,Var rb,Var col,Var sides,Var caps,Var phase)=>tube(a,b,ra,rb,col,sides,caps,phase,Color.TRANSPARENT,((Var)0.0));
	public Var tube(Var a,Var b,Var ra,Var rb,Var col,Var sides,Var caps,Var phase,Var top)=>tube(a,b,ra,rb,col,sides,caps,phase,top,((Var)0.0));
	public Var tube(Var a,Var b,Var ra,Var rb,Var col,Var sides,Var caps,Var phase,Var top,Var run)
	{
		ra=tofloat(ra);rb=tofloat(rb);sides=toint(sides);caps=tobool(caps);phase=tofloat(phase);run=tofloat(run);
		Var span=b-a;
		if(span.length_squared()<0.0000001)return default;
		Var basis=_basis(span);
		Var reach=span.length();
		Var soft=T(smooth)&&sides>=5;
		Var count=(T(soft)?maxi(sides,ceili(sides*refine)):sides);
		Var prev=cos(phase)*basis.x+sin(phase)*basis.z;
		Var end=(top.a!=0.0?top:col);
		Var lean=basis.y*((ra-rb)/reach);
		Var girth=TAU*maxf(ra,rb)/count;
		foreach(Var i in Iter(count)){
			Var angle=phase+TAU*(i+1)/count;
			Var edge=cos(angle)*basis.x+sin(angle)*basis.z;
			Var pa=a+prev*ra;
			Var pb=a+edge*ra;
			Var pc=b+edge*rb;
			Var pd=b+prev*rb;
			Var n0=((prev+lean)).normalized();
			Var n1=((edge+lean)).normalized();
			if(!T(soft)){
				n0=((n0+n1)).normalized();
				n1=n0;
			}
			Var u=girth*i;
			if(ra>0.00001){
				_vertex(pa,n0,col,Vec2(u,run));
				_vertex(pb,n1,col,Vec2(u+girth,run));
				_vertex(pc,n1,end,Vec2(u+girth,run+reach));
			}
			if(rb>0.00001){
				_vertex(pa,n0,col,Vec2(u,run));
				_vertex(pc,n1,end,Vec2(u+girth,run+reach));
				_vertex(pd,n0,end,Vec2(u,run+reach));
			}
			if(T(caps)){
				if(ra>0.0)_cap(a,pb,pa,-basis.y,col,basis);
				if(rb>0.0)_cap(b,pd,pc,basis.y,end,basis);
			}
			prev=edge;
		}
		return default;
	}

	public Var _cap(Var a,Var b,Var c,Var n,Var col,Var frame)
	{
		_vertex(a,n,col,Vec2(a.dot(frame.x),a.dot(frame.z)));
		_vertex(b,n,col,Vec2(b.dot(frame.x),b.dot(frame.z)));
		_vertex(c,n,col,Vec2(c.dot(frame.x),c.dot(frame.z)));
		return default;
	}

	public Var cylinder(Var @base,Var height,Var radius,Var col)=>cylinder(@base,height,radius,col,((Var)10),((Var)(-1.0)));
	public Var cylinder(Var @base,Var height,Var radius,Var col,Var sides)=>cylinder(@base,height,radius,col,sides,((Var)(-1.0)));
	public Var cylinder(Var @base,Var height,Var radius,Var col,Var sides,Var r2)
	{
		height=tofloat(height);radius=tofloat(radius);sides=toint(sides);r2=tofloat(r2);
		tube(@base,@base+UP*height,radius,(r2>=0?r2:radius),col,sides);
		return default;
	}

	public Var ball(Var center,Var r,Var col)=>ball(center,r,col,((Var)8),((Var)5),Z);
	public Var ball(Var center,Var r,Var col,Var segments)=>ball(center,r,col,segments,((Var)5),Z);
	public Var ball(Var center,Var r,Var col,Var segments,Var rings)=>ball(center,r,col,segments,rings,Z);
	public Var ball(Var center,Var r,Var col,Var segments,Var rings,Var rot)
	{
		segments=toint(segments);rings=toint(rings);
		Var basis=Basis.from_euler(rot);
		if(T(soft_curves)&&refine>1.0){
			segments=ceili(segments*refine);
			rings=ceili(rings*refine);
		}
		Var last=A();
		Var before=A();
		Var size=(r.x+r.y+r.z)/3.0;
		for(long _j=0,_je=L(rings+1);_j<_je;_j++){
			Var j=_j;
			Var row=A();
			Var dirs=A();
			Var v=PI*tofloat(j)/rings-PI*0.5;
			for(long _i=0,_ie=L(segments+1);_i<_ie;_i++){
				Var i=_i;
				Var u=TAU*i/segments;
				Var n=Vec3(cos(u)*cos(v),sin(v),sin(u)*cos(v));
				row.append(center+basis*(r*n));
				dirs.append(((basis*(n/r))).normalized());
			}
			if(j>0){
				foreach(Var i2 in Iter(segments)){
					Var k=i2+1;
					Var x0=TAU*size*i2/segments;
					Var x1=TAU*size*k/segments;
					Var y0=size*(v-PI/rings);
					Var y1=size*v;
					Var points=A(last[i2],last[k],row[k],row[i2]);
					Var facing=A(before[i2],before[k],dirs[k],dirs[i2]);
					if(!T(soft_curves)){
						Var n2=((facing[0]+facing[1]+facing[2]+facing[3])).normalized();
						facing=A(n2,n2,n2,n2);
					}
					Var uv=A(Vec2(x0,-y0),Vec2(x1,-y0),Vec2(x1,-y1),Vec2(x0,-y1));
					if(j>1){
						foreach(Var q in Iter(A(0,1,2)))_vertex(points[q],facing[q],col,uv[q]);
					}
					if(j<rings){
						foreach(Var q2 in Iter(A(0,2,3)))_vertex(points[q2],facing[q2],col,uv[q2]);
					}
				}
			}
			last=row;
			before=dirs;
		}
		return default;
	}

	// Turned body from stacked ellipses.
	public Var hoops(Var centers,Var radii,Var palette)=>hoops(centers,radii,palette,((Var)10),((Var)0.0));
	public Var hoops(Var centers,Var radii,Var palette,Var sides)=>hoops(centers,radii,palette,sides,((Var)0.0));
	public Var hoops(Var centers,Var radii,Var palette,Var sides,Var phase)
	{
		sides=toint(sides);phase=tofloat(phase);
		Var count=(T(smooth)?ceili(sides*refine):sides);
		Var rings=A();
		Var dirs=A();
		foreach(Var j in Iter(centers.size())){
			Var low=maxi(j-1,0);
			Var high=mini(j+1,centers.size()-1);
			Var rise=maxf(0.0001,centers[high].y-centers[low].y);
			Var fall=(radii[low].x+radii[low].y-radii[high].x-radii[high].y)*0.5/rise;
			Var ring_=A();
			Var @out=A();
			foreach(Var i in Iter(count+1)){
				Var angle=TAU*i/count+phase;
				Var c=cos(angle);
				Var s=sin(angle);
				ring_.append(centers[j]+Vec3(c*radii[j].x,0,s*radii[j].y));
				@out.append(Vec3(c,fall,s).normalized());
			}
			rings.append(ring_);
			dirs.append(@out);
		}
		Var run=0.0;
		for(long _j2=1,_j2e=L(centers.size());_j2<_j2e;_j2++){
			Var j2=_j2;
			Var col=palette[mini(j2-1,palette.size()-1)];
			Var step=centers[j2-1].distance_to(centers[j2]);
			Var girth=TAU*maxf(radii[j2].x,radii[j2].y)/count;
			foreach(Var i2 in Iter(count)){
				Var a=rings[j2-1][i2];
				Var b=rings[j2-1][i2+1];
				Var c2=rings[j2][i2+1];
				Var d=rings[j2][i2];
				Var na=dirs[j2-1][i2];
				Var nb=dirs[j2-1][i2+1];
				Var nc=dirs[j2][i2+1];
				Var nd=dirs[j2][i2];
				if(!T(smooth)){
					na=((na+nb+nc+nd)).normalized();
					nb=na;
					nc=na;
					nd=na;
				}
				Var u=girth*i2;
				_vertex(a,na,col,Vec2(u,run));
				_vertex(b,nb,col,Vec2(u+girth,run));
				_vertex(c2,nc,col,Vec2(u+girth,run+step));
				_vertex(a,na,col,Vec2(u,run));
				_vertex(c2,nc,col,Vec2(u+girth,run+step));
				_vertex(d,nd,col,Vec2(u,run+step));
			}
			run+=step;
		}
		foreach(Var j3 in Iter(A(0,centers.size()-1))){
			foreach(Var i3 in Iter(count))tri(centers[j3],rings[j3][i3],rings[j3][i3+1],(j3==0?palette[0]:palette[-1]),UP*(j3==0?((Var)(-1)):((Var)1)));
		}
		return default;
	}

	public Var rope(Var a,Var b,Var r,Var sag,Var col)=>rope(a,b,r,sag,col,((Var)6));
	public Var rope(Var a,Var b,Var r,Var sag,Var col,Var steps)
	{
		r=tofloat(r);sag=tofloat(sag);steps=toint(steps);
		Var prev=a;
		Var run=0.0;
		Var count=(sag<0.02?steps:ceili(steps*maxf(1.0,refine)));
		for(long _i=1,_ie=L(count+1);_i<_ie;_i++){
			Var i=_i;
			Var t=tofloat(i)/count;
			Var next=a.lerp(b,t)-UP*(t*(1-t)*4*sag);
			tube(prev,next,r,r,col,5,false,0.0,Color.TRANSPARENT,run);
			run+=prev.distance_to(next);
			prev=next;
		}
		return default;
	}

	public Var ring(Var center,Var axis,Var r,Var thick,Var col)=>ring(center,axis,r,thick,col,((Var)12));
	public Var ring(Var center,Var axis,Var r,Var thick,Var col,Var sides)
	{
		r=tofloat(r);thick=tofloat(thick);sides=toint(sides);
		Var basis=_basis(axis);
		Var count=ceili(sides*refine);
		Var prev=center+basis.x*r;
		Var run=0.0;
		for(long _i=1,_ie=L(count+1);_i<_ie;_i++){
			Var i=_i;
			Var angle=TAU*i/count;
			Var pt=center+(basis.x*cos(angle)+basis.z*sin(angle))*r;
			tube(prev,pt,thick,thick,col,5,false,0.0,Color.TRANSPARENT,run);
			run+=prev.distance_to(pt);
			prev=pt;
		}
		return default;
	}

	public Var star(Var center,Var x,Var y,Var points,Var col)=>star(center,x,y,points,col,((Var)0.42));
	public Var star(Var center,Var x,Var y,Var points,Var col,Var ratio)
	{
		points=toint(points);ratio=tofloat(ratio);
		Var prev=center+y;
		for(long _j=1,_je=L(points*2+1);_j<_je;_j++){
			Var j=_j;
			Var t=j*PI/points;
			Var pos=center+(x*sin(t)+y*cos(t))*(j%2==1?ratio:((Var)1.0));
			tri(center,prev,pos,col,x.cross(y));
			prev=pos;
		}
		return default;
	}

	public Var plane_disc(Var origin,Var x,Var z,Var col)=>plane_disc(origin,x,z,col,((Var)16));
	public Var plane_disc(Var origin,Var x,Var z,Var col,Var sides)
	{
		sides=toint(sides);
		Var prev=origin+x;
		for(long _i=1,_ie=L(sides+1);_i<_ie;_i++){
			Var i=_i;
			Var angle=TAU*i/sides;
			Var p=origin+x*cos(angle)+z*sin(angle);
			tri(origin,prev,p,col,z.cross(x));
			prev=p;
		}
		return default;
	}

	public Var arrays()
	{
		Var arr=A();
		arr.resize(Mesh.ARRAY_MAX);
		arr[Mesh.ARRAY_VERTEX]=verts;
		arr[Mesh.ARRAY_NORMAL]=normals;
		arr[Mesh.ARRAY_COLOR]=colors;
		arr[Mesh.ARRAY_TEX_UV]=tex;
		return arr;
	}

	public static Var mesh_from(Var arr)=>mesh_from(arr,Nil);
	public static Var mesh_from(Var arr,Var material)
	{
		Var mesh_=(Var)new ArrayMesh();
		if(arr[Mesh.ARRAY_VERTEX].size()>0){
			mesh_.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arr);
			if(material!=Nil)mesh_.surface_set_material(0,material);
		}
		return mesh_;
	}

	public Var mesh()=>mesh(Nil);
	public Var mesh(Var material)
	{
		return mesh_from(arrays(),material);
	}

	public static Var matte()=>matte(((Var)false));
	public static Var matte(Var unlit)
	{
		unlit=tobool(unlit);
		Var m=(Var)new StandardMaterial3D();
		m.vertex_color_use_as_albedo=true;
		m.vertex_color_is_srgb=true;
		m.roughness=0.72;
		m.metallic_specular=0.35;
		m.cull_mode=BaseMaterial3D.CULL_DISABLED;
		if(T(unlit))m.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED;
		return m;
	}

	public static Var render(Var parent,Var geometry,Var label)=>render(parent,geometry,label,((Var)true));
	public static Var render(Var parent,Var geometry,Var label,Var shadow)
	{
		shadow=tobool(shadow);
		Var obj=(Var)new MeshInstance3D();
		obj.name_=label;
		obj.mesh_=geometry;
		if(!T(shadow))obj.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF;
		parent.add_child(obj);
		return obj;
	}
}
}
