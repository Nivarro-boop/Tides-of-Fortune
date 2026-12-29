using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TidesRuntime;
using UnityEngine.Rendering;
using GraphicsBuffer = UnityEngine.GraphicsBuffer;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Draws menus and gauges over the finished picture.</summary>
public sealed class Flatland
{
	[StructLayout(LayoutKind.Sequential)]
	struct Corner { public float x, y, u, v; public uint tint, item; }
	[StructLayout(LayoutKind.Sequential)]
	struct Item { public U.Vector4 place, tint, clip; }
	struct Run { public int from, count, pass; public U.Material skin; public U.Texture inner; }
	readonly Painter painter;
	readonly U.Material ink;
	U.Texture2D letters;
	int version = -1;
	Corner[] corners = new Corner[16384];
	Item[] items = new Item[512];
	GraphicsBuffer cornerBuffer, itemBuffer;
	readonly List<Run> runs = new List<Run>();
	readonly Dictionary<ShaderMaterial, U.Material> skins = new Dictionary<ShaderMaterial, U.Material>();
	static readonly int from = U.Shader.PropertyToID("_From"), inner = U.Shader.PropertyToID("_Inner");
	const int INK = 0, VEIL = 1, MENU = 2, INNER = 3;

	public Flatland(Painter p) { painter = p; ink = new U.Material(Shelf.Program("Flat")) { hideFlags = U.HideFlags.HideAndDontSave }; }
	public void Dispose() { cornerBuffer?.Dispose(); itemBuffer?.Dispose(); cornerBuffer = itemBuffer = null; Bodies.Drop(ink); Bodies.Drop(letters); foreach (var m in skins.Values) Bodies.Drop(m); skins.Clear(); }

	public void Letters()
	{
		if (!letters) { letters = new U.Texture2D(Atlas.Size, Atlas.Size, U.TextureFormat.R8, false, true) { hideFlags = U.HideFlags.HideAndDontSave, filterMode = U.FilterMode.Bilinear, wrapMode = U.TextureWrapMode.Clamp }; version = -1; }
		if (version != Atlas.Version) { version = Atlas.Version; letters.SetPixelData(Atlas.Pixels, 0); letters.Apply(false, false); }
		U.Shader.SetGlobalTexture("_Letters", letters);
	}
	public void Draw(CommandBuffer cmd, Viewport v, U.RenderTexture on)
	{
		var all = Host.Elements(v);
		Letters();
		if (all.Count == 0) return;
		if (items.Length < all.Count) items = new Item[all.Count * 2];
		runs.Clear();
		int n = 0;
		for (int i = 0; i < all.Count; i++)
		{
			var e = all[i];
			items[i] = new Item
			{
				place = new U.Vector4(e.x, e.y, e.sx, e.sy), tint = new U.Vector4(e.tint[0], e.tint[1], e.tint[2], e.tint[3]),
				clip = e.clip == null ? new U.Vector4(-1e6f, -1e6f, 1e6f, 1e6f) : new U.Vector4(e.clip[0], e.clip[1], e.clip[2], e.clip[3])
			};
			int pass = INK;
			U.Material skin = ink;
			U.Texture seen = null;
			if (e.item is SubViewportContainer box) { var w = box.Inner; if (w == null) continue; pass = INNER; seen = painter.PictureOf(w); }
			else if (e.item.material.O_ is ShaderMaterial m) { pass = ((Resource)m.shader.O_).resource_path.Str.EndsWith("veil.shader", StringComparison.Ordinal) ? VEIL : MENU; skin = Skin(m); }
			int need = pass == INK ? e.pen.Tn : 6;
			if (n + need > corners.Length) Array.Resize(ref corners, Math.Max(corners.Length * 2, n + need));
			if (runs.Count == 0 || pass != INK || runs[runs.Count - 1].pass != INK) runs.Add(new Run { from = n, pass = pass, skin = skin, inner = seen });
			if (pass == INK)
			{
				var p = e.pen;
				var t = p.T;
				var q = p.V;
				for (int k = 0; k < need; k++) { ref var c = ref q[t[k]]; corners[n + k] = new Corner { x = c.x, y = c.y, u = c.u, v = c.v, tint = c.tint, item = (uint)i }; }
			}
			else
			{
				Var size = ((Control)e.item).size;
				for (int k = 0; k < 6; k++)
				{
					float x = k == 1 || k == 2 || k == 4 ? 1 : 0, y = k == 2 || k == 4 || k == 5 ? 1 : 0;
					corners[n + k] = new Corner { x = x * size.X_, y = y * size.Y_, u = x, v = y, tint = 0xFFFFFFFF, item = (uint)i };
				}
			}
			n += need;
			var r = runs[runs.Count - 1]; r.count = n - r.from; runs[runs.Count - 1] = r;
		}
		if (n == 0) return;
		if (cornerBuffer == null || cornerBuffer.count < n) { cornerBuffer?.Dispose(); cornerBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, corners.Length, 24); }
		if (itemBuffer == null || itemBuffer.count < all.Count) { itemBuffer?.Dispose(); itemBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, items.Length, 48); }
		cornerBuffer.SetData(corners, 0, 0, n);
		itemBuffer.SetData(items, 0, 0, all.Count);
		cmd.SetRenderTarget(on, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
		cmd.SetGlobalVector("_FlatScreen", new U.Vector4(on.width, on.height, 1f / on.width, 1f / on.height));
		cmd.SetGlobalBuffer("_Corners", cornerBuffer);
		cmd.SetGlobalBuffer("_Items", itemBuffer);
		foreach (var r in runs)
		{
			if (r.count == 0) continue;
			cmd.SetGlobalInt("_FirstCorner", r.from);
			if (r.inner) cmd.SetGlobalTexture(inner, r.inner);
			cmd.DrawProcedural(U.Matrix4x4.identity, r.skin, r.pass, U.MeshTopology.Triangles, r.count, 1);
		}
	}
	U.Material Skin(ShaderMaterial m)
	{
		if (!skins.TryGetValue(m, out var u) || !u)
		{
			skins[m] = u = new U.Material(ink) { hideFlags = U.HideFlags.HideAndDontSave };
			Defaults.Give(u, ((Resource)m.shader.O_).resource_path.Str.EndsWith("veil.shader", StringComparison.Ordinal) ? "Veil" : "Menu");
		}
		foreach (var p in m.Values)
			if (p.Value.K_ == Var.COLOR || p.Value.K_ == Var.VEC4) u.SetVector(Dress.Id(p.Key), new U.Vector4(p.Value.X_, p.Value.Y_, p.Value.Z_, p.Value.W_));
			else if (p.Value.K_ != Var.NIL) u.SetFloat(Dress.Id(p.Key), p.Value.S);
		return u;
	}
}
}
