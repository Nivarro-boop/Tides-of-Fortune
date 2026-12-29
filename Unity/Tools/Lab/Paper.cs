using System;
using System.IO;
using System.IO.Compression;
using TidesRuntime;

/// Draws the flat elements in software, for pictures in tests without a graphics card.
sealed class Paper : Backend
{
	public static void Install()
	{
		Stage.At = new Paper();
		Image.ToPng = Png;
	}
	static uint[] table;
	static uint Crc(byte[] b, int n)
	{
		if (table == null) { table = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; table[i] = c; } }
		uint r = 0xFFFFFFFF;
		for (int i = 0; i < n; i++) r = table[(r ^ b[i]) & 255] ^ r >> 8;
		return ~r;
	}
	static byte[] Png(Image m)
	{
		int w = (int)m.get_width().I, h = (int)m.get_height().I;
		var o = new MemoryStream();
		void Put(uint v) { o.WriteByte((byte)(v >> 24)); o.WriteByte((byte)(v >> 16)); o.WriteByte((byte)(v >> 8)); o.WriteByte((byte)v); }
		void Part(string name, byte[] d) { Put((uint)d.Length); var b = new byte[d.Length + 4]; for (int i = 0; i < 4; i++) b[i] = (byte)name[i]; d.CopyTo(b, 4); o.Write(b); Put(Crc(b, b.Length)); }
		o.Write(new byte[] { 0x89, 80, 78, 71, 13, 10, 26, 10 });
		Part("IHDR", new byte[] { (byte)(w >> 24), (byte)(w >> 16), (byte)(w >> 8), (byte)w, (byte)(h >> 24), (byte)(h >> 16), (byte)(h >> 8), (byte)h, 8, 6, 0, 0, 0 });
		var z = new MemoryStream();
		var px = m.Pixels();
		using (var s = new ZLibStream(z, CompressionLevel.Fastest, true)) for (int y = 0; y < h; y++) { s.WriteByte(0); s.Write(px, y * w * 4, w * 4); }
		Part("IDAT", z.ToArray());
		Part("IEND", new byte[0]);
		return o.ToArray();
	}
	public override Var Snapshot(Viewport v)
	{
		var size = v.get_texture().get_size();
		int w = (int)size.x.R, h = (int)size.y.R;
		var c = new float[w * h * 3];
		for (int i = 0; i < w * h; i++) { c[i * 3] = .20f; c[i * 3 + 1] = .33f; c[i * 3 + 2] = .40f; }
		foreach (var e in Host.Elements(v)) if (!e.item.material.Ok) Draw(e, c, w, h);
		var b = new byte[w * h * 4];
		for (int i = 0; i < w * h; i++) { for (int k = 0; k < 3; k++) b[i * 4 + k] = (byte)(Math.Clamp(c[i * 3 + k], 0, 1) * 255 + .5f); b[i * 4 + 3] = 255; }
		return new Image(w, h, b);
	}
	static void Draw(Host.Element e, float[] c, int w, int h)
	{
		var p = e.pen;
		for (int t = 0; t + 2 < p.Tn; t += 3)
		{
			var a = p.V[p.T[t]]; var b = p.V[p.T[t + 1]]; var d = p.V[p.T[t + 2]];
			float ax = e.x + a.x * e.sx, ay = e.y + a.y * e.sy, bx = e.x + b.x * e.sx, by = e.y + b.y * e.sy, dx = e.x + d.x * e.sx, dy = e.y + d.y * e.sy;
			float area = (bx - ax) * (dy - ay) - (by - ay) * (dx - ax);
			if (Math.Abs(area) < 1e-6f) continue;
			int x0 = Math.Max(0, (int)MathF.Floor(Math.Min(ax, Math.Min(bx, dx)))), x1 = Math.Min(w - 1, (int)MathF.Ceiling(Math.Max(ax, Math.Max(bx, dx)))), y0 = Math.Max(0, (int)MathF.Floor(Math.Min(ay, Math.Min(by, dy)))), y1 = Math.Min(h - 1, (int)MathF.Ceiling(Math.Max(ay, Math.Max(by, dy))));
			if (e.clip != null) { x0 = Math.Max(x0, (int)e.clip[0]); y0 = Math.Max(y0, (int)e.clip[1]); x1 = Math.Min(x1, (int)e.clip[2] - 1); y1 = Math.Min(y1, (int)e.clip[3] - 1); }
			for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
			{
				float px = x + .5f, py = y + .5f;
				float u = ((bx - px) * (dy - py) - (by - py) * (dx - px)) / area, v = ((dx - px) * (ay - py) - (dy - py) * (ax - px)) / area, q = 1 - u - v;
				if (u < 0 || v < 0 || q < 0) continue;
				// Points on a shared edge belong to one triangle only.
				if (u == 0 && Edge(bx, by, dx, dy, area) || v == 0 && Edge(dx, dy, ax, ay, area) || q == 0 && Edge(ax, ay, bx, by, area)) continue;
				float s = (a.u * u + b.u * v + d.u * q) * Atlas.Size, r = (a.v * u + b.v * v + d.v * q) * Atlas.Size;
				float ink = Atlas.Pixels[Math.Clamp((int)r, 0, Atlas.Size - 1) * Atlas.Size + Math.Clamp((int)s, 0, Atlas.Size - 1)] / 255f;
				float C(int k) => ((a.tint >> k & 255) * u + (b.tint >> k & 255) * v + (d.tint >> k & 255) * q) / 255f;
				float al = C(24) * ink * e.tint[3];
				int o = (y * w + x) * 3;
				c[o] += (C(0) * e.tint[0] - c[o]) * al; c[o + 1] += (C(8) * e.tint[1] - c[o + 1]) * al; c[o + 2] += (C(16) * e.tint[2] - c[o + 2]) * al;
			}
		}
	}
	static bool Edge(float ax, float ay, float bx, float by, float area) { if (area < 0) { ax = -ax; bx = -bx; } return !(ay > by || ay == by && ax > bx); }
}
