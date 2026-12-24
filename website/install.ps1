& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'

    if ([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT -or
        -not [Environment]::Is64BitOperatingSystem -or
        [Environment]::OSVersion.Version.Major -lt 10) {
        throw 'NotchMuse requires 64-bit Windows 10 or 11.'
    }

    $asset = 'NotchMuse-Windows-win-x64-portable.zip'
    $release = 'https://github.com/Xiye88/NotchMuse/releases/latest/download'
    $programs = Join-Path $env:LOCALAPPDATA 'Programs'
    $destination = Join-Path $programs 'NotchMuse'
    $menu = [Environment]::GetFolderPath([Environment+SpecialFolder]::Programs)
    $shortcutPath = Join-Path $menu 'NotchMuse.lnk'
    $work = Join-Path $programs ('.notchmuse-' + [Guid]::NewGuid().ToString('N'))
    $archive = Join-Path $work $asset
    $expanded = Join-Path $work 'expanded'
    $backup = Join-Path $work 'previous'
    $previousShortcut = Join-Path $work 'previous.lnk'
    $oldProtocol = [Net.ServicePointManager]::SecurityProtocol
    $installed = $false
    $shortcutStarted = $false
    $committed = $false
    $keepBackup = $false

    try {
        [Net.ServicePointManager]::SecurityProtocol = $oldProtocol -bor [Net.SecurityProtocolType]::Tls12
        New-Item -ItemType Directory -Path $work -Force | Out-Null
        Write-Host 'Downloading NotchMuse for Windows...'
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "https://dl.notchmuse.com/latest/$asset" -OutFile $archive
        } catch {
            Write-Host 'Retrying from GitHub Releases...'
            Invoke-WebRequest -UseBasicParsing -Uri "$release/$asset" -OutFile $archive
        }

        $sums = Join-Path $work 'SHA256SUMS.txt'
        $available = $false
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "$release/SHA256SUMS.txt" -OutFile $sums
            $available = $true
        } catch {
            Write-Warning 'SHA256SUMS.txt unavailable. Continuing without checksum verification.'
        }
        if ($available) {
            $pattern = '^([a-fA-F0-9]{64})\s+\*?(?:\./)?' + [regex]::Escape($asset) + '\s*$'
            $hashes = @(Get-Content -LiteralPath $sums | ForEach-Object {
                if ($_ -cmatch $pattern) { $Matches[1] }
            })
            if ($hashes.Count -ne 1) { throw "Missing, invalid or ambiguous checksum for $asset." }
            $actual = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
            if ($actual -ne $hashes[0]) { throw 'SHA-256 mismatch. Installation aborted.' }
            Write-Host 'SHA-256 verified.'
        }

        Expand-Archive -LiteralPath $archive -DestinationPath $expanded
        $executables = @(Get-ChildItem -LiteralPath $expanded -Filter 'NotchMuse.exe' -File -Recurse)
        if ($executables.Count -ne 1) { throw 'Expected one NotchMuse.exe in the portable archive.' }
        $source = $executables[0].DirectoryName
        $exe = Join-Path $destination 'NotchMuse.exe'
        New-Item -ItemType Directory -Path $menu -Force | Out-Null
        if (Test-Path -LiteralPath $shortcutPath) {
            Copy-Item -LiteralPath $shortcutPath -Destination $previousShortcut
        }
        $shell = New-Object -ComObject WScript.Shell
        $running = @(Get-Process -Name NotchMuse -ErrorAction SilentlyContinue)
        Stop-Process -Name NotchMuse -Force -ErrorAction SilentlyContinue
        foreach ($process in $running) {
            if (-not $process.WaitForExit(10000)) { throw 'Quit NotchMuse and run the installer again.' }
        }
        if (Test-Path -LiteralPath $destination) {
            Move-Item -LiteralPath $destination -Destination $backup
        }
        Move-Item -LiteralPath $source -Destination $destination
        $installed = $true
        $shortcut = $shell.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = $exe
        $shortcut.Arguments = ''
        $shortcut.WorkingDirectory = $destination
        $shortcut.IconLocation = "$exe,0"
        $shortcutStarted = $true
        $shortcut.Save()
        $committed = $true
        Write-Host "Installed NotchMuse at $exe"
        Write-Host 'Launch NotchMuse from the Start menu or run the executable above.'
    } finally {
        [Net.ServicePointManager]::SecurityProtocol = $oldProtocol
        if (-not $committed) {
            try {
                if ($installed) { Remove-Item -LiteralPath $destination -Recurse -Force }
                if (Test-Path -LiteralPath $backup) {
                    Move-Item -LiteralPath $backup -Destination $destination
                }
                if ($shortcutStarted) {
                    if (Test-Path -LiteralPath $previousShortcut) {
                        Copy-Item -LiteralPath $previousShortcut -Destination $shortcutPath -Force
                    } else {
                        Remove-Item -LiteralPath $shortcutPath -Force -ErrorAction SilentlyContinue
                    }
                }
            } catch {
                $keepBackup = $true
                Write-Warning "Rollback incomplete. Recovery files retained at $work. $_"
            }
        }
        if (-not $keepBackup -and (Test-Path -LiteralPath $work)) {
            Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Continue
        }
    }
}
