param(
    [switch]$Development,
    # a build for players: no cheat window, no PerfProbe (BuildAndroid's -release -> CB_RELEASE)
    [switch]$Release,
    # the Google Play upload (Design/RELEASE_PLAN.md): an .aab with an install-time asset pack, no cheats, signed with
    # the upload key from CB_KEYSTORE / CB_KEYSTORE_PASS / CB_KEY_ALIAS / CB_KEY_PASS, versionCode = git commit count
    [switch]$Store
)

# Builds the Android APK through CityBuilder.EditorTools.BuildAndroid.
#
# Requires Android Build Support to be installed for this exact editor version -- Unity Hub ->
# 6000.5.4f1 -> Add modules -> Android Build Support (with SDK/NDK Tools and OpenJDK). Without it
# the run fails immediately with "Unable to find a build target".
#
# The FIRST IL2CPP build takes 10-20 minutes; later ones are much faster. -Development produces a
# separate APK carrying the profiler, so both can sit on the phone at once.

$ErrorActionPreference = 'Continue'
# the project and the editor found as run.ps1 finds them (the machine moved to G: and D:\unity), and
# only an editor that has Android Build Support
$project = (Resolve-Path "$PSScriptRoot/../..").Path.Replace('\', '/')
$version = ((Get-Content "$project/ProjectSettings/ProjectVersion.txt" | Select-String 'm_EditorVersion:') -split ':\s*')[1].Trim()
$unity = $env:UNITY_EXE
if (-not $unity) {
    $unity = @("C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe", "D:\unity\$version-x86_64\Editor\Unity.exe", "D:\unity\$version\Editor\Unity.exe") |
        Where-Object { Test-Path (Join-Path (Split-Path $_) 'Data\PlaybackEngines\AndroidPlayer') } | Select-Object -First 1
}
if (-not $unity) { throw "Unity $version with Android Build Support not found: Unity Hub -> $version -> Add modules -> Android Build Support (+ OpenJDK, SDK/NDK), or set UNITY_EXE" }
New-Item -ItemType Directory -Force "$project/RunLogs" | Out-Null

# No -quit: BuildAndroid.Run exits the editor itself, with 0 or 1 depending on the build. Passing
# both makes Unity return -1 even on a perfectly good build, which had the wrapper reporting FAILED
# over a finished APK.
$unityArgs = @(
    '-batchmode', '-nographics',
    '-projectPath', $project,
    '-buildTarget', 'Android',
    '-executeMethod', 'CityBuilder.EditorTools.BuildAndroid.Run',
    '-logFile', "$project/RunLogs/android_build.log"
)

if ($Development) { $unityArgs += '-development' }
if ($Release) { $unityArgs += '-release' }
if ($Store) {
    if (-not $env:CB_KEYSTORE -or -not (Test-Path $env:CB_KEYSTORE)) { throw "-Store needs CB_KEYSTORE (the upload .keystore, kept OUTSIDE the repo) and CB_KEYSTORE_PASS / CB_KEY_ALIAS / CB_KEY_PASS" }
    $code = [int](git -C $project rev-list --count HEAD)
    $unityArgs += @('-store', '-versionCode', "$code")
}

Write-Output "=== android build ($(if ($Development) { 'development' } elseif ($Release) { 'release, no cheats' } else { 'release' })) : $(Get-Date -Format o) ==="
# WaitForExit, not -Wait: -Wait waits on Unity's helper processes too, which can outlive it and
# leave this script hanging over a finished build.
$p = Start-Process -FilePath $unity -ArgumentList $unityArgs -PassThru
$p.WaitForExit()
Write-Output "=== done, exit $($p.ExitCode) : $(Get-Date -Format o) ==="

if ($p.ExitCode -ne 0) {
    Write-Output 'FAILED -- last errors from the log:'
    Select-String -Path "$project/RunLogs/android_build.log" -Pattern 'error|Error|BuildFailedException|Unable to find' | Select-Object -Last 20
} else {
    if ($Store) {
        Get-ChildItem "$project/Builds/Android" -Filter *.aab -ErrorAction SilentlyContinue |
            Select-Object Name, @{ Name = 'MB'; Expression = { [math]::Round($_.Length / 1MB, 1) } }, LastWriteTime
        Write-Output "versionCode $code -- upload Builds/Android/CityCraft.aab in Play Console"
        # the install = base + the install-time data pack; the user's ceiling is 99 MB (2026-11-28,
        # Design/features/download-size.md) -- the fast-follow packs do not count
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead("$project/Builds/Android/CityCraft.aab")
        $mods = @{}
        foreach ($e in $zip.Entries) { $m = $e.FullName.Split('/')[0]; $mods[$m] = $mods[$m] + $e.CompressedLength }
        $zip.Dispose()
        # in Google's megabytes (1 000 000 bytes): Play Console showed 96.4 MB for an install this script called 92.4
        $install = ($mods['base'] + $mods['UnityDataAssetPack']) / 1000000
        foreach ($m in ($mods.Keys | Where-Object { $_ -eq 'base' -or $_ -like '*Pack' -or $_ -like '*Content' } | Sort-Object)) { if ($mods[$m]) { Write-Output ("  {0,-20} {1,6:N1} MB" -f $m, ($mods[$m] / 1000000)) } }
        if ($install -gt 99) { Write-Output ("INSTALL {0:N1} MB -- OVER THE 99 MB CEILING: move content to the download pack" -f $install) }
        else { Write-Output ("install {0:N1} MB (ceiling 99)" -f $install) }
        # the native symbols for Crashlytics (Play Console reads its copy from inside the bundle): the zip Unity wrote
        # beside the .aab, unpacked and uploaded with the Firebase CLI (firebase.cmd login once per machine); the app id
        # comes from Assets/google-services.json, which is not in the repo
        $symbols = Get-ChildItem "$project/Builds/Android" -Filter *.symbols.zip -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
        $services = "$project/Assets/google-services.json"
        $firebase = Get-Command firebase.cmd -ErrorAction SilentlyContinue
        if (-not $symbols) { Write-Output 'NO .symbols.zip next to the bundle -- Crashlytics will show native crashes without names' }
        elseif (-not (Test-Path $services) -or -not $firebase) { Write-Output "symbols: $($symbols.Name) -- NOT sent to Crashlytics (needs Assets/google-services.json and firebase.cmd)" }
        else {
            $appId = ((Get-Content $services -Raw | ConvertFrom-Json).client | Select-Object -First 1).client_info.mobilesdk_app_id
            $dir = "$project/RunLogs/symbols"
            if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
            Expand-Archive $symbols.FullName -DestinationPath $dir
            # the CLI runs a Java tool: Unity's own OpenJDK if no JAVA_HOME is set
            if (-not $env:JAVA_HOME) { $env:JAVA_HOME = Join-Path (Split-Path $unity) 'Data\PlaybackEngines\AndroidPlayer\OpenJDK' }
            & $firebase.Source crashlytics:symbols:upload "--app=$appId" $dir
            Write-Output "symbols: $($symbols.Name) sent to Crashlytics (exit $LASTEXITCODE)"
        }
        return
    }
    $apkName = if ($Development) { 'CityBuilding-dev.apk' } else { 'CityBuilding.apk' }
    $apkPath = Join-Path "$project/Builds/Android" $apkName

    Get-ChildItem "$project/Builds/Android" -Filter *.apk -ErrorAction SilentlyContinue |
        Select-Object Name, @{ Name = 'MB'; Expression = { [math]::Round($_.Length / 1MB, 1) } }, LastWriteTime

    # Every successful build goes to the phone that is going to test it. Part of the build, not a
    # step anyone has to remember: a build nobody installs teaches nobody anything.
    # The user's test folder holds only the latest build: older APKs there go, other builds stay.
    $deliver = 'D:\Builds CB'
    if ((Test-Path $apkPath) -and (Test-Path $deliver)) {
        Get-ChildItem $deliver -Filter *.apk | Remove-Item -Force
        Copy-Item $apkPath $deliver
        Write-Output "copied to $deliver"
    }
    # no Telegram any more (the user, 2026-11-18: «исключи отправку в телеграмм, она больше не нужна»):
    # the APK goes to D:\Builds CB and onto the phone over adb
}
