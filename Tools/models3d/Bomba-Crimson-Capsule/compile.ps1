param([switch]$Main)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot\..\..\..").Path
Set-Location -LiteralPath $repo
$dotnetDir='C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Data\DotNetSdk'
$compiler=Get-ChildItem -Path "$dotnetDir\sdk" -Recurse -Filter csc.dll | Select-Object -First 1
$out="$env:LOCALAPPDATA\MagicMailRubyTest1214\Compile31"
New-Item -ItemType Directory -Force $out | Out-Null
$dag='Library/Bee/artifacts/1900b0aE.dag'
foreach($name in @('Assembly-CSharp','Assembly-CSharp-Editor')){
    $rsp=[IO.File]::ReadAllText("$repo/$dag/$name.rsp")
    $rsp=$rsp.Replace("$dag/$name.dll","$out/$name.dll").Replace("$dag/$name.ref.dll","$out/$name.ref.dll").Replace("$dag/Assembly-CSharp.ref.dll","$out/Assembly-CSharp.ref.dll")
    if(!$Main){
        Get-ChildItem "$PSScriptRoot/Candidate/Assets" -Recurse -File -Filter '*.cs' | ForEach-Object {
            $path=$_.FullName.Substring("$PSScriptRoot\Candidate\".Length).Replace('\','/')
            $rsp=$rsp.Replace('"'+$path+'"','"'+$_.FullName+'"')
        }
    }
    [IO.File]::WriteAllText("$out/$name.rsp",$rsp)
    & "$dotnetDir/dotnet.exe" $compiler.FullName /noconfig "@$out/$name.rsp" *> "$out/$name.log"
    $exit=$LASTEXITCODE
    Write-Output "$name result $exit"
    if($exit -ne 0){Get-Content "$out/$name.log" -TotalCount 14;exit $exit}
}
