$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'RestartSmoke.csproj'
$work = [IO.Directory]::CreateTempSubdirectory('PalTrainer-RestartSmoke-').FullName
foreach ($version in '1.0.0','2.0.0') {
    $out = Join-Path $work $version
    dotnet publish $project -c Release "-p:Version=$version" -p:DebugType=None -o $out
    if ($LASTEXITCODE -ne 0) { throw 'publish failed' }
    New-Item -ItemType Directory -Path "$out/Assets/MapData" -Force | Out-Null
    foreach ($file in 'TrainerExpBridge_1_4_11.dll','Assets/T_WorldMap.png','Assets/MapData/pois.json') {
        Set-Content -LiteralPath "$out/$file" -Value $version
    }
}
Set-Content -LiteralPath "$work/2.0.0/Assets/MapData/NOTICE.txt" -Value "new"
Compress-Archive -Path "$work/2.0.0/*" -DestinationPath "$work/next.zip"
foreach ($mode in 'success','failure') {
    $root = Join-Path $work "Install $mode"
    Copy-Item -LiteralPath "$work/1.0.0" -Destination $root -Recurse
    Copy-Item -LiteralPath "$work/next.zip" -Destination $root
    Set-Content -LiteralPath "$root/fixture.txt" -Value 'preserve'
    $marker = "ready.txt"
    $expected = '2.0.0'
    if ($mode -eq 'failure') {
        Set-Content -LiteralPath "$root/fail.txt" -Value 'test'
        $marker = "restored.txt"
        $expected = '1.0.0'
    }
    $proc = Start-Process -FilePath "$root/PalTrainer.exe" -ArgumentList install -WindowStyle Hidden -PassThru
    if (!$proc.WaitForExit(30000) -or $proc.ExitCode -ne 0) { throw "parent failed $root" }
    for ($i=0; $i -lt 900 -and !(Test-Path "$root/$marker"); $i++) {
        if ($mode -eq 'success' -and (Test-Path "$root/PalTrainer-backups/*/update-error.txt")) {
            throw (Get-Content "$root/PalTrainer-backups/*/update-error.txt")
        }
        Start-Sleep -Milliseconds 200
    }
    if (!(Test-Path "$root/$marker")) {throw "O teste não recebeu confirmação. Verifique se o Windows aguarda uma decisão em $root"}
    if ((Get-Content -LiteralPath "$root/$marker") -ne [IO.Path]::GetFullPath("$root/PalTrainer.exe")) {throw 'wrong path'}
    if ((Get-Content -LiteralPath "$root/fixture.txt") -ne 'preserve') {throw 'configuration overwritten'}
    $backup = (Get-ChildItem "$root/PalTrainer-backups" -Directory | Select-Object -First 1).FullName
    foreach ($file in Get-ChildItem "$work/1.0.0" -Recurse -File) {
        $key = [IO.Path]::GetRelativePath("$work/1.0.0",$file.FullName)
        if ((Get-FileHash "$work/$expected/$key").Hash -ne (Get-FileHash "$root/$key").Hash) {throw "wrong version $key"}
        if ((Get-FileHash $file.FullName).Hash -ne (Get-FileHash "$backup/$key").Hash) {throw "wrong backup $key"}
    }
    if ((Test-Path "$root/Assets/MapData/NOTICE.txt") -ne ($mode -eq 'success')) {throw 'new file rollback'}
    Write-Output "Restart $mode OK, same path, hashes, backup and configuration verified"
}
Start-Sleep -Milliseconds 600
if ([IO.Path]::GetDirectoryName($work) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
    [IO.Path]::GetFileName($work).StartsWith('PalTrainer-RestartSmoke-')) {
    Remove-Item -LiteralPath $work -Recurse -Force
}
