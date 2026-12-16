$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$tmp="$env:TEMP\MM-Crimson-Capsule"
$env:PYTHONPATH="$env:TEMP\crimson-render-libs"
$python=(Get-ChildItem "$HOME\.cache\codex-runtimes" -Filter python.exe -Recurse | Select-Object -First 1).FullName
$ff=& $python -c "import imageio_ffmpeg as ff;print(ff.get_ffmpeg_exe())"
$font="../../../Assets/RoyalAves/Fonts/LilitaOne-Regular.ttf"
$filter="[1:v]scale=590:590:flags=lanczos[l];[2:v]scale=590:590:flags=lanczos[r];[0:v][l]overlay=32:86[tmp];[tmp][r]overlay=658:86,drawbox=x=639:y=46:w=2:h=580:color=0x455988:t=fill,drawtext=fontfile='$font':text='Em repouso':x=327-tw/2:y=40:fontsize=37:fontcolor=0xb2e7ff,drawtext=fontfile='$font':text='Ao ativar':x=953-tw/2:y=40:fontsize=37:fontcolor=0xffdf92"
& $ff -v error -y -f lavfi -i "color=c=0x17274d:s=1280x686,format=rgb24" -i Bomba1.png -i Bomba80.png -filter_complex $filter -frames:v 1 Bomba.png
& $ff -v error -y -f lavfi -i "color=c=0x17274d:s=720x720:r=30,format=rgb24" -framerate 30 -start_number 1 -i "$tmp\blender\f%04d.png" -filter_complex "[0:v][1:v]overlay=shortest=1:format=rgb,format=yuv420p" -frames:v 120 -c:v libx264 -threads 4 -crf 14 -movflags +faststart Bomba_Rubi.mp4
if(Test-Path "$env:LOCALAPPDATA\MagicMailRubyTest1214\render\f120.png"){
    & $ff -v error -y -framerate 30 -start_number 0 -i "$env:LOCALAPPDATA\MagicMailRubyTest1214\render\f%03d.png" -frames:v 120 -c:v libx264 -pix_fmt yuv420p -threads 4 -crf 13 -movflags +faststart Unity.mp4
}
