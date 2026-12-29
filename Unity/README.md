# Tides of Fortune · Unity

Das Spiel verwendet Unity 6000.7.1f1 und C#. Öffne im Unity Hub den Ordner [Tides](Tides). Die einzige Spielszene ist [Tides.unity](Tides/Assets/Game/Tides.unity). Der Windows-Player enthält auch den dedizierten Server. Zum Spielen ist kein Editor nötig.

## Spielen

`dist/Unity/TidesOfFortune.exe` öffnen. Der ganze Ordner gehört zusammen. Beim ersten Start kopiert das Spiel die Spielstände und Einstellungen der alten Fassung nach `%APPDATA%\TidesOfFortune\Unity`. Die Originale in `Archipel` bleiben, wie sie sind.

Bedienung: [Spielstart.txt](Anleitung/Spielstart.txt), [Segeln.txt](Anleitung/Segeln.txt). Server: `Server-starten.cmd` im selben Ordner, beschrieben in [Serverbetrieb.txt](Anleitung/Serverbetrieb.txt).

## Im Editor

1. Unity Hub öffnen (er liefert die Lizenz) und den Ordner `Unity/Tides` laden.
2. Szene `Assets/Game/Tides.unity` öffnen, Play drücken.

Die Szene enthält nur den Starter `Game`. Inseln, Schiffe, Figuren und Menüs baut das Spiel selbst. Das Menü **Tides > Szene und Einstellungen einrichten** stellt Szene und Projekteinstellungen wieder her.

## Bauen

Unity Hub muss laufen, das Projekt darf nicht im Editor offen sein. Alle Befehle im Hauptordner:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Unity/Tools/Build.ps1 -Zip
```

Das Ergebnis liegt in `dist/Unity`, mit `-Zip` auch als `dist/TidesOfFortune-Unity.zip`. Die Versionsnummer steht in `ProjectSettings.Version` in [Files.cs](Tides/Assets/Game/Runtime/Files.cs).

## Testen

```powershell
python Unity/Tools/Test.py
powershell -NoProfile -ExecutionPolicy Bypass -File Unity/Tools/Build.ps1 -Tests
python Unity/Tools/Test.py --window
python Unity/Tools/Test.py --net 32
```

Der erste Befehl prüft die Spielregeln mit dem .NET SDK 10. Das mit Unity gelieferte SDK im Ordner `Editor/Data/DotNetSdk` genügt. Mit `--slow` kommen die längeren Simulationen hinzu. Fenster- und Netztests verwenden die Testversion aus `.work/unity/tests`. Die Tests `first_trip` und `archipelago_view` prüfen den Einstieg und die erkundbare Welt. Testprofile und Protokolle liegen unter `.work/abnahme`.

Für reine C#-Änderungen an einem vorhandenen Windows-Mono-Player baut `python Unity/Tools/PlayerCode.py` die Baugruppen im Arbeitsordner `.work/abnahme/player` neu. Mit `--tests` entsteht `.work/abnahme/tests`. Die Umgebungsvariable `TIDES_TEST_PLAYER` wählt diese Test-EXE. Bei Änderungen an Szenen, Shadern, Resources oder Plugins und für einen vollständigen Release immer Build.ps1 verwenden.

Tests laufen nacheinander mit niedrigster Priorität auf vier Threads und höchstens 50 Bildern je Sekunde, damit der PC nebenher frei bleibt. `--fast` und `--jobs` heben das auf. Ein Bau läuft genauso schonend mit `python Unity/Tools/soft.py powershell -NoProfile -ExecutionPolicy Bypass -File Unity/Tools/Build.ps1 -Zip`.

Mit `TidesOfFortune.exe -user <Testordner> -trial <Datei>` spielt das fertige Spiel eine Liste von Tasten und Klicks ab, macht Bilder und misst die Bildzeit. Die Befehle stehen in [Trial.cs](Tides/Assets/Game/Unity/Trial.cs).

## Aufbau von `Tides/Assets/Game`

| Ordner | Inhalt |
|---|---|
| `Code` | Das Spiel: `Sim*` Regeln, `Net*` Netz und Spielstände, `World*` Welt, `Art*` Modelle, `Ui*` Menüs, `Voice*` Gespräche |
| `Runtime` | Grundlage dafür: Werte (`Var`), Szenenbaum, Bedienelemente, Netz, Dateien. Ohne Unity lauffähig |
| `Unity` | Verbindung zu Unity: Start, Eingabe, Ton, Zeichnen (eigene Render-Pipeline) |
| `Shaders` | Oberflächen, Wasser, Himmel, Schatten |
| `Tests` | Tests, nicht im fertigen Spiel |
| `Editor` | Import, Bildaufnahme, Windows-Build |

Bilder und Töne liegen in `Assets/Resources`, Modelle, Schriften und Sprachhelfer in `Assets/StreamingAssets`.

Die C#-Laufzeit verwendet den dynamischen Werttyp `Var`. Braucht neuer Code einen Namen, den es an `Var` noch nicht gibt, meldet der Compiler CS1061. `python Unity/Tools/Names.py` trägt solche Namen in `Code/Var.Members.cs` ein. Neue Klassen kommen in `Code/Registry.cs`.

## Figuren

Alle Menschen im Spiel kommen aus `Assets/StreamingAssets/res/assets/captain/figure.bin`: Körper, Kleidung, Haare und Bewegungen. [ArtSailor.cs](Tides/Assets/Game/Code/ArtSailor.cs) mischt die Bewegungen und setzt Hände und Füße, [ArtFigure.cs](Tides/Assets/Game/Code/ArtFigure.cs) liest die Datei.

Neu bauen mit Blender 5.3 und Python (numpy, scipy, Pillow), erst Mann und Frau, dann packen:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --disable-autoexec -P tools/figure/build.py -- Male
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --disable-autoexec -P tools/figure/build.py -- Female
python tools/figure/pack.py
```

Die Vorlagen (Quaternius, CC0) liegen entpackt in `.work/vorlagen`: `ubc` Universal Base Characters, `outfits` Modular Character Outfits – Fantasy, `ual1` und `ual2` Universal Animation Library. Fehlen sie, die kostenlosen Standard-Pakete von https://quaternius.com neu laden. Der Test `gestures` macht Bilder aller Bewegungen.

## Stimmen

Zwei Wege, beide ohne Internet:

- **Corvins Erzählung** ist fertig aufgenommen: `Assets/Resources/assets/audio/corvin/<Kapitel>.ogg`. [narrate.py](../tools/voice/narrate.py) liest die Texte aus `SimTale.cs` und spricht sie mit Qwen3-TTS VoiceDesign. Alle Kapitel setzen an derselben ersten Aufnahme an (`tools/voice/corvin.npy`), darum bleibt es dieselbe Stimme. Wer einen Kapiteltext ändert, muss das Kapitel neu sprechen lassen.
- **Gespräche** entstehen live: [Speech.cs](Tides/Assets/Game/Unity/Speech.cs) spricht mit Pocket TTS auf dem Prozessor, höchstens vier Threads. Die zwölf Leute und Corvin sind in [cast.py](../tools/voice/cast.py) beschrieben und erfunden. Wer mit welcher Stimme spricht, steht in `brain_voice` in [VoiceVoice.cs](Tides/Assets/Game/Code/VoiceVoice.cs). Fehlt das Modell, sprechen die Windows-Stimmen.

Die Modelle liegen in `.work/voice` (nicht im Git): `qwen` von https://huggingface.co/iNdioNicarao/Qwen3-TTS-12Hz-1.7B-VoiceDesign-ONNX (2,9 GB, nur zum Aufnehmen; am 23.12.2026 aus Platzgründen gelöscht, vor neuen Aufnahmen erneut laden) und `pocket` von https://huggingface.co/KevinAHM/pocket-tts-onnx (Ordner `onnx/german`). Einmal `actor.py lean .work/voice/qwen` spart beim Aufnehmen 1,5 GB Arbeitsspeicher. `cast.py pack` legt alles nach `Assets/StreamingAssets/res/assets/voice`.

Nach Änderungen am Klang: Test `voicebox`, danach prüft `python tools/voice/listen.py`, ob jedes Wort verständlich ist.

## Modelle und Oberflächen

Die Blender-Quelldateien unter `tools` und die Rohmaterialien in `assets` dienen der Bearbeitung. Die [Modellanleitung](../docs/Blender.md) zeigt den Export. `tools/world/surfaces.py` schreibt die Texturen in die Unity-Resources und die Materialtabelle direkt nach `Assets/Game/Shaders/MatterLayers.hlsl`. Die Ebenen müssen zu `ArtMatter.cs` passen.

## Heimatdorf und Geschichte

- Die 21 Kapitel stehen in [SimTale.cs](Tides/Assets/Game/Code/SimTale.cs), der Ablauf in [SimSaga.cs](Tides/Assets/Game/Code/SimSaga.cs).
- Die zehn Bauwerke baut `tools/world/village.py` in Blender nach `assets/world/village.glb`. Die Datei muss danach nach `Unity/Tides/Assets/StreamingAssets/res/assets/world` kopiert werden.
- Im Mehrspieler stehen die Dörfer aller verbundenen Spieler zugleich im Heimathafen. `SimChart._choose_quarters` teilt die Häuser der Stadt in Dörfer zu je zehn Grundstücken, `SimVoyage._quarter` vergibt sie beim Beitritt, `NetWire.public_data` schickt Platz, Baustufen und eroberte Häfen, `WorldStream._villages` baut sie auf. Tests: `harbours`, `harbourshots` und `--net`.

## Werfthafen und Mitarbeiter

- Gewerke, Preise, Löhne, Lageplan und Arbeitswege stehen in [SimStaff.cs](Tides/Assets/Game/Code/SimStaff.cs), die Regeln in [SimWharf.cs](Tides/Assets/Game/Code/SimWharf.cs). Das Profil speichert `wharf` (Stufe), `staff` (Leute je Gewerk), `depot` und `shift` (angefangene Stücke).
- Der Lageplan rechnet im Rahmen des Werftstegs: `k` Meter vom Ufer Richtung Meer, `s` Meter quer dazu. `SimStaff.fence` hält das Gelände frei und macht Bauten und Werkbänke fest. Wer etwas verschiebt, lässt danach den Test `wharf` laufen: Er geht jeden Arbeitsweg auf sechs Karten ab.
- Wo ein Arbeiter steht, ist wie bei den Dorfbewohnern eine reine Funktion der Weltzeit (`SimStaff.where`). Server und Spieler rechnen dasselbe, übertragen werden nur Stufe und Kopfzahlen.
- Hallen, Kran, Helgen, Werkbänke und Ware baut `tools/world/shipyard.py` in Blender nach `assets/world/shipyard.glb`. Auch diese Datei muss danach nach `StreamingAssets/res/assets/world` kopiert werden.
- Tests: `wharf` (Regeln) und `wharfshots` (Bilder).

## Schankraum

- Grundriss, Möbel, Gäste und ihre Wege stehen in [SimTaproom.cs](Tides/Assets/Game/Code/SimTaproom.cs), Speisen, Armdrücken, Tanz und Teerunde in [SimTavern.cs](Tides/Assets/Game/Code/SimTavern.cs). Gäste sind eine reine Funktion der Weltzeit, übertragen wird nichts.
- Den Raum baut `tools/world/tavern.py` in Blender nach `assets/world/tavern.glb`. Das Skript liest die Maße aus `SimTaproom.cs`. Nach jeder Änderung am Grundriss muss es neu laufen, danach die Datei nach `StreamingAssets/res/assets/world` kopieren. Farben der Wände und Stoffe wechseln je Hafen (`WorldInterior.PLASTERS`, `CLOTHS`).
- Haltung 14 bedeutet im Netzpaket Armdrücken, 15 Tanzen. Der Stand des Arms reist im Feld `elev` mit, das im Haus sonst frei ist.
- Stimmengewirr, „Prost“, Jubel und Seufzen mischt `tools/voice/crowd.py` aus Sätzen der Spielstimmen (Pocket TTS). Eine Spracherkennung wählt je Ruf den verständlichsten Versuch.
- Tests: `taproom`, `tavern` (Regeln), `roomshots`, `innshots` (Bilder).

## Seegang und Stöße

- Die Wellenhöhe steht einmal in `SimSailing.Level` und noch einmal in [Water.shader](Tides/Assets/Game/Shaders/Water.shader). Beide Formeln müssen gleich bleiben, sonst schweben Schiffe. Wie rau es an einem Ort ist, sagt `SimSailing.shelter`.
- Küste und Stege: `SimVoyage._shore_contact` findet Berührpunkt und Richtung ins Freie, `SimSailing.rebound` rechnet den Stoß.
- Tests: `swell` (Regeln), `sailshots`, `swimshots` (Bilder).

## Befehle für die Crew

- [SimOrders.cs](Tides/Assets/Game/Code/SimOrders.cs) versteht den Satz (`understand`, läuft beim Spieler) und führt ihn aus (`give`, läuft in der Welt, Befehl `shout`). Neue Wörter kommen in die Liste `SAID`. Die Reihenfolge zählt.
- [VoiceCrew.cs](Tides/Assets/Game/Code/VoiceCrew.cs) öffnet das Mikrofon, solange die 7 gehalten wird, und lässt die Crew antworten. Erkannt wird auf dem PC: mit faster-whisper, wenn Python und ein Modell schon da sind, sonst mit der Windows-Erkennung.
- Tests: `orders` (Sätze und Regeln), `calls` (die Spielstimmen sprechen Befehle, die echte Erkennung hört zu, das Mikrofon bleibt zu).

## Inselgrößen und besondere Orte

- Jede Insel hat vier Größen: `r0` bis `r2` sind frühere Stände, `r` gilt. Häfen und die neun großen Inseln wachsen nicht mehr. Wer Größen ändert, zählt `NetVault.ISLE_SIZE` hoch und hebt den alten Radius auf. Nur so rücken gespeicherte Positionen richtig mit. Für den Maßstab des Meers gilt dasselbe mit `SimBook.SCALE_SEA`.
- [SimPlaces.cs](Tides/Assets/Game/Code/SimPlaces.cs) verteilt Aussichtsturm, Quelle, Steinkreis, Wrack, Obsthain, Grab und Hütte. Lage und Art hängen nur von der Karte ab, übertragen wird nichts. Gebaut werden sie in `ArtLandmarks._place`.
- Tests: `places` (Regeln), `placeshots` (Bilder), `navigation` und `terrain`.

## Kamera an Land, Speicher und Spiegelung

- Was der Außenkamera an Land die Sicht nimmt, weiß [WorldSight.cs](Tides/Assets/Game/Code/WorldSight.cs). `ArtWorks` und `WorldStream` melden dort jedes aufgestellte Haus an. Wer große neue Bauten aufstellt, meldet sie ebenso an, sonst schaut die Kamera durch sie hindurch in die Wand.
- Netze und Klänge, die das Spiel selbst erzeugt, räumt Unity nicht von allein weg. `Form`, `Dress` und `Tape` geben sie über `Attic` in [Bodies.cs](Tides/Assets/Game/Unity/Bodies.cs) frei, sobald niemand sie mehr hält. Der Test `voyages` fährt vier Runden über acht Inseln und schlägt an, wenn die Zahl der Netze wächst.
- Das ferne Wasser spiegelt keine einzelnen Wolken, sondern ihren Mittelwert (`level` in [Water.shader](Tides/Assets/Game/Shaders/Water.shader)). Ohne das zeigt es harte Flecken.
- Der Test `mending` hält behobene Fehler fest, zum Beispiel halbe Emojis, deutsche Zahlen und springende Gegnerschiffe.
