using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using TidesRuntime;
using Unity.Collections;
using UnityEngine.Rendering;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Unity mesh of one mesh of the game. Every surface becomes a part with its own corners.</summary>
public sealed class Form
{
	[StructLayout(LayoutKind.Sequential)]
	struct Corner { public F3 at, normal; public uint color; public F2 uv, uv2; }
	[StructLayout(LayoutKind.Sequential)]
	struct Limb { public F4 bone; public F4 weight; }
	static readonly VertexAttributeDescriptor[] solid = {
		new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
		new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2) };
	static readonly VertexAttributeDescriptor[] limbs = {
		solid[0], solid[1], solid[2], solid[3], solid[4],
		new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4, 1), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float32, 4, 1) };
	const MeshUpdateFlags quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

	public readonly Mesh of;
	public U.Mesh mesh;
	public U.Bounds box;
	public int parts;
	public long triangles;
	public readonly List<Body> users = new List<Body>();
	int version = -1;
	long bytes;
	int[] line = new int[0];

	Form(Mesh m) { of = m; }
	~Form() { Attic.Leave(mesh); Interlocked.Add(ref Attic.Bytes, -bytes); }
	public static Form For(Mesh m)
	{
		var f = m.body as Form;
		if (f == null) { f = new Form(m); m.body = f; }
		f.Fresh();
		return f;
	}
	static uint Byte(float f) => f <= 0 ? 0u : f >= 1 ? 255u : (uint)(f * 255 + .5f);
	/// <summary>Sends the corners to the graphics card when they changed.</summary>
	public void Fresh()
	{
		var list = of.Parts;
		if (version == of.Version && mesh) return;
		version = of.Version;
		if (!mesh)
		{
			mesh = Attic.Keep(new U.Mesh { name = of.resource_name.Str });
			if (of.Lively) mesh.MarkDynamic();
		}
		parts = list.Count;
		triangles = 0;
		int corners = 0, points = 0;
		bool wide = false, bones = false;
		foreach (var s in list)
		{
			corners += s.count;
			points += Count(s);
			wide |= s.count > 65535;
			bones |= s.bones != null;
		}
		long size = corners * (long)(bones ? 76 : 44) + points * (wide ? 4L : 2L);
		Interlocked.Add(ref Attic.Bytes, size - bytes);
		bytes = size;
		if (corners == 0) { mesh.Clear(); parts = 0; return; }
		var v = new NativeArray<Corner>(corners, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
		var x = new NativeArray<uint>(wide ? points : 0, Allocator.Temp);
		var y = new NativeArray<ushort>(wide ? 0 : points, Allocator.Temp);
		var l = new NativeArray<Limb>(bones ? corners : 0, Allocator.Temp);
		var cuts = new SubMeshDescriptor[parts];
		int c0 = 0, p0 = 0;
		for (int k = 0; k < parts; k++)
		{
			var s = list[k];
			F3[] at = s.points, normal = s.normals;
			F4[] color = s.colors;
			F2[] uv = s.uv, uv2 = s.uv2;
			for (int i = 0; i < s.count; i++)
			{
				var o = new Corner { at = at[i], normal = normal != null ? normal[i] : new F3(0, 1, 0), color = 0xFFFFFFFF };
				if (color != null) { var c = color[i]; o.color = Byte(c.x) | Byte(c.y) << 8 | Byte(c.z) << 16 | Byte(c.w) << 24; }
				if (uv != null) o.uv = uv[i];
				if (uv2 != null) o.uv2 = uv2[i];
				v[c0 + i] = o;
			}
			if (s.bones != null)
				for (int i = 0; i < s.count; i++)
				{
					int q = i * 4;
					l[c0 + i] = new Limb { bone = new F4(s.bones[q], s.bones[q + 1], s.bones[q + 2], s.bones[q + 3]), weight = new F4(s.weights[q], s.weights[q + 1], s.weights[q + 2], s.weights[q + 3]) };
				}
			int n = Count(s);
			var index = Indices(s, n);
			if (wide) for (int i = 0; i < n; i++) x[p0 + i] = (uint)index[i];
			else for (int i = 0; i < n; i++) y[p0 + i] = (ushort)index[i];
			var topology = s.kind == Mesh.PRIMITIVE_LINES ? U.MeshTopology.Lines : s.kind == Mesh.PRIMITIVE_LINE_STRIP ? U.MeshTopology.LineStrip : s.kind == Mesh.PRIMITIVE_POINTS ? U.MeshTopology.Points : U.MeshTopology.Triangles;
			if (topology == U.MeshTopology.Triangles) triangles += n / 3;
			cuts[k] = new SubMeshDescriptor(p0, n, topology) { baseVertex = c0, firstVertex = c0, vertexCount = s.count };
			c0 += s.count;
			p0 += n;
		}
		var b = of.get_aabb().M;
		box = new U.Bounds(new U.Vector3(b[0] + b[3] / 2, b[1] + b[4] / 2, b[2] + b[5] / 2), new U.Vector3(b[3], b[4], b[5]));
		for (int k = 0; k < parts; k++) cuts[k].bounds = box;
		mesh.SetVertexBufferParams(corners, bones ? limbs : solid);
		mesh.SetVertexBufferData(v, 0, 0, corners, 0, quiet);
		if (bones) mesh.SetVertexBufferData(l, 0, 0, corners, 1, quiet);
		mesh.SetIndexBufferParams(points, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
		if (wide) mesh.SetIndexBufferData(x, 0, 0, points, quiet); else mesh.SetIndexBufferData(y, 0, 0, points, quiet);
		mesh.SetSubMeshes(cuts, quiet);
		mesh.bounds = box;
		v.Dispose(); x.Dispose(); y.Dispose(); l.Dispose();
		if (!of.Lively) mesh.UploadMeshData(false);
	}
	static int Count(Surface s)
	{
		int n = s.index != null ? s.corners : s.count;
		return s.kind == Mesh.PRIMITIVE_TRIANGLE_STRIP ? Math.Max(0, n - 2) * 3 : n;
	}
	int[] Indices(Surface s, int n)
	{
		bool strip = s.kind == Mesh.PRIMITIVE_TRIANGLE_STRIP;
		if (s.index != null && !strip) return s.index;
		if (strip)
		{
			var r = new int[n];
			for (int i = 0; i < n / 3; i++)
			{
				int a = i, b = i + 1 + (i & 1), c = i + 2 - (i & 1);
				r[i * 3] = s.index != null ? s.index[a] : a; r[i * 3 + 1] = s.index != null ? s.index[b] : b; r[i * 3 + 2] = s.index != null ? s.index[c] : c;
			}
			return r;
		}
		if (line.Length < n) { line = new int[Math.Max(n, line.Length * 2)]; for (int i = 0; i < line.Length; i++) line[i] = i; }
		return line;
	}
}
}
