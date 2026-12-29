# Sprecher der Inselbewohner. Nutzt nur, was Windows mitbringt, und arbeitet ohne Internet.
# Eine Zeile je Auftrag, Felder durch Tabulator getrennt, Texte als Base64 (UTF-8):
#   SAY  <Nummer> <Stimme> <Tonhoehe %> <Tempo> <Zieldatei> <Text>   ->  SAID  <Nummer>
#   HEAR <Nummer> <WAV-Datei> [CREW]                                 ->  HEARD <Nummer> <Text>
# Endet, sobald das Spiel die Leitung schliesst.
$ErrorActionPreference = 'Stop'
$reader = New-Object IO.StreamReader([Console]::OpenStandardInput(), (New-Object Text.UTF8Encoding $false))
$writer = New-Object IO.StreamWriter([Console]::OpenStandardOutput(), (New-Object Text.UTF8Encoding $false))
$writer.AutoFlush = $true
$voices = @()
$dictation = $null
$orders = $null
$synth = $null

function Wait-Operation($operation, $type) {
    $task = $script:asTask.MakeGenericMethod($type).Invoke($null, @($operation))
    if (-not $task.Wait(10000)) { throw 'Zeit abgelaufen' }
    $task.Result
}

try {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    [void][Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]
    [void][Windows.Storage.Streams.DataReader, Windows.Storage.Streams, ContentType = WindowsRuntime]
    $asTask = @([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
        $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
    $synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
    $voices = @([Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices | Where-Object { $_.Language -like 'de*' })
} catch { $voices = @() }

$ears = 0
try {
    Add-Type -AssemblyName System.Speech
    if ([System.Speech.Recognition.SpeechRecognitionEngine]::InstalledRecognizers() | Where-Object { $_.Culture.Name -like 'de*' }) { $ears = 1 }
} catch { $ears = 0 }

# Windows dictation has trouble with short nautical terms. Only for explicit
# crew calls, use a German grammar. Conversations continue to use free speech.
function New-CrewRecognizer {
    $culture = [Globalization.CultureInfo]'de-DE'
    $phrases = [string[]]@(
        'Segel setzen', 'mehr Segel', 'Segel hissen', 'schneller', 'volle Fahrt',
        'alle Segel setzen', 'volle Segel', 'halbe Fahrt', 'halbe Segel', 'langsamer',
        'Segel reffen', 'weniger Segel', 'Segel bergen', 'Segel einholen', 'anhalten',
        'Leinen los', 'ablegen', 'festmachen', 'anlegen', 'Anker werfen', 'Anker lichten',
        'Anker hoch', 'Anker einholen', 'Wende', 'Halse', 'beidrehen',
        'Kurs halten', 'geradeaus', 'Ruder mittschiffs', 'Backbord', 'Steuerbord',
        'Kurs Nord', 'Kurs Nordost', 'Kurs Ost', 'Kurs Südost', 'Kurs Süd',
        'Kurs Südwest', 'Kurs West', 'Kurs Nordwest', 'zum Ziel', 'zum Wegpunkt',
        'Kurs zum Ziel', 'Ruder übernehmen', 'Feuer', 'Feuer Backbord',
        'Feuer Steuerbord', 'Breitseite', 'Backbord Feuer', 'Steuerbord Feuer',
        'reparieren', 'Schiff reparieren', 'Rumpf reparieren', 'Wunden heilen',
        'Lagebericht', 'Status', 'wie schnell', 'Feind in Sicht', 'Ausschau',
        'nicht feuern', 'kein Feuer', 'keine Breitseite', 'nicht ablegen',
        'nicht anlegen', 'nicht ankern', 'Anker nicht werfen', 'nicht wenden',
        'nicht beidrehen', 'Segel nicht setzen', 'nicht schießen'
    )
    $choices = [System.Speech.Recognition.Choices]::new($phrases)
    $builder = [System.Speech.Recognition.GrammarBuilder]::new()
    $builder.Culture = $culture
    $builder.Append($choices)
    $crew = [System.Speech.Recognition.SpeechRecognitionEngine]::new($culture)
    $crew.LoadGrammar([System.Speech.Recognition.Grammar]::new($builder))
    return $crew
}

$list = ($voices | ForEach-Object { $_.DisplayName + ':' + $_.Gender }) -join '|'
$writer.WriteLine("READY`t$ears`t$list")

while ($null -ne ($line = $reader.ReadLine())) {
    $part = $line.Split("`t")
    if ($part.Count -lt 3) { continue }
    try {
        if ($part[0] -eq 'SAY') {
            $text = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part[6]))
            $voice = $voices | Where-Object { $_.DisplayName -eq $part[2] } | Select-Object -First 1
            if ($voice) { $synth.Voice = $voice }
            $safe = [Security.SecurityElement]::Escape($text)
            $ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='de-DE'><prosody pitch='$($part[3])%' rate='$($part[4])'>$safe</prosody></speak>"
            $stream = Wait-Operation ($synth.SynthesizeSsmlToStreamAsync($ssml)) ([Windows.Media.SpeechSynthesis.SpeechSynthesisStream])
            $size = [uint32]$stream.Size
            $data = New-Object Windows.Storage.Streams.DataReader $stream.GetInputStreamAt(0)
            [void](Wait-Operation ($data.LoadAsync($size)) ([uint32]))
            $bytes = New-Object byte[] $size
            $data.ReadBytes($bytes)
            $data.Dispose()
            $stream.Dispose()
            [IO.File]::WriteAllBytes($part[5], $bytes)
            $writer.WriteLine("SAID`t$($part[1])")
        }
        elseif ($part[0] -eq 'HEAR') {
            $crewMode = $part.Count -gt 3 -and $part[3] -eq 'CREW'
            if ($crewMode) {
                if (-not $orders) { $orders = New-CrewRecognizer }
                $engine = $orders
            } else {
                if (-not $dictation) {
                    $dictation = New-Object System.Speech.Recognition.SpeechRecognitionEngine ([Globalization.CultureInfo]'de-DE')
                    $dictation.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar))
                }
                $engine = $dictation
            }
            $words = @()
            try {
                $engine.SetInputToWaveFile($part[2])
                while ($result = $engine.Recognize()) {
                    if ($crewMode) {
                        if ($result.Confidence -ge 0.30) { $words += $result.Text }
                        break
                    }
                    $words += $result.Text
                }
            } finally { $engine.SetInputToNull() }
            $answer = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes(($words -join ' ')))
            $writer.WriteLine("HEARD`t$($part[1])`t$answer")
        }
    } catch {
        $writer.WriteLine("ERROR`t$($part[1])`t" + [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes([string]$_)))
    }
}
