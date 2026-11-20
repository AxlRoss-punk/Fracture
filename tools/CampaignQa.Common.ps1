# Funciones compartidas por los runners QA de campaña. Sin efectos al cargar.
function Require([bool]$Condition,[string]$Message) { if (!$Condition) { throw $Message } }
function Select-Q456Cases([string]$Case,[bool]$HasNoN2Build) {
    if ($Case -eq 'All') {
        'Q5a-Countdown','Q5a-Loading','Q5b','Q4a-Countdown','Q4a-Loading','Q4b','Q6a','Q6b'
        if ($HasNoN2Build) { 'Q1' }
    } else {
        Require ($Case -ne 'Q1' -or $HasNoN2Build) 'Q1 requiere NoN2Build'
        $Case
    }
}
function Read-Log([string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { return '' }
    $value=Get-Content -LiteralPath $Path -Encoding UTF8 -Raw
    if ($null -eq $value) { return '' }; return $value
}
function Events([string]$Log) {
    $index=0
    foreach ($match in [regex]::Matches($Log,'(?m)^\[QA-Campaign\] (\{[^\r\n]*\})\r?$')) {
        $entry=$match.Groups[1].Value | ConvertFrom-Json
        $entry | Add-Member -NotePropertyName qaIndex -NotePropertyValue $index
        ++$index
        $entry
    }
}
function Quote-Argument([string]$Value) { '"' + (($Value -replace '(\\*)"','$1$1\"') -replace '(\\+)$','$1$1') + '"' }
function Launch([string[]]$Arguments) {
    $style=if ($Visible) { 'Normal' } else { 'Hidden' }
    Start-Process -FilePath $buildPath -WorkingDirectory (Split-Path -Parent $buildPath) -WindowStyle $style `
        -ArgumentList (($Arguments | ForEach-Object { Quote-Argument $_ }) -join ' ') -PassThru
}
function Wait-For([scriptblock]$Condition,[Diagnostics.Process[]]$Processes,[DateTime]$Deadline,[string]$Message) {
    do {
        foreach ($process in $Processes) { if ($process.HasExited) { throw "Proceso terminó: $Message" } }
        if (& $Condition) { return }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $Deadline)
    throw "Timeout: $Message"
}
function Has-Ready([string]$Path,[string]$Level,[bool]$RequireSave) {
    $entries=@(Events (Read-Log $Path))
    $ready=@($entries | Where-Object { $_.eventName -eq 'state' -and $_.level -eq $Level -and $_.phase -eq 'Playing' -and $_.ready })
    if (!$RequireSave) { return $ready.Count -gt 0 }
    return $ready.Count -gt 0 -and @($entries | Where-Object { $_.eventName -eq 'save' -and $_.level -eq $Level -and $_.saved }).Count -gt 0
}
function Resolve-QaOutput([string]$Repo,[string]$Path) {
    $root=[IO.Path]::GetFullPath((Join-Path $Repo 'QA_Salida'))
    $full=[IO.Path]::GetFullPath($(if ([IO.Path]::IsPathRooted($Path)) { $Path } else { Join-Path (Get-Location).Path $Path }))
    Require ($full.StartsWith($root + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) 'La salida debe estar dentro de QA_Salida'
    # Comprobar también ancestros existentes: un junction puede escapar del prefijo textual.
    $parent=$full
    while ($parent -and $parent.Length -ge $root.Length) {
        if (Test-Path -LiteralPath $parent) {
            Require (((Get-Item -LiteralPath $parent -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -eq 0) 'La salida QA no admite enlaces ni junctions'
        }
        $parent=Split-Path -Parent $parent
    }
    return $full
}
