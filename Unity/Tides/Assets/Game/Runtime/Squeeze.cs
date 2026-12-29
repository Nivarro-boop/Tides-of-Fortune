using System;
using System.IO;
using System.IO.Compression;

namespace TidesRuntime
{
/// <summary>Packs with Deflate and unpacks Deflate and Zstandard, the format of saves from the previous version.</summary>
public static class Squeeze
{
	const uint ZSTD = 0xFD2FB528;

	public static byte[] Pack(byte[] raw)
	{
		var m = new MemoryStream();
		m.Write(new[] { (byte)'T', (byte)'D', (byte)'F', (byte)1 }, 0, 4);
		using (var d = new DeflateStream(m, CompressionLevel.Optimal, true)) d.Write(raw, 0, raw.Length);
		return m.ToArray();
	}

	/// <summary>Empty when the data is damaged or does not have the announced size.</summary>
	public static byte[] Unpack(byte[] b, int size)
	{
		if (size < 0 || size > 1 << 28) return new byte[0];
		try
		{
			if (b.Length >= 4 && BitConverter.ToUInt32(b, 0) == ZSTD) return new Zstd(b, size).Run();
			if (b.Length < 4 || b[0] != 'T' || b[1] != 'D' || b[2] != 'F') return new byte[0];
			var r = new byte[size];
			using (var d = new DeflateStream(new MemoryStream(b, 4, b.Length - 4), CompressionMode.Decompress))
			{
				int at = 0;
				while (at < size) { int n = d.Read(r, at, size - at); if (n <= 0) return new byte[0]; at += n; }
			}
			return r;
		}
		catch (Exception e) when (e is IndexOutOfRangeException || e is InvalidDataException || e is ArgumentException) { return new byte[0]; }
	}

	/// <summary>Zstandard frame reader after RFC 8878, without dictionaries.</summary>
	sealed class Zstd
	{
		readonly byte[] s, o;
		int p, w;
		public Zstd(byte[] b, int size) { s = b; o = new byte[size]; }
		static Exception Bad(string t) => new InvalidDataException(t);

		struct Fse { public byte[] sym, bits; public ushort[] next; public int log; }
		struct Huf { public byte[] sym, len; public int max; }
		Fse ll, ml, of;
		Huf huf;
		bool hufReady;
		readonly int[] rep = { 1, 4, 8 };
		byte[] lit = new byte[1 << 17];
		int litCount;

		public byte[] Run()
		{
			while (p + 4 <= s.Length)
			{
				uint magic = BitConverter.ToUInt32(s, p);
				p += 4;
				if ((magic & 0xFFFFFFF0) == 0x184D2A50) { p += 4 + BitConverter.ToInt32(s, p); continue; }
				if (magic != ZSTD) throw Bad("magic");
				Frame();
			}
			return w == o.Length ? o : new byte[0];
		}
		void Frame()
		{
			int d = s[p++], fcs = d >> 6;
			bool single = (d & 32) != 0, sum = (d & 4) != 0;
			int dict = d & 3;
			if (!single) p++;
			p += dict == 3 ? 4 : dict;
			p += fcs == 0 ? single ? 1 : 0 : 1 << fcs;
			rep[0] = 1; rep[1] = 4; rep[2] = 8;
			hufReady = false;
			ll = ml = of = default;
			for (; ; )
			{
				int h = s[p] | s[p + 1] << 8 | s[p + 2] << 16;
				p += 3;
				int kind = h >> 1 & 3, size = h >> 3;
				if (kind == 0) { Array.Copy(s, p, o, w, size); p += size; w += size; }
				else if (kind == 1) { byte v = s[p++]; for (int i = 0; i < size; i++) o[w++] = v; }
				else if (kind == 2) { Block(p, p + size); p += size; }
				else throw Bad("block");
				if ((h & 1) != 0) break;
			}
			if (sum) p += 4;
		}

		// Bits read backwards from the end of a stream.
		struct Back
		{
			readonly byte[] b;
			readonly int start;
			public long pos;
			public Back(byte[] s, int from, int to)
			{
				b = s; start = from;
				int last = s[to - 1];
				if (last == 0) throw Bad("stream end");
				int top = 7;
				while ((last >> top & 1) == 0) top--;
				pos = (long)(to - 1 - from) * 8 + top;
			}
			public int Read(int n)
			{
				if (n == 0) return 0;
				pos -= n;
				return Peek(pos, n);
			}
			int Peek(long at, int n)
			{
				int r = 0;
				for (int got = 0; got < n;)
				{
					long bit = at + got;
					if (bit < 0) { got++; continue; }
					int sh = (int)(bit & 7), take = Math.Min(8 - sh, n - got);
					r |= (b[start + (int)(bit >> 3)] >> sh & (1 << take) - 1) << got;
					got += take;
				}
				return r;
			}
			public int Look(int n) => Peek(pos - n, n);
		}

		static Fse Build(short[] norm, int count, int log)
		{
			int size = 1 << log, high = size - 1;
			var t = new Fse { sym = new byte[size], bits = new byte[size], next = new ushort[size], log = log };
			var place = new int[count];
			for (int i = 0; i < count; i++) if (norm[i] == -1) { t.sym[high--] = (byte)i; place[i] = 1; } else place[i] = norm[i];
			int step = (size >> 1) + (size >> 3) + 3, at = 0;
			for (int i = 0; i < count; i++)
				for (int k = 0; k < norm[i]; k++) { t.sym[at] = (byte)i; do at = at + step & size - 1; while (at > high); }
			for (int i = 0; i < size; i++)
			{
				int n = place[t.sym[i]]++, b = log;
				int hi = 0;
				while (n >> hi + 1 != 0) hi++;
				b = log - hi;
				t.bits[i] = (byte)b;
				t.next[i] = (ushort)((n << b) - size);
			}
			return t;
		}

		/// <summary>Reads the compact table description, moves the position behind it.</summary>
		static short[] Norm(byte[] s, ref int at, int end, int maxLog, out int count, out int log)
		{
			long bit = (long)at * 8;
			int Get(int n) { int r = 0; for (int i = 0; i < n; i++, bit++) { int k = (int)(bit >> 3); if (k < end && (s[k] >> (int)(bit & 7) & 1) != 0) r |= 1 << i; } return r; }
			log = Get(4) + 5;
			if (log > maxLog) throw Bad("table");
			int left = (1 << log) + 1;
			var norm = new short[256];
			count = 0;
			while (left > 1 && count < 256)
			{
				int bits = 0;
				while (left >> bits + 1 != 0) bits++;
				bits++;
				int low = (1 << bits) - 1 - left, v = Get(bits - 1);
				if (v >= low)
				{
					int top = Get(1);
					v |= top << bits - 1;
					if (v >= 1 << bits - 1) v -= low;
				}
				int pr = v - 1;
				left -= Math.Abs(pr);
				norm[count++] = (short)pr;
				if (pr == 0) for (; ; ) { int z = Get(2); count += z; if (z != 3) break; }
			}
			if (left != 1) throw Bad("table sum");
			at = (int)(bit + 7 >> 3);
			return norm;
		}

		void ReadHuf(ref int at, int end)
		{
			int h = s[at++];
			var weights = new int[256];
			int n = 0;
			if (h >= 128)
			{
				n = h - 127;
				for (int i = 0; i < n; i++) weights[i] = (i & 1) == 0 ? s[at + i / 2] >> 4 : s[at + i / 2] & 15;
				at += (n + 1) / 2;
			}
			else
			{
				int stop = at + h, q = at;
				var norm = Norm(s, ref q, stop, 6, out int c, out int log);
				var t = Build(norm, c, log);
				var b = new Back(s, q, stop);
				int s1 = b.Read(log), s2 = b.Read(log);
				for (; ; )
				{
					weights[n++] = t.sym[s1];
					if (b.pos < t.bits[s1]) { weights[n++] = t.sym[s2]; break; }
					s1 = t.next[s1] + b.Read(t.bits[s1]);
					weights[n++] = t.sym[s2];
					if (b.pos < t.bits[s2]) { weights[n++] = t.sym[s1]; break; }
					s2 = t.next[s2] + b.Read(t.bits[s2]);
				}
				at = stop;
			}
			int sum = 0;
			for (int i = 0; i < n; i++) if (weights[i] > 0) sum += 1 << weights[i] - 1;
			int max = 0;
			while (1 << max <= sum) max++;
			int rest = (1 << max) - sum, lastW = 0;
			while (1 << lastW < rest) lastW++;
			if (1 << lastW != rest) throw Bad("weights");
			weights[n++] = lastW + 1;
			huf = new Huf { max = max, sym = new byte[1 << max], len = new byte[1 << max] };
			int pos = 0;
			for (int wv = 1; wv <= max; wv++)
				for (int i = 0; i < n; i++)
					if (weights[i] == wv)
						for (int k = 0; k < 1 << wv - 1; k++) { huf.sym[pos] = (byte)i; huf.len[pos++] = (byte)(max + 1 - wv); }
			hufReady = true;
		}

		int Stream(int from, int to, int at, int count)
		{
			var b = new Back(s, from, to);
			for (int i = 0; i < count; i++)
			{
				int k = b.Look(huf.max);
				lit[at + i] = huf.sym[k];
				b.pos -= huf.len[k];
			}
			if (b.pos != 0) throw Bad("literals");
			return at + count;
		}

		static readonly short[] LL = { 4, 3, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 3, 2, 1, 1, 1, 1, 1, -1, -1, -1, -1 };
		static readonly short[] ML = { 1, 4, 3, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1, -1, -1 };
		static readonly short[] OF = { 1, 1, 1, 1, 1, 1, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1, -1 };
		static readonly int[] LLB = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 18, 20, 22, 24, 28, 32, 40, 48, 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768, 65536 };
		static readonly int[] LLX = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
		static readonly int[] MLB = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 37, 39, 41, 43, 47, 51, 59, 67, 83, 99, 131, 259, 515, 1027, 2051, 4099, 8195, 16387, 32771, 65539 };
		static readonly int[] MLX = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 4, 4, 5, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };

		Fse Table(int mode, Fse old, short[] basic, int basicLog, int maxLog, ref int at, int end)
		{
			switch (mode)
			{
				case 0: return Build(basic, basic.Length, basicLog);
				case 1: return new Fse { sym = new[] { s[at++] }, bits = new byte[1], next = new ushort[1], log = 0 };
				case 2: { var n = Norm(s, ref at, end, maxLog, out int c, out int log); return Build(n, c, log); }
			}
			if (old.sym == null) throw Bad("repeat");
			return old;
		}

		void Block(int at, int end)
		{
			int h = s[at], kind = h & 3, form = h >> 2 & 3, packed = 0, streams = 1;
			if (kind < 2)
			{
				if (form == 0 || form == 2) { litCount = h >> 3; at++; }
				else if (form == 1) { litCount = (h | s[at + 1] << 8) >> 4; at += 2; }
				else { litCount = (h | s[at + 1] << 8 | s[at + 2] << 16) >> 4; at += 3; }
				if (kind == 0) { Array.Copy(s, at, lit, 0, litCount); at += litCount; }
				else { byte v = s[at++]; for (int i = 0; i < litCount; i++) lit[i] = v; }
			}
			else
			{
				streams = form == 0 ? 1 : 4;
				ulong v = 0;
				int n = form < 2 ? 3 : form == 2 ? 4 : 5, bits = form < 2 ? 10 : form == 2 ? 14 : 18;
				for (int i = 0; i < n; i++) v |= (ulong)s[at + i] << i * 8;
				at += n;
				litCount = (int)(v >> 4 & (1UL << bits) - 1);
				packed = (int)(v >> 4 + bits & (1UL << bits) - 1);
				int stop = at + packed;
				if (kind == 2) ReadHuf(ref at, stop);
				else if (!hufReady) throw Bad("no tree");
				if (streams == 1) Stream(at, stop, 0, litCount);
				else
				{
					int a = s[at] | s[at + 1] << 8, b = s[at + 2] | s[at + 3] << 8, c = s[at + 4] | s[at + 5] << 8, part = (litCount + 3) / 4;
					at += 6;
					Stream(at, at + a, 0, part);
					Stream(at + a, at + a + b, part, part);
					Stream(at + a + b, at + a + b + c, part * 2, part);
					Stream(at + a + b + c, stop, part * 3, litCount - part * 3);
				}
				at = stop;
			}
			int count = s[at++];
			if (count >= 128) count = count == 255 ? s[at++] + (s[at++] << 8) + 0x7F00 : (count - 128 << 8) + s[at++];
			int used = 0;
			if (count > 0)
			{
				int modes = s[at++];
				ll = Table(modes >> 6 & 3, ll, LL, 6, 9, ref at, end);
				of = Table(modes >> 4 & 3, of, OF, 5, 8, ref at, end);
				ml = Table(modes >> 2 & 3, ml, ML, 6, 9, ref at, end);
				var b = new Back(s, at, end);
				int sl = b.Read(ll.log), so = b.Read(of.log), sm = b.Read(ml.log);
				for (int i = 0; i < count; i++)
				{
					int oc = of.sym[so], mc = ml.sym[sm], lc = ll.sym[sl];
					long offset = (1L << oc) + b.Read(oc);
					int match = MLB[mc] + b.Read(MLX[mc]), run = LLB[lc] + b.Read(LLX[lc]);
					int dist;
					if (offset > 3) { dist = (int)(offset - 3); rep[2] = rep[1]; rep[1] = rep[0]; rep[0] = dist; }
					else
					{
						int k = (int)offset - 1 + (run == 0 ? 1 : 0);
						if (k == 0) dist = rep[0];
						else
						{
							dist = k == 3 ? rep[0] - 1 : rep[k];
							if (k > 1) rep[2] = rep[1];
							rep[1] = rep[0];
							rep[0] = dist;
						}
					}
					Array.Copy(lit, used, o, w, run);
					used += run;
					w += run;
					if (dist <= 0 || dist > w) throw Bad("distance");
					for (int k = 0; k < match; k++, w++) o[w] = o[w - dist];
					if (i < count - 1)
					{
						sl = ll.next[sl] + b.Read(ll.bits[sl]);
						sm = ml.next[sm] + b.Read(ml.bits[sm]);
						so = of.next[so] + b.Read(of.bits[so]);
					}
				}
			}
			Array.Copy(lit, used, o, w, litCount - used);
			w += litCount - used;
		}
	}
}
}
