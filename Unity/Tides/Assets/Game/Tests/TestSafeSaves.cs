using System;
using System.IO;
using TidesRuntime;
using static TidesRuntime.G;

namespace Tides
{
public sealed class TestSafeSaves : SceneTree
{
    int failures, assertions;
    public static TestSafeSaves New() => new TestSafeSaves();
    void Check(bool ok, string description)
    {
        assertions++;
        if (!ok) failures++;
        print((ok ? "OK " : "FAIL ") + description);
    }

    public override Var _initialize()
    {
        string prefix = "qa-recovery-" + Guid.NewGuid().ToString("N") + "-";
        string a = prefix + "solo-1", b = prefix + "solo-2";
        var look = A(1,1,4,0,0,1,0,2,0);
        var owner = NetChannel.New();
        var second = NetChannel.New();
        var client = GameClient.New();
        client.qa = prefix;
        var vault = NetVault.New(a);
        string path = Files.Real(vault.path.Str);
        try
        {
            Check(T(owner.solo("Inka",look,a,1877,true)),"Spiel öffnen");
            Check(!T(second.solo("Jona",look,a,1,false)),"Zweites Spielfenster abgewiesen");
            second.close();
            Check(T(owner.save()),"Erste Generation schreiben");
            Check(!T(client.archive_slot(0)),"Aktive Reise bleibt an ihrem Platz");
            Check(!T(vault.save(owner.sea)),"Fremder Schreibvorgang gesperrt");
            var user = owner.sea.players[1];
            var d = user.d;
            d.gold = 471;
            Check(T(owner.save()),"Sicherung anlegen");
            d.gold = 472;
            Check(T(owner.save()),"Sicherung austauschen");
            Check(vault.read_file(path+".bak").profiles.local_.gold==471,"Vorige Generation erhalten");
            var original = File.ReadAllBytes(path);
            using (var locked = new FileStream(path+".writing",FileMode.Create, System.IO.FileAccess.Write,FileShare.None))
                Check(!T(vault.save(owner.sea)),"Schreibfehler gemeldet");
            Check(System.Linq.Enumerable.SequenceEqual(original,File.ReadAllBytes(path)),"Schreibfehler lässt Original unverändert");
            owner.Finish(false);
            File.WriteAllBytes(path,new byte[2]);
            Check(vault.read().profiles.local_.gold==471,"Sicherung nach Abbruch lesbar");
            Check(T(client.archive_slot(0)),"Defekte Hauptdatei mit lesbarer Sicherung archiviert");
            var names=VoyageArchive.Names(prefix);
            Check(names.Length==1&&!File.Exists(path),"Platz ist frei");
            Check(!client.RestoreTrip("../fremd.tide",0),"Nur Archivnamen zulässig");
            Check(client.RestoreTrip(names[0],1),"Aus Sicherung in anderen Platz kopiert");
            Check(!client.RestoreTrip(names[0],1),"Belegter Platz geschützt");
            Check(VoyageArchive.Names(prefix).Length==1,"Archiv bleibt erhalten");
            Check(NetVault.New(b).read().profiles.local_.gold==471,"Fortschritt stimmt");
            File.WriteAllBytes(path+".writing",original);
            Check(!client.RestoreTrip(names[0],0),"Angefangener Schreibvorgang geschützt");
            Check(vault.read().profiles.local_.gold==472,"Erster Speichervorgang nach Absturz wiederherstellbar");
            Check(T(owner.solo("Inka",look,a,33,true))&&owner.world.world_seed==1877,"Ursprüngliche Welt geladen");
            Check(T(owner.save()),"Wiederherstellung abschließen");
            owner.Finish(false);
            Check(File.Exists(path)&&!File.Exists(path+".writing"),"Hauptdatei wieder vorhanden");
            using (var proof=new FileStream(path,FileMode.Open,System.IO.FileAccess.ReadWrite,FileShare.None))
                Check(proof.Length>40,"Dateihandles geschlossen");
        }
        finally
        {
            owner.Finish(false);
            second.Finish(false);
            client.free();
            foreach (var dir in new[]{"user://saves","user://saves/archiv"})
                if (Directory.Exists(Files.Real(dir)))
                    foreach (var f in Directory.GetFiles(Files.Real(dir),prefix+"*")) File.Delete(f);
        }
        print("SAFE SAVES ",failures==0?"PASS":"FAIL"," checks=",assertions);
        quit(failures);
        return default;
    }
}
}
