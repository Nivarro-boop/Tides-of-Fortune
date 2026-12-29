#pragma warning disable
using System.Collections.Generic;
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
/// <summary>Was der Außenkamera an Land die Sicht nimmt: Häuser, Buden, Türme und große Felsen. Rechnet mit den Dreiecken der einfachen Modelle.</summary>
public sealed class WorldSight : RefCounted
{
	// Dreiecke eines Modells, sortiert in einen Baum aus Quadern. count 0: Knoten mit zwei Kindern, das erste folgt direkt, right zeigt auf das zweite.
	sealed class Shape
	{
		public float[] v,box;
		public int[] first,count,right;
		public int used;
	}
	// Ein aufgestelltes Modell: Umrechnung von der Welt ins Modell, Mitte und Umkreis im Grundriss.
	sealed class Solid{public Var node;public Shape shape;public double[] b=new double[9];public double x,y,z,mx,mz,r;}

	// Kleineres nimmt niemandem die Sicht. Modelle ohne einfache Fassung sind nur bis zu dieser Zahl an Dreiecken erlaubt.
	const double TALL=1.7,WIDE=0.8;
	const int MOST=13000;
	// Abstand des Auges zur Wand dahinter und zu den Seiten.
	const double GAP=0.42;
	// Unter dem Anteil TIGHT sinkt das Auge aus der Höhe über Kopf bis auf Augenhöhe der Figur. Dort ist immer Platz.
	public const double TIGHT=0.14,CROWN=0.65;
	readonly Dictionary<object,Shape> shapes=new Dictionary<object,Shape>();
	readonly List<Solid> solids=new List<Solid>();
	readonly List<Solid> near=new List<Solid>();
	readonly int[] stack=new int[64];
	bool ahead;
	double ax,az;
	int full=600;

	public static WorldSight New()=>new WorldSight();

	public int count=>solids.Count;

	/// Vergisst Modelle, deren Knoten es nicht mehr gibt. Sonst bliebe eine verlassene Insel im Speicher, bis wieder jemand an Land geht.
	public void Sweep()
	{
		solids.RemoveAll(s=>!T(is_instance_valid(s.node)));
		near.Clear();
		full=System.Math.Max(600,solids.Count*2);
	}

	/// Merkt sich ein Modell, solange sein Knoten besteht und sichtbar ist.
	public void Add(Var node,Var mesh,Var place)
	{
		if(mesh==Nil)return;
		if(solids.Count>=full)Sweep();
		if(!shapes.TryGetValue(mesh.O_,out Shape shape))shapes[mesh.O_]=shape=Read(mesh);
		if(shape==null)return;
		var h=shape.box;
		Var a=place.basis,o=place.origin_;
		double[] c={a.x.x.R,a.y.x.R,a.z.x.R,a.x.y.R,a.y.y.R,a.z.y.R,a.x.z.R,a.y.z.R,a.z.z.R};
		double grow=System.Math.Sqrt(c[0]*c[0]+c[3]*c[3]+c[6]*c[6]),lx=h[3]-h[0],lz=h[5]-h[2];
		if((h[4]-h[1])*System.Math.Sqrt(c[1]*c[1]+c[4]*c[4]+c[7]*c[7])<TALL||System.Math.Min(lx,lz)*grow<WIDE)return;
		double d=c[0]*(c[4]*c[8]-c[5]*c[7])-c[1]*(c[3]*c[8]-c[5]*c[6])+c[2]*(c[3]*c[7]-c[4]*c[6]);
		if(System.Math.Abs(d)<1e-9)return;
		var s=new Solid{node=node,shape=shape,x=o.x.R,y=o.y.R,z=o.z.R};
		s.b[0]=(c[4]*c[8]-c[5]*c[7])/d;s.b[1]=(c[2]*c[7]-c[1]*c[8])/d;s.b[2]=(c[1]*c[5]-c[2]*c[4])/d;
		s.b[3]=(c[5]*c[6]-c[3]*c[8])/d;s.b[4]=(c[0]*c[8]-c[2]*c[6])/d;s.b[5]=(c[2]*c[3]-c[0]*c[5])/d;
		s.b[6]=(c[3]*c[7]-c[4]*c[6])/d;s.b[7]=(c[1]*c[6]-c[0]*c[7])/d;s.b[8]=(c[0]*c[4]-c[1]*c[3])/d;
		double ux=(h[0]+h[3])/2,uz=(h[2]+h[5])/2;
		s.mx=s.x+c[0]*ux+c[2]*uz;
		s.mz=s.z+c[6]*ux+c[8]*uz;
		s.r=grow*System.Math.Sqrt(lx*lx+lz*lz)/2;
		solids.Add(s);
	}

	static Shape Read(Var mesh)
	{
		var v=new List<float>();
		foreach(Var i in Iter(mesh.get_surface_count())){
			Var arrays=mesh.surface_get_arrays(i),points=arrays[Mesh.ARRAY_VERTEX],index=arrays[Mesh.ARRAY_INDEX];
			bool plain=index==Nil||T(index.is_empty());
			long n=plain?points.size().I:index.size().I;
			if(v.Count/9+n/3>MOST)return null;
			for(long k=0;k<n;k++){
				Var p=points[plain?(Var)k:index[k]];
				v.Add((float)p.x.R);v.Add((float)p.y.R);v.Add((float)p.z.R);
			}
		}
		int all=v.Count/9;
		if(all==0)return null;
		var raw=v.ToArray();
		var order=new int[all];
		for(int i=0;i<all;i++)order[i]=i;
		int room=all*2+1;
		var s=new Shape{box=new float[room*6],first=new int[room],count=new int[room],right=new int[room]};
		Split(s,raw,order,0,all);
		s.v=new float[all*9];
		for(int i=0;i<all;i++)System.Array.Copy(raw,order[i]*9,s.v,i*9,9);
		return s;
	}

	static int Split(Shape s,float[] v,int[] order,int from,int n)
	{
		int at=s.used++,o=at*6;
		for(int k=0;k<3;k++){
			float lo=float.MaxValue,hi=float.MinValue;
			for(int i=from;i<from+n;i++)for(int j=0;j<9;j+=3){
				float q=v[order[i]*9+j+k];
				if(q<lo)lo=q;
				if(q>hi)hi=q;
			}
			s.box[o+k]=lo;
			s.box[o+3+k]=hi;
		}
		s.first[at]=from;
		s.count[at]=n;
		if(n<=4)return at;
		int axis=0;
		for(int k=1;k<3;k++)if(s.box[o+3+k]-s.box[o+k]>s.box[o+3+axis]-s.box[o+axis])axis=k;
		var key=new float[n];
		for(int i=0;i<n;i++){
			int t=order[from+i]*9+axis;
			key[i]=v[t]+v[t+3]+v[t+6];
		}
		var part=new int[n];
		System.Array.Copy(order,from,part,0,n);
		System.Array.Sort(key,part);
		System.Array.Copy(part,0,order,from,n);
		s.count[at]=0;
		Split(s,v,order,from,n/2);
		s.right[at]=Split(s,v,order,from+n/2,n-n/2);
		return at;
	}

	/// Höhe des Auges über der Brust der Figur, wenn der Ausleger auf den Anteil c verkürzt ist. In engen Gassen bleibt es
	/// über Kopf, erst dicht an einer Wand sinkt es unter Vordach und Traufe.
	public static double Lift(double height,double c)
	{
		double low=System.Math.Min(4.4,height),up=low+(height-low)*c;
		return c>=TIGHT||up<CROWN?up:CROWN+(up-CROWN)*c/TIGHT;
	}

	/// Wie weit der Ausleger der Kamera reicht, 1 = ganz. Er führt waagerecht span Meter in Richtung back und height Meter nach oben.
	/// lead ist der Weg, den die Figur gleich zurücklegt: Auch von dort soll sie zu sehen sein.
	public double Reach(Var center,Var back,double span,double height,Var lead)
	{
		double x=center.x.R,y=center.y.R,z=center.z.R,bx=back.x.R,bz=back.y.R,lx=lead.x.R,lz=lead.y.R;
		Gather(x,z,span+1.0+System.Math.Sqrt(lx*lx+lz*lz));
		if(near.Count==0)return 1.0;
		ahead=lx*lx+lz*lz>0.01&&!Hit(x,y,z,x+lx*1.4,y,z+lz*1.4);
		ax=lx;
		az=lz;
		if(Clear(x,y,z,bx,bz,span,height,1.0))return 1.0;
		double shut=1.0,open=-1.0;
		for(double c=0.94;c>0.01;c-=c>TIGHT?0.06:0.02){
			if(Clear(x,y,z,bx,bz,span,height,c)){open=c;break;}
			shut=c;
		}
		if(open<0.0)return 0.0;
		for(int i=0;i<3;i++){
			double half=(open+shut)/2;
			if(Clear(x,y,z,bx,bz,span,height,half))open=half;
			else shut=half;
		}
		return open;
	}

	bool Clear(double x,double y,double z,double bx,double bz,double span,double height,double c)=>Free(x,y,z,bx,bz,span,height,c)&&(!ahead||Free(x+ax,y,z+az,bx,bz,span,height,c));

	void Gather(double x,double z,double reach)
	{
		near.Clear();
		for(int i=solids.Count-1;i>=0;i--){
			var s=solids[i];
			double dx=s.mx-x,dz=s.mz-z,r=s.r+reach;
			if(dx*dx+dz*dz>r*r)continue;
			if(!T(is_instance_valid(s.node))){solids.RemoveAt(i);continue;}
			if(T(s.node.is_visible_in_tree()))near.Add(s);
		}
	}

	// Vier Strahlen vom Auge zu Brust, Kopf und beiden Schultern. Ein Pfosten oder Seil trifft nur einen davon und hält die
	// Kamera nicht auf. Dicht vor und hinter dem Auge darf gar nichts sein.
	bool Free(double x,double y,double z,double bx,double bz,double span,double height,double c)
	{
		double gap=System.Math.Min(GAP,0.12+span*c*0.2),flat=span*c,up=Lift(height,c),ex=x+bx*flat,ey=y+up,ez=z+bz*flat;
		double far=System.Math.Sqrt(flat*flat+up*up),near=System.Math.Min(1.0,0.7/System.Math.Max(0.1,far));
		if(Hit(ex-bx*flat*near,ey-up*near,ez-bz*flat*near,ex+bx*gap,ey+0.1,ez+bz*gap)||Hit(ex-bz*gap,ey,ez+bx*gap,ex+bz*gap,ey,ez-bx*gap))return false;
		int hits=Hit(x,y,z,ex,ey,ez)?1:0;
		if(Hit(x,y+0.6,z,ex,ey+0.1,ez))hits++;
		for(int side=-1;side<=1&&hits<2;side+=2)if(Hit(x-bz*0.24*side,y+0.2,z+bx*0.24*side,ex-bz*gap*side,ey,ez+bx*gap*side))hits++;
		return hits<2;
	}

	// Steht etwas zwischen a und b?
	bool Hit(double ax,double ay,double az,double bx,double by,double bz)
	{
		foreach(var s in near){
			double px=ax-s.x,py=ay-s.y,pz=az-s.z,qx=bx-s.x,qy=by-s.y,qz=bz-s.z;
			var b=s.b;
			double ox=b[0]*px+b[1]*py+b[2]*pz,oy=b[3]*px+b[4]*py+b[5]*pz,oz=b[6]*px+b[7]*py+b[8]*pz;
			if(Blocks(s.shape,ox,oy,oz,b[0]*qx+b[1]*qy+b[2]*qz-ox,b[3]*qx+b[4]*qy+b[5]*qz-oy,b[6]*qx+b[7]*qy+b[8]*qz-oz))return true;
		}
		return false;
	}

	bool Blocks(Shape s,double ox,double oy,double oz,double dx,double dy,double dz)
	{
		var v=s.v;
		int top=0;
		stack[top++]=0;
		while(top>0){
			int at=stack[--top],q=at*6;
			double t0=0,t1=1;
			if(!Slab(ox,dx,s.box[q],s.box[q+3],ref t0,ref t1)||!Slab(oy,dy,s.box[q+1],s.box[q+4],ref t0,ref t1)||!Slab(oz,dz,s.box[q+2],s.box[q+5],ref t0,ref t1))continue;
			if(s.count[at]==0){
				stack[top++]=s.right[at];
				stack[top++]=at+1;
				continue;
			}
			for(int i=s.first[at]*9,end=i+s.count[at]*9;i<end;i+=9){
				double e1x=v[i+3]-v[i],e1y=v[i+4]-v[i+1],e1z=v[i+5]-v[i+2],e2x=v[i+6]-v[i],e2y=v[i+7]-v[i+1],e2z=v[i+8]-v[i+2];
				double hx=dy*e2z-dz*e2y,hy=dz*e2x-dx*e2z,hz=dx*e2y-dy*e2x,det=e1x*hx+e1y*hy+e1z*hz;
				if(det>-1e-12&&det<1e-12)continue;
				double f=1/det,sx=ox-v[i],sy=oy-v[i+1],sz=oz-v[i+2],u=f*(sx*hx+sy*hy+sz*hz);
				if(u<0||u>1)continue;
				double kx=sy*e1z-sz*e1y,ky=sz*e1x-sx*e1z,kz=sx*e1y-sy*e1x,w=f*(dx*kx+dy*ky+dz*kz);
				if(w<0||u+w>1)continue;
				double t=f*(e2x*kx+e2y*ky+e2z*kz);
				if(t>1e-6&&t<=1)return true;
			}
		}
		return false;
	}

	static bool Slab(double o,double d,double lo,double hi,ref double t0,ref double t1)
	{
		if(d>-1e-9&&d<1e-9)return o>=lo&&o<=hi;
		double u=(lo-o)/d,w=(hi-o)/d;
		if(u>w){double k=u;u=w;w=k;}
		if(u>t0)t0=u;
		if(w<t1)t1=w;
		return t0<=t1;
	}
}
}
