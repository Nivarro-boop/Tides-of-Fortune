# Blender und die Spielmodelle

Die Projektdateien für Arme und Schatztruhe liegen unter `tools/captain.blend` und `tools/treasure.blend`. Unity lädt die Kopien der exportierten Dateien `assets/captain/arms.glb` und `assets/captain/treasure.glb`. Im Spiel ergänzen die Skripte `ArtArms.cs` und `ArtTreasure.cs` die Materialien, Positionen und Bewegungen.

## Schiffe, Hauptfigur und Geschütze

In [archipelago.blend](../tools/archipelago.blend) liegen die sechs Schiffsrümpfe mit Decks, das Geschütz mit Lafette, die Handkanone „Nordstern“ und die beweglichen Teile der Spielfigur. Die letzte Sammlung zeigt das Schiff mit Takelage und Segeln als Ansicht für Blender. Das Spiel erzeugt die beweglichen Segel, Leinen und das Skelett in Unity.

[archipelago.py](../tools/archipelago.py) erstellt das Blender-Projekt und [archipelago.glb](../assets/captain/archipelago.glb) in einem Durchgang. Sichere eigene Änderungen an beiden Dateien vor dem Aufruf aus dem Projektordner.

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --python-exit-code 1 -P tools/archipelago.py
Copy-Item -LiteralPath assets/captain/archipelago.glb -Destination Unity/Tides/Assets/StreamingAssets/res/assets/captain -Force
```

[ArtAtelier.cs](../Unity/Tides/Assets/Game/Code/ArtAtelier.cs) liest die lokalen Koordinaten, die Normalen und Materialnamen der importierten Teile. Die Modellnamen, Drehpunkte und Farbfelder verbinden sie mit der Garderobe, den Gelenken und der Schiffsklasse. Für entfernte Objekte nutzt Unity vereinfachte Modelle. Die Tests `archipelago` und `archipelago_view` prüfen den Import und die Verwendung im Spiel.

## Verbindung testen

Blender 5.3 mit dem aktivierten Add-on „MCP for Blender“ öffnen. Eine laufende Instanz genügt. Codex verwendet den lokalen Eintrag `blender` mit `uvx mcp-for-blender@2.6.7`. Der Test aus dem Projektordner liest die laufende Szene aus.

```powershell
codex mcp get blender
uv run --with mcp python tools/blender_session.py
```

Der lokale Dienst nimmt auf 127.0.0.1 am Port 9876 Befehle entgegen. Starte ihn nur für eigene Projekte und führe nur geprüfte Skripte aus. Das Spiel braucht keine Verbindung zu Blender.

## Modelle neu erzeugen

Vorher eigene Änderungen an den beiden Projektdateien und den GLB-Dateien sichern. Die folgenden Befehle überschreiben die jeweiligen Modelle. Für jeden Lauf eine leere Blender-Standarddatei öffnen, in der du nichts ungespeichert behalten möchtest. Die Standardszene mit Würfel, Licht und Kamera eignet sich dafür.

```powershell
uv run --with mcp python tools/blender_session.py tools/captain.py
uv run --with mcp python tools/blender_session.py tools/treasure.py
```

Kopiere arms.glb und treasure.glb anschließend nach `Unity/Tides/Assets/StreamingAssets/res/assets/captain`. Der Test `python Unity/Tools/Test.py --window captain` prüft unter anderem die Griffpunkte am Steuerrad in allen sechs Schiffsklassen. `python Unity/Tools/Test.py --window townshots` prüft auch die geöffnete Truhe und die eingeblendete Beute.

[Projektseite von MCP for Blender](https://github.com/ahujasid/mcp-for-blender)
