# Tides of Fortune

[Unity-Projekt](Unity/Tides) · [Spielanleitung](Unity/Anleitung/Spielstart.txt) · [Build und Tests](Unity/README.md)

Öffne in Unity Hub **Unity/Tides** mit Unity 6000.7.1f1. Öffne anschließend **Assets/Game/Tides.unity** und drücke Play.

## Herunterladen

Die fertigen Fassungen liegen unter [Releases](https://github.com/Nivarro-boop/Tides-of-Fortune/releases/latest):

- **Windows:** ZIP laden, ganz entpacken, `TidesOfFortune.exe` öffnen.
- **Mac (Intel und Apple-Prozessor, ab macOS 12):** DMG laden, Spiel auf „Applications“ ziehen. Beim ersten Start in Systemeinstellungen > Datenschutz & Sicherheit auf „Dennoch öffnen“ klicken. Diese Fassung wurde noch nicht auf einem echten Mac getestet.

## Entwickeln

Unter Windows startest du das fertige Spiel über **dist/Unity/TidesOfFortune.exe**. Zum Kopieren des Spiels gehört der gesamte Ordner dazu.

Die C#-Spielregeln, der Client, der Server und die Tests liegen unter **Unity/Tides/Assets/Game**. **tools** und **assets** enthalten die Rohdaten und Werkzeuge für Blender, Texturen und Ton.

**Unity/Tools/Build.ps1** baut die Windows-Fassung, **Unity/Tools/Build-Mac.ps1** das Mac-Programm, **Unity/Tools/MacImage.py** daraus das DMG.

Quellen und Lizenzen der Materialien stehen in [Materialien.txt](Unity/Anleitung/Materialien.txt).
