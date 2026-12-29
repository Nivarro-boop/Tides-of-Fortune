using System.Collections.Generic;

namespace TidesRuntime
{
/// <summary>One frame of the game in the right order. Used by the Unity player and by the console program.</summary>
public static class Host
{
	/// <summary>Flat elements to draw in this frame, back to front.</summary>
	public static List<CanvasItem> Flat = new List<CanvasItem>();
	public static void Frame(SceneTree tree, double dt)
	{
		Input.Flush();
		Engine.Clock += dt;
		tree.Step(dt);
		if (tree.Ended) return;
		if (tree.root.O_ is Viewport v) { v.Rest(dt); Flat = v.Paint(); }
		((Signal)RenderingServer.frame_pre_draw.O_).emit();
		Stage.Flush();
	}
	/// <summary>Triangles of one flat element with its place in pixels and its tint.</summary>
	public struct Element { public Pen pen; public CanvasItem item; public float x, y, sx, sy; public float[] tint; /* left, top, right, bottom in pixels or null */ public float[] clip; }
	/// <summary>What a viewport shows on top of its world, back to front.</summary>
	public static List<Element> Elements(Viewport v)
	{
		var r = new List<Element>();
		float s = v.Stretch;
		foreach (var c in v.Paint())
		{
			if (c.pen.Tn == 0 && !(c is SubViewportContainer)) continue;
			c.Whole(out var a, out var g);
			r.Add(new Element { pen = c.pen, item = c, x = a.x * s, y = a.y * s, sx = g.x * s, sy = g.y * s, tint = c.Tint(), clip = c.Clip(s) });
		}
		return r;
	}
	/// <summary>Told after the picture is finished.</summary>
	public static void Shown() { ((Signal)RenderingServer.frame_post_draw.O_).emit(); Late.Run(); }
}
}
