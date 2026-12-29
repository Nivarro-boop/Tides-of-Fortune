#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class UiSurface : Control
{
	public Var painter=callable();

	public UiSurface()
	{
		hooks|=Hook.draw;
	}
	public static UiSurface New()=>new UiSurface();

	public override Var _draw()
	{
		if(T(painter.is_valid()))painter.call(Me);
		return default;
	}
}
}
