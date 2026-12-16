param([switch]$Video)
$ErrorActionPreference="Stop"
Set-Location -LiteralPath $PSScriptRoot
$python=(Get-ChildItem "$HOME\.cache\codex-runtimes" -Filter python.exe -Recurse | Select-Object -First 1).FullName
$env:PYTHONPATH="$env:TEMP\crimson-render-libs"
$ff= & $python -c "import imageio_ffmpeg as ff;print(ff.get_ffmpeg_exe())"
$font="../../../Assets/RoyalAves/Fonts/LilitaOne-Regular.ttf"
if (!$Video) {
    $filter="[1:v]scale=728:728:flags=lanczos[l];[2:v]scale=728:728:flags=lanczos[r];[0:v][l]overlay=20:68[tmp];[tmp][r]overlay=788:68,drawbox=x=767:y=45:w=2:h=689:color=0x425179:t=fill,drawtext=fontfile='$font':text='Acabamento anterior':x=384-tw/2:y=46:fontsize=38:fontcolor=0xc7dcff,drawtext=fontfile='$font':text='Vidro e luz interna':x=1152-tw/2:y=46:fontsize=38:fontcolor=0xffdf92"
    & $ff -v error -y -f lavfi -i "color=c=0x17274d:s=1536x792,format=rgb24" -i ../Jeweled-Cosmic-Orb-Model-5cores/Orb_Blender.png -i Orb_Blender.png -filter_complex $filter -frames:v 1 comparacao.png
} else {
    & $ff -v error -y -f lavfi -i "color=c=0x17274d:s=640x640:r=30,format=rgb24" -framerate 30 -start_number 1 -i "$env:TEMP\MM-Orb-Cristal-1614\giro\orb%04d.png" -filter_complex "[0:v][1:v]overlay=shortest=1:format=rgb,format=yuv420p" -c:v libx264 -crf 14 -threads 4 -movflags +faststart Giro.mp4
    & $python -c "import imageio_ffmpeg as ff; print(ff.count_frames_and_secs('Giro.mp4'))"
}
