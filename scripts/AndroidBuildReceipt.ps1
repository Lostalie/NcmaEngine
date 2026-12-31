#Requires -Version 7.2
# Dot-sourced by Android package tests with $tools set to the local build-tools directory.
function Assert-NcmaAndroidLibraries([IO.Compression.ZipArchive]$Archive) {
    # aapt2 lists ABI directories. Check the actual ELF64 headers and paired
    # inventories as well, including the runtime libraries supplied by .NET.
    $arm=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $x64=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($entry in $Archive.Entries) {
        if (!$entry.FullName.StartsWith('lib/',[StringComparison]::Ordinal)) { continue }
        if ($entry.FullName -cnotmatch '^lib/(arm64-v8a|x86_64)/(lib[^/\\]+\.so)$') {
            throw "Unexpected native library path $($entry.FullName)"
        }
        if ($Matches[1] -ceq 'arm64-v8a') { $set=$arm; $machine=183 }
        else { $set=$x64; $machine=62 }
        if (!$set.Add($Matches[2])) { throw "Duplicate native library $($entry.FullName)" }
        $reader=[IO.BinaryReader]::new($entry.Open())
        try { $h=$reader.ReadBytes(64) } finally { $reader.Dispose() }
        if ($h.Length -ne 64 -or [BitConverter]::ToUInt32($h,0) -ne 0x464C457F -or
            $h[4] -ne 2 -or $h[5] -ne 1 -or $h[6] -ne 1 -or
            [BitConverter]::ToUInt16($h,16) -ne 3 -or [BitConverter]::ToUInt16($h,18) -ne $machine -or
            [BitConverter]::ToUInt32($h,20) -ne 1 -or [BitConverter]::ToUInt16($h,52) -ne 64) {
            throw "Native ABI mismatch $($entry.FullName)"
        }
    }
    if (!$arm.Count -or !$arm.SetEquals($x64)) { throw 'Native library inventories differ across ABIs.' }
}

function Assert-NcmaAndroidSample($Game,[ValidateSet('Console','Guard')][string]$Sample) {
    # A new M14 author fixture receives a new ProjectId. Validate its sample
    # contract here and compare project IDs *within* the pair in Test-AndroidUpgrade.
    if ($Sample -ceq 'Guard') {
        $level='yard'; $app='org.ncma.m15.guard'; $recipe='ncma.android.scene.vulkan.v1'; $title='路灯守卫'
    } else {
        $level='console'; $app='org.ncma.m15.relay'; $recipe='ncma.android.flat.canvas.v1'; $title='灯塔控制台'
    }
    $play=@($Game.Levels | Where-Object Id -CEQ $level)
    $start=@($Game.Items | Where-Object Action -CEQ "flow.new.$level")
    if ($Game.ApplicationId -cne $app -or $Game.Recipe -cne $recipe -or $Game.Title -cne $title -or
        [guid]$Game.Project -eq [guid]::Empty -or $Game.Slot -cne 'game' -or $Game.Profile -cne 'release' -or
        $Game.Width -ne 960 -or $Game.Height -ne 540 -or $Game.Entry -cne 'title' -or
        $Game.Levels.Count -ne 2 -or $Game.Levels.Id -cnotcontains 'title' -or $play.Count -ne 1 -or
        $play[0].Points.Count -ne 1 -or $play[0].Points[0].Id -cne 'amber' -or
        $start.Count -ne 1 -or $start[0].Page -cne 'menu.title') {
        throw "Unexpected M15 sample layout for $Sample."
    }
}

function Read-NcmaAndroidBuild([string]$Folder) {
    $record = Get-Content -LiteralPath (Join-Path $Folder 'build.json') -Raw | ConvertFrom-Json
    $id = $record.target.ApplicationId
    $code = [int]$record.target.Version
    if ($record.schema -ne 1 -or $record.developmentOnly -isnot [bool] -or !$record.developmentOnly -or
        $record.renderer -cnotin 'AndroidCanvas','AndroidVulkan' -or
        ($record.target.PSObject.Properties['Renderer'] -and $record.target.Renderer -cne $record.renderer) -or
        $record.plan -cnotmatch '^[A-F0-9]{64}$' -or $record.certificate -cnotmatch '^[a-f0-9]{64}$' -or
        $id -cnotmatch '^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$' -or $code -lt 1) {
        throw 'Expected a local Android development build.'
    }
    $scene = $record.renderer -ceq 'AndroidVulkan'
    $recipe = if ($scene) { 'ncma.android.scene.vulkan.v1' } else { 'ncma.android.flat.canvas.v1' }
    $file = (Get-Item -LiteralPath (Join-Path $Folder "$id.apk")).FullName
    if ((Get-Item -LiteralPath $file).Length -ne $record.bytes -or
        (Get-FileHash -LiteralPath $file).Hash -cne $record.apk) { throw "Changed APK $file" }
    $cert = & "$tools\apksigner.bat" verify --print-certs $file
    if ($LASTEXITCODE -ne 0 -or @($cert -match 'certificate SHA-256 digest:').Count -ne 1 -or
        $cert -notcontains "Signer #1 certificate SHA-256 digest: $($record.certificate)") {
        throw "Signing certificate mismatch $file"
    }
    $manifest = & "$tools\aapt2.exe" dump badging $file
    $minimum=if ($scene) { '31' } else { '26' }
    if ($LASTEXITCODE -ne 0 -or -not $manifest[0].StartsWith("package: name='$id' versionCode='$code' ") -or
        $manifest -match 'uses-permission:' -or !($manifest -match "^native-code: 'arm64-v8a' 'x86_64'$") -or
        !($manifest -match "^targetSdkVersion:'34'$") -or
        !($manifest -match "^(minSdkVersion|sdkVersion):'$minimum'$")) {
        throw "Application identity mismatch $file"
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($file)
    try {
        Assert-NcmaAndroidLibraries $zip
        if ($record.files.Count -ne $zip.Entries.Count) { throw 'APK inventory mismatch.' }
        $names=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($item in $record.files) {
            $entry=$zip.GetEntry($item.path)
            if (!$entry -or !$names.Add($item.path) -or $item.bytes -ne $entry.Length -or
                $item.compressed -ne $entry.CompressedLength) { throw "Unexpected APK entry $($item.path)" }
        }
        if (!$scene -and ($names -match '(^|/)libNcma(Physics|AnimationKernel|Scene)\.so$|^assets/scene\.ncpak$')) {
            throw 'Unexpected 3D data in Canvas package.'
        }
        $entry = $zip.GetEntry('assets/content.ncma')
        if (!$entry -or $entry.Length -gt 16777216) { throw 'Missing or oversized content.' }
        $stream = $entry.Open()
        $copy = [IO.MemoryStream]::new()
        try { $stream.CopyTo($copy); $bytes = $copy.ToArray() }
        finally { $stream.Dispose(); $copy.Dispose() }
        $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        $game = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
        if ($hash -cne $record.content -or $game.Project -cne $record.project -or $game.Slot -cne $record.slot -or
            $game.Schema -ne 1 -or $game.Profile -cne $record.target.Profile -or
            $game.ApplicationId -cne $id -or $game.Version -ne $code -or $game.Recipe -cne $recipe -or $game.ProgressFormat -notin 1,2 -or
            $game.ProgressFormat -ne $record.target.ProgressFormat) { throw "Content mismatch $file" }
        foreach ($asset in $game.Files) {
            $entry=$zip.GetEntry('assets/'+$asset.Name)
            if (!$entry -or $entry.Length -ne $asset.Size -or $entry.Length -gt 16777216) {
                throw "Missing or changed content file $($asset.Name)"
            }
            $stream=$entry.Open()
            try { $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($digest -cne $asset.Digest) { throw "Content digest mismatch $($asset.Name)" }
        }
        if ($scene) {
            if ($record.target.Renderer -cne $record.renderer -or $record.scene -cnotmatch '^[A-F0-9]{64}$' -or
                !($manifest -match "uses-feature: name='android.hardware.vulkan.version' version='4202496'")) {
                throw 'Unexpected Vulkan package contract.'
            }
            $paths = @('Assets/scene.ncpak','Assets/ndk.license','Assets/jolt.license','Assets/eigen.license')
            foreach ($abi in 'arm64-v8a','x86_64') {
                foreach ($lib in 'libNcmaPhysics.so','libNcmaAnimationKernel.so','libNcmaScene.so') { $paths += "lib/$abi/$lib" }
            }
            foreach ($path in $paths) {
                $item = @($record.sceneFiles | Where-Object Path -CEQ $path)
                $entry = $zip.GetEntry($path.Replace('Assets/','assets/'))
                if ($item.Count -ne 1 -or !$entry -or $entry.Length -ne $item[0].Size -or $entry.Length -gt 67108864) {
                    throw "Scene file size or identity mismatch $path"
                }
                $stream = $entry.Open()
                try { $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
                finally { $stream.Dispose() }
                if ($digest -cne $item[0].Digest -or ($path -ceq 'Assets/scene.ncpak' -and $digest -cne $record.package)) {
                    throw "Scene file checksum mismatch $path"
                }
            }
        }
        return [pscustomobject]@{ record=$record; game=$game; apk=$file }
    } finally { $zip.Dispose() }
}
