param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("preflight", "manifest", "consume", "compare-dir")]
    [string]$Mode,

    [string]$Version = "",
    [string]$ExpectedTag = "",
    [string]$ExpectedCommit = "",
    [string]$PackagesDir = "artifacts\packages",
    [ValidateSet("local", "nuget")]
    [string]$SourceMode = "local",
    [string]$CompareDir = "",
    [string]$ExpectedDllManifest = "",
    [string]$ExpectedPkgManifest = "",
    [switch]$DryRun,
    [switch]$RequireCleanTree,
    [switch]$VerifySignature
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$PackageIds = @(
    "Antd.Wpf.Tokens",
    "Antd.Wpf.Theme",
    "Antd.Wpf.Icons",
    "Antd.Wpf.Controls"
)

function Get-RepoRoot {
    $dir = (Get-Location).Path
    while ($dir) {
        if (Test-Path (Join-Path $dir "Antd.Wpf.sln")) { return $dir }
        $parent = Split-Path $dir -Parent
        if ($parent -eq $dir) { break }
        $dir = $parent
    }
    throw "Cannot locate repository root (Antd.Wpf.sln)."
}

function Get-PropsVersion([string]$root) {
    $props = Get-Content (Join-Path $root "src\Directory.Build.props") -Raw
    if ($props -notmatch '<Version>([^<]+)</Version>') {
        throw "Cannot locate <Version> in src/Directory.Build.props."
    }
    return $Matches[1].Trim()
}

function Get-StreamSha256([System.IO.Stream]$stream) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $sha.ComputeHash($stream)
        return ([BitConverter]::ToString($bytes).Replace("-", "")).ToLowerInvariant()
    } finally {
        $sha.Dispose()
    }
}

function Get-FileSha256([string]$path) {
    $fs = [System.IO.File]::OpenRead($path)
    try { return Get-StreamSha256 $fs }
    finally { $fs.Dispose() }
}

function Inspect-Nupkg([string]$nupkgPath) {
    $zip = [System.IO.Compression.ZipFile]::OpenRead($nupkgPath)
    try {
        $nuspecEntry = $zip.Entries | Where-Object { $_.FullName -like "*.nuspec" } | Select-Object -First 1
        if (-not $nuspecEntry) { throw "Missing .nuspec in $nupkgPath" }

        $sr = New-Object System.IO.StreamReader($nuspecEntry.Open())
        try { [xml]$xml = $sr.ReadToEnd() }
        finally { $sr.Dispose() }

        $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
        $ns.AddNamespace("n", $xml.DocumentElement.NamespaceURI)
        $id = $xml.SelectSingleNode("//n:metadata/n:id", $ns).InnerText.Trim()
        $ver = $xml.SelectSingleNode("//n:metadata/n:version", $ns).InnerText.Trim()
        $repoNode = $xml.SelectSingleNode("//n:metadata/n:repository", $ns)
        $commit = if ($repoNode -and $repoNode.Attributes["commit"]) { $repoNode.Attributes["commit"].Value.Trim() } else { "" }

        $dlls = [ordered]@{}
        $dllEntries = $zip.Entries | Where-Object { $_.FullName -match '^lib/.+\.dll$' } | Sort-Object FullName
        foreach ($entry in $dllEntries) {
            $s = $entry.Open()
            try {
                $hash = Get-StreamSha256 $s
                $dlls["$id/$($entry.FullName)"] = $hash
            } finally {
                $s.Dispose()
            }
        }

        return [pscustomobject]@{
            Id        = $id
            Version   = $ver
            Commit    = $commit
            FileHash  = Get-FileSha256 $nupkgPath
            DllHashes = $dlls
        }
    } finally {
        $zip.Dispose()
    }
}

function Read-ManifestMap([string]$path) {
    $map = [ordered]@{}
    foreach ($line in (Get-Content $path)) {
        $trimmed = $line.Trim()
        if ($trimmed.Length -eq 0) { continue }
        if ($trimmed -match '^([0-9a-fA-F]{64})\s+(.+)$') {
            $map[$Matches[2].Trim()] = $Matches[1].ToLowerInvariant()
        } else {
            throw "Malformed manifest line in ${path}: $trimmed"
        }
    }
    return $map
}

$root = Get-RepoRoot
$propsVersion = Get-PropsVersion $root
if ([string]::IsNullOrWhiteSpace($Version)) { $Version = $propsVersion }

switch ($Mode) {
    "preflight" {
        Write-Host "=== Release Preflight ==="
        if ($propsVersion -ne $Version) {
            throw "Version mismatch: src/Directory.Build.props='$propsVersion', requested='$Version'."
        }
        if (-not [string]::IsNullOrWhiteSpace($ExpectedTag)) {
            $expected = "v$Version"
            if ($ExpectedTag -ne $expected) {
                throw "Tag mismatch: ExpectedTag='$ExpectedTag', Directory.Build.props expects '$expected'."
            }
        }
        if ($RequireCleanTree) {
            $dirty = git status --porcelain
            if ($dirty) {
                throw ("Working tree is not clean; refusing to build release from uncommitted changes:`n" + ($dirty -join "`n"))
            }
        }
        if (-not $DryRun) {
            if ([string]::IsNullOrWhiteSpace($env:NUGET_API_KEY)) {
                throw "NUGET_API_KEY is missing in non-dry-run release mode. Aborting BEFORE publishing any artifact."
            }
        } else {
            Write-Host "DryRun enabled: skipping NUGET_API_KEY requirement."
        }
        Write-Host "PREFLIGHT: PASS (version=$Version, dryRun=$($DryRun.IsPresent))"
    }

    "manifest" {
        Write-Host "=== Generating & Auditing Single-Build Manifests ==="
        $pkgRoot = if ([System.IO.Path]::IsPathRooted($PackagesDir)) { $PackagesDir } else { Join-Path $root $PackagesDir }
        if (-not (Test-Path $pkgRoot)) { throw "Packages directory not found: $pkgRoot" }

        if ($propsVersion -ne $Version) {
            throw "Version mismatch: Directory.Build.props='$propsVersion', requested='$Version'."
        }

        $pkgLines = New-Object System.Collections.Generic.List[string]
        $dllLines = New-Object System.Collections.Generic.List[string]
        $totalDlls = 0

        foreach ($id in $PackageIds) {
            $nupkg = Join-Path $pkgRoot "$id.$Version.nupkg"
            $snupkg = Join-Path $pkgRoot "$id.$Version.snupkg"
            if (-not (Test-Path $nupkg)) { throw "Missing package: $nupkg" }
            if (-not (Test-Path $snupkg)) { throw "Missing symbol package: $snupkg" }

            $info = Inspect-Nupkg $nupkg
            if ($info.Id -ne $id) { throw "Unexpected package id '$($info.Id)' in $nupkg" }
            if ($info.Version -ne $Version) { throw "Package version '$($info.Version)' != '$Version' in $nupkg" }
            if (-not [string]::IsNullOrWhiteSpace($ExpectedCommit)) {
                if ([string]::IsNullOrWhiteSpace($info.Commit)) {
                    throw "Missing repository.commit in $nupkg (expected $ExpectedCommit)"
                }
                if (-not $ExpectedCommit.StartsWith($info.Commit, [StringComparison]::OrdinalIgnoreCase) -and
                    -not $info.Commit.StartsWith($ExpectedCommit, [StringComparison]::OrdinalIgnoreCase)) {
                    throw "Commit mismatch in $nupkg : nuspec='$($info.Commit)' vs expected='$ExpectedCommit'"
                }
            }

            $pkgLines.Add("$($info.FileHash)  $id.$Version.nupkg")
            $snupkgHash = Get-FileSha256 $snupkg
            $pkgLines.Add("$snupkgHash  $id.$Version.snupkg")

            foreach ($k in $info.DllHashes.Keys) {
                $dllLines.Add("$($info.DllHashes[$k])  $k")
                $totalDlls++
            }
            Write-Host ("  OK {0} {1} commit={2} dlls={3}" -f $info.Id, $info.Version, $info.Commit, $info.DllHashes.Count)
        }

        if ($totalDlls -ne 7) {
            throw "Expected exactly 7 DLLs across the 4 packages, found $totalDlls."
        }

        $utf8NoBom = [Text.UTF8Encoding]::new($false)
        $pkgManifestPath = Join-Path $pkgRoot "SHA256SUMS.txt"
        $dllManifestPath = Join-Path $pkgRoot "DLL-SHA256SUMS.txt"
        [IO.File]::WriteAllText($pkgManifestPath, (($pkgLines | Sort-Object) -join "`n") + "`n", $utf8NoBom)
        [IO.File]::WriteAllText($dllManifestPath, (($dllLines | Sort-Object) -join "`n") + "`n", $utf8NoBom)
        Write-Host "MANIFEST: PASS (8 archives, $totalDlls DLLs -> $pkgManifestPath, $dllManifestPath)"
    }

    "consume" {
        Write-Host "=== Isolated Dual-TFM Consumer Check (source=$SourceMode, version=$Version) ==="
        $pkgRoot = if ([System.IO.Path]::IsPathRooted($PackagesDir)) { $PackagesDir } else { Join-Path $root $PackagesDir }
        $tempRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("antd-wpf-verify-" + [Guid]::NewGuid().ToString("N").Substring(0, 12))
        $freshCache = Join-Path $tempRoot "packages"
        $tempConfig = Join-Path $tempRoot "NuGet.Config"
        New-Item -ItemType Directory -Path $freshCache -Force | Out-Null

        try {
            # Strict packageSourceMapping:
            # - local mode: Antd.Wpf.* may ONLY come from the local candidate folder; SDK packs come from nuget.org.
            # - nuget mode: everything comes strictly from nuget.org.
            if ($SourceMode -eq "local") {
                $nugetXml = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="antd-local-candidate" value="$pkgRoot" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="antd-local-candidate">
      <package pattern="Antd.Wpf.*" />
    </packageSource>
    <packageSource key="nuget.org">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@
            } else {
                $nugetXml = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="nuget.org">
      <package pattern="Antd.Wpf.*" />
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
"@
            }
            [IO.File]::WriteAllText($tempConfig, $nugetXml, [Text.UTF8Encoding]::new($false))

            $pcDir = Join-Path $root "tools\package-check"
            $pcProj = Join-Path $pcDir "package-check.csproj"
            foreach ($sub in @("obj", "bin")) {
                $p = Join-Path $pcDir $sub
                if (Test-Path $p) { Remove-Item $p -Recurse -Force }
            }

            Write-Host "Restoring package-check into isolated cache: $freshCache"
            dotnet restore $pcProj `
                --configfile $tempConfig `
                --packages $freshCache `
                --force-evaluate `
                --no-cache `
                -p:AntdVersion=$Version `
                -p:RestoreConfigFile=$tempConfig `
                --nologo
            if ($LASTEXITCODE -ne 0) { throw "Isolated restore failed (source=$SourceMode, version=$Version)." }

            # Audit project.assets.json across both targets
            $assetsPath = Join-Path $pcDir "obj\project.assets.json"
            if (-not (Test-Path $assetsPath)) { throw "Missing project.assets.json after restore." }
            $assets = Get-Content $assetsPath -Raw | ConvertFrom-Json

            foreach ($tfm in @("net48", "net8.0-windows")) {
                $targetObj = $assets.targets.$tfm
                if (-not $targetObj) { throw "Target '$tfm' missing in project.assets.json." }
                foreach ($id in $PackageIds) {
                    $key = "$id/$Version"
                    if (-not ($targetObj.PSObject.Properties.Name -contains $key)) {
                        throw "Target '$tfm' did not resolve exact package '$key'."
                    }
                }
            }
            $folderKeys = @($assets.packageFolders.PSObject.Properties.Name)
            if ($folderKeys.Count -ne 1 -or -not $folderKeys[0].TrimEnd('\').Equals($freshCache.TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
                throw "Isolated cache breach: packageFolders=$($folderKeys -join ', ') expected=$freshCache"
            }
            Write-Host "Verified project.assets.json: both net48 and net8.0-windows resolved all 4 Antd.Wpf.* at exact $Version from isolated cache."

            # Audit every restored nupkg in the isolated cache against DLL manifest, commit, and signature
            $expectedDlls = if (-not [string]::IsNullOrWhiteSpace($ExpectedDllManifest) -and (Test-Path $ExpectedDllManifest)) {
                Read-ManifestMap $ExpectedDllManifest
            } else { $null }

            $checkedDlls = 0
            foreach ($id in $PackageIds) {
                $lowerId = $id.ToLowerInvariant()
                $cachedNupkg = Join-Path $freshCache "$lowerId\$Version\$lowerId.$Version.nupkg"
                if (-not (Test-Path $cachedNupkg)) {
                    throw "Expected cached package not found: $cachedNupkg"
                }

                if ($VerifySignature) {
                    dotnet nuget verify --all $cachedNupkg
                    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed for $cachedNupkg" }
                }

                $info = Inspect-Nupkg $cachedNupkg
                if ($info.Version -ne $Version) { throw "Cached version mismatch in $cachedNupkg" }
                if (-not [string]::IsNullOrWhiteSpace($ExpectedCommit)) {
                    if ([string]::IsNullOrWhiteSpace($info.Commit) -or
                        (-not $ExpectedCommit.StartsWith($info.Commit, [StringComparison]::OrdinalIgnoreCase) -and
                         -not $info.Commit.StartsWith($ExpectedCommit, [StringComparison]::OrdinalIgnoreCase))) {
                        throw "Cached commit mismatch in $cachedNupkg : '$($info.Commit)' vs '$ExpectedCommit'"
                    }
                }

                if ($expectedDlls) {
                    foreach ($k in $info.DllHashes.Keys) {
                        if (-not $expectedDlls.Contains($k)) {
                            throw "Unexpected DLL '$k' in $cachedNupkg"
                        }
                        if ($expectedDlls[$k] -ne $info.DllHashes[$k]) {
                            throw "DLL SHA-256 MISMATCH for '$k' : expected=$($expectedDlls[$k]) actual=$($info.DllHashes[$k])"
                        }
                        $checkedDlls++
                    }
                }
            }
            if ($expectedDlls -and $checkedDlls -ne $expectedDlls.Count) {
                throw "Checked $checkedDlls DLLs, expected $($expectedDlls.Count)."
            }
            if ($expectedDlls) {
                Write-Host "Verified all $checkedDlls inner DLL SHA-256 hashes match manifest 100%."
            }

            # Build and run both TFMs
            dotnet build $pcProj -c Release --no-restore -p:AntdVersion=$Version --nologo -v minimal
            if ($LASTEXITCODE -ne 0) { throw "package-check build failed." }

            foreach ($tfm in @("net8.0-windows", "net48")) {
                Write-Host "--- Running package-check ($tfm) ---"
                $out = dotnet run --project $pcProj -c Release -f $tfm --no-build
                $code = $LASTEXITCODE
                $out | ForEach-Object { Write-Host $_ }
                if ($code -ne 0 -or -not (($out -join "`n") -match "VERIFY: PASS")) {
                    throw "package-check ($tfm) failed (exit=$code)."
                }
            }

            Write-Host "CONSUME ($SourceMode): PASS"
        } finally {
            if (Test-Path $tempRoot) {
                Remove-Item $tempRoot -Recurse -Force -ErrorAction SilentlyContinue
            }
        }
    }

    "compare-dir" {
        Write-Host "=== Auditing Downloaded Release Attachments ==="
        if ([string]::IsNullOrWhiteSpace($CompareDir) -or -not (Test-Path $CompareDir)) {
            throw "CompareDir does not exist: $CompareDir"
        }
        $expectedPkgs = Read-ManifestMap $ExpectedPkgManifest
        $expectedDlls = Read-ManifestMap $ExpectedDllManifest

        foreach ($fileName in $expectedPkgs.Keys) {
            $full = Join-Path $CompareDir $fileName
            if (-not (Test-Path $full)) { throw "Missing release attachment: $fileName" }
            $actual = Get-FileSha256 $full
            if ($actual -ne $expectedPkgs[$fileName]) {
                throw "Release attachment SHA-256 mismatch for $fileName : expected=$($expectedPkgs[$fileName]) actual=$actual"
            }
        }

        $checkedDlls = 0
        foreach ($id in $PackageIds) {
            $nupkg = Join-Path $CompareDir "$id.$Version.nupkg"
            $info = Inspect-Nupkg $nupkg
            foreach ($k in $info.DllHashes.Keys) {
                if ($expectedDlls[$k] -ne $info.DllHashes[$k]) {
                    throw "Attachment DLL SHA-256 mismatch for $k"
                }
                $checkedDlls++
            }
        }
        if ($checkedDlls -ne $expectedDlls.Count) {
            throw "Attachment DLL count mismatch: $checkedDlls vs $($expectedDlls.Count)"
        }
        Write-Host "COMPARE-DIR: PASS ($($expectedPkgs.Count) archives, $checkedDlls DLLs verified)"
    }
}
