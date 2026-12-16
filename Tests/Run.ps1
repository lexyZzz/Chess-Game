$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $version = (Get-Content ProjectSettings/ProjectVersion.txt -First 1).Split(' ')[1]
    $mono = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\MonoBleedingEdge"
    New-Item Temp -ItemType Directory -Force | Out-Null
    & "$mono\bin\mono.exe" "$mono\lib\mono\4.5\csc.exe" /nologo /out:Temp/ChessTests.exe Assets/Chess/Position.cs Assets/Chess/Match.cs Assets/Chess/ReviewEngine.cs Tests/ChessTests.cs
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & "$mono\bin\mono.exe" Temp/ChessTests.exe
    if ($LASTEXITCODE) { throw 'Chess tests failed' }
} finally {
    Pop-Location
}

