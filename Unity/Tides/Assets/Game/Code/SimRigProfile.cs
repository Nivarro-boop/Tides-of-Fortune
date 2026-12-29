#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class SimRigProfile : RefCounted
{
	public static Var B=>script(typeof(SimBook));
	public static readonly Var MASS=A(1550.0,3300.0,5950.0,16400.0,16400.0,28400.0);
	public static readonly Var AREA=A(42.0,82.0,142.0,212.0,312.0,465.0);
	public static readonly Var DRAFT=A(0.49,0.65,0.80,0.94,1.15,1.41);
	public static readonly Var MASTS=A(A(-0.09),A(-0.078),A(-0.20,0.103),A(-0.22,0.092),A(-0.264,0.0,0.262),A(-0.26,0.0,0.265));
	// Anteil, Druckpunkt z/L, Höhe/L, Rahsegel, min/max Schotwinkel, CL-Faktor, CD0, CD90
	public static readonly Var BRIG=A(A(0.33,-0.22,0.41,true,54.0,126.0,2.55,0.085,1.43),A(0.39,0.092,0.45,true,54.0,126.0,2.65,0.08,1.48),A(0.14,-0.36,0.26,false,8.0,82.0,3.1,0.055,1.13),A(0.14,0.30,0.25,false,8.0,77.0,3.0,0.06,1.20));
	// Schoner: Gaffelbäume kommen nicht ganz mittschiffs (min. 19°), vor dem Wind fast querab (86°). Rigg 88 % der Nennfläche.
	public static readonly Var SCHOONER=A(A(0.265,-0.14,0.37,false,19.0,86.0,3.15,0.052,1.20),A(0.35,0.15,0.42,false,19.0,86.0,3.12,0.05,1.18),A(0.165,-0.38,0.27,false,15.0,85.0,3.0,0.055,1.15),A(0.10,0.31,0.25,false,16.0,84.0,3.0,0.06,1.20));
	public static readonly Var NAMES=A("Fock","Groß","Klüver","Gaffel","Alle");

	public SimRigProfile()
	{
	}
	public static SimRigProfile New()=>new SimRigProfile();

	public static Var make(Var h)
	{
		h=toint(h);
		Var sails=A();
		Var specs=(h==2?SCHOONER:BRIG);
		for(long _j=0,_je=4;_j<_je;_j++){
			Var j=_j;
			Var v=specs[j];
			Var share=(h<2?((h==0?A(0.0,0.78,0.0,0.22):A(0.0,0.62,0.22,0.16)))[j]:v[0]);
			Var z=(h<2&&j==1?MASTS[h][0]:v[1]);
			sails.append(D("area",AREA[h]*share,"z",z*SimBook.LENGTH[h],"height",v[2]*SimBook.LENGTH[h],"square",v[3],"lo",deg_to_rad(v[4]),"hi",deg_to_rad(v[5]),"cl",v[6],"cd",v[7],"stall",v[8]));
		}
		return D("kind",h,"length",SimBook.LENGTH[h],"width",SimBook.WIDTH[h],"mass",MASS[h],"draft",DRAFT[h],"rudder",AREA[h]*0.016,"sails",sails,"rode",24.0+h*4,"drag",AREA[h]*0.43);
	}
}
}
