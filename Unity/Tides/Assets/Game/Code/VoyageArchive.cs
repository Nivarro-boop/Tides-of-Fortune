using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TidesRuntime;
using static TidesRuntime.G;

namespace Tides
{
/// <summary>Archives are immutable copies from the player's point of view.
/// Restore never consumes an archive or overwrites a slot, even a damaged one.</summary>
public static class VoyageArchive
{
    static readonly string[] Endings = { ".writing", ".bak", "" };
    static string Folder => Files.Real("user://saves/archiv");
    static bool IsFileError(Exception e) => e is IOException || e is UnauthorizedAccessException;
    static bool Exists(string path) => Endings.Any(ext => File.Exists(path + ext));
    static string Stem(string name)
    {
        foreach (var ext in Endings)
            if (name.EndsWith(".tide" + ext, StringComparison.Ordinal))
                return name.Substring(0, name.Length - ext.Length);
        return "";
    }

    static bool BelongsTo(string prefix, string name)
    {
        if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name || Path.IsPathRooted(name)) return false;
        for (int i = 1; i <= 3; i++)
        {
            string start = prefix + "solo-" + i + "-";
            if (!name.StartsWith(start, StringComparison.Ordinal) || !name.EndsWith(".tide", StringComparison.Ordinal)) continue;
            var id = name.Substring(start.Length, name.Length - start.Length - 5);
            return id.Length >= 1 && id.All(c => c >= '0' && c <= '9');
        }
        return false;
    }

    public static string[] Names(string prefix)
    {
        try
        {
            if (!Directory.Exists(Folder)) return Array.Empty<string>();
            return Directory.EnumerateFiles(Folder).Select(f => Stem(Path.GetFileName(f)))
                .Where(n => BelongsTo(prefix, n)).Distinct()
                .OrderByDescending(n => n.Substring(n.LastIndexOf('-') + 1).Length)
                .ThenByDescending(n => n.Substring(n.LastIndexOf('-') + 1), StringComparer.Ordinal).ToArray();
        }
        catch (Exception e) when (IsFileError(e)) { return Array.Empty<string>(); }
    }

    public static bool Store(string slot)
    {
        var vault = NetVault.New(slot);
        if (!T(vault.hold())) return false;
        var moved = new Stack<(string from, string to)>();
        try
        {
            var data = vault.read();
            if (T(data.is_empty()) || !T(data.profiles.has("local"))) return false;
            Directory.CreateDirectory(Folder);
            long stamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string target;
            do { target = Path.Combine(Folder, vault.slot.Str + "-" + stamp++ + ".tide"); } while (Exists(target));
            string source = Files.Real(vault.path.Str);
            foreach (var ext in Endings)
            {
                if (!File.Exists(source + ext)) continue;
                File.Move(source + ext, target + ext);
                moved.Push((source + ext, target + ext));
            }
            return moved.Count > 0;
        }
        catch (Exception e) when (IsFileError(e))
        {
            while (moved.Count != 0)
            {
                var part = moved.Pop();
                try { File.Move(part.to, part.from); } catch (Exception err) when (IsFileError(err)) { }
            }
            return false;
        }
        finally { vault.release(); }
    }

    static Var ValidProfile(NetVault vault, string name, out string source)
    {
        source = null;
        for (int i = Endings.Length - 1; i >= 0; i--)
        {
            var path = Path.Combine(Folder, name + Endings[i]);
            var data = vault.read_file(path);
            if (T(data.is_empty()) || !T(data.profiles.has("local"))) continue;
            source = path;
            return data.profiles.local_;
        }
        return default;
    }

    public static Var Preview(string prefix, string name)
    {
        if (!BelongsTo(prefix, name)) return default;
        var profile = ValidProfile(NetVault.New(prefix + "solo-1"), name, out string source);
        if (source == null) return default;
        profile["date"] = File.GetLastWriteTime(source).ToString("dd.MM.yyyy   HH:mm");
        return profile;
    }

    public static bool Restore(string prefix, string name, string slot)
    {
        if (!BelongsTo(prefix, name) || !new[] { "1", "2", "3" }.Any(n => slot == prefix + "solo-" + n)) return false;
        var vault = NetVault.New(slot);
        if (!T(vault.hold())) return false;
        string target = Files.Real(vault.path.Str);
        string temp = target + "." + Guid.NewGuid().ToString("N") + ".restore";
        try
        {
            if (Exists(target)) return false;
            ValidProfile(vault, name, out string source);
            if (source == null) return false;
            File.Copy(source, temp, false);
            var check = vault.read_file(temp);
            if (T(check.is_empty()) || !T(check.profiles.has("local")) || Exists(target)) return false;
            File.Move(temp, target);
            return true;
        }
        catch (Exception e) when (IsFileError(e)) { return false; }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception err) when (IsFileError(err)) { }
            vault.release();
        }
    }
}
}
