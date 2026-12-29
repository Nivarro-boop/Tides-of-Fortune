using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TidesRuntime;
using static TidesRuntime.G;

namespace Tides
{
    // One small index per open search. Never keeps the sea or save alive.
    internal sealed class ChartSearch
    {
        internal readonly struct Entry
        {
            internal readonly int Id;
            internal readonly string Name, Region, Kind, Cell;
            internal readonly bool Harbor;
            internal Entry(Var island)
            {
                Id = (int)island.id.I;
                Name = Normalize(island.name_.Str);
                Region = Normalize(SimChart.REGIONS[island.region_].Str);
                Kind = Normalize(SimChart.KINDS[island.kind].Str);
                Cell = SimChart.square(island.p).Str.ToLowerInvariant();
                Harbor = island.kind == 0;
            }

            internal int Rank(string term)
            {
                if (term.Length == 0 || Name == term || Cell == term) return 0;
                if (Name.StartsWith(term, StringComparison.Ordinal)) return 1;
                if (Name.Contains(term)) return 2;
                if (Region.Contains(term) || Kind.Contains(term)) return 3;
                return -1;
            }
        }

        static string Normalize(string value)
        {
            var result = new StringBuilder();
            foreach (char c in value.ToLowerInvariant().Normalize(NormalizationForm.FormD))
                if (char.IsLetterOrDigit(c)) result.Append(c);
            return result.Replace("ß", "ss").Replace("ae","a").Replace("oe","o").Replace("ue","u").ToString();
        }

        readonly List<Entry> entries = new List<Entry>();

        internal ChartSearch(Var world)
        {
            foreach (Var island in Iter(world.islands))
                entries.Add(new Entry(island));
        }

        internal List<int> Find(Var world, Var seen, Var origin, string query, int filter)
        {
            var found = new HashSet<int>();
            if (filter == 2) foreach (Var id in Iter(seen)) found.Add((int)id.I);
            string term = Normalize(query);
            var results = new List<(int rank, float distance, int id)>();
            foreach (var e in entries)
            {
                if (filter == 1 && !e.Harbor || filter == 2 && !found.Contains(e.Id)) continue;
                int rank = e.Rank(term);
                if (rank < 0) continue;
                results.Add((rank, world.islands[e.Id].p.distance_to(origin).S, e.Id));
            }
            results.Sort();
            return results.ConvertAll(r => r.id);
        }
    }
}
