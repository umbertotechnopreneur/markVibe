# VBWR B
# Project: MarkVibe | Creator: Umberto Giacobbi
# Modified with AI: OpenAI Codex; adapt the shared Certum signer for MarkVibe packages
# Human guidance: use the official personal certificate and timestamp
# Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
# VBWR E

# Sign or verify Windows files using the pinned Certum certificate.
[CmdletBinding(DefaultParameterSetName = 'Sign')]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string[]]$Path,

    [Parameter(Mandatory)]
    [string]$ExpectedThumbprint,

    [Parameter(Mandatory, ParameterSetName = 'Verify')]
    [switch]$VerifyOnly,

    [Parameter(ParameterSetName = 'Sign')]
    [switch]$ReplaceExistingSignature
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if ($ExpectedThumbprint -notmatch '\A[0-9a-fA-F]{40}\z') {
    throw 'ExpectedThumbprint must contain exactly 40 hexadecimal characters.'
}
$ExpectedThumbprint = $ExpectedThumbprint.ToUpperInvariant()
$timestampUrl = 'http://time.certum.pl'

$signToolCommand = Get-Command signtool.exe -CommandType Application -ErrorAction SilentlyContinue |
    Select-Object -First 1
$signTool = if ($signToolCommand) { $signToolCommand.Source } else { $null }
if (-not $signTool -and ${env:ProgramFiles(x86)}) {
    $sdk = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin'
    $signTool = Get-ChildItem -LiteralPath $sdk -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName 'x64/signtool.exe' } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
}
if (-not $signTool) {
    throw 'Install Windows SDK SignTool or make signtool.exe available on PATH.'
}

function Confirm-ReleaseSignature {
    param([string]$FilePath, $Signature)

    if ([IO.Path]::GetExtension($FilePath) -in @('.msix', '.msixbundle')) {
        & $signTool verify /pa /all /tw /v $FilePath
        if ($LASTEXITCODE -ne 0) {
            throw "SignTool verification failed for '$FilePath' with exit code $LASTEXITCODE."
        }
        return
    }
    if ($Signature.Status -ne 'Valid' -or $Signature.SignatureType -ne 'Authenticode') {
        throw "Expected a valid embedded Authenticode signature for '$FilePath'. Windows reported $($Signature.Status) ($($Signature.SignatureType))."
    }
    if ($Signature.SignerCertificate.Issuer -notmatch 'Certum' -or $Signature.SignerCertificate.Subject -notmatch 'Umberto Giacobbi') {
        throw "The signer for '$FilePath' is not Umberto Giacobbi's personal Certum certificate."
    }
    if ($Signature.SignerCertificate.Thumbprint -ne $ExpectedThumbprint) {
        throw "Signer for '$FilePath' does not match the required certificate $ExpectedThumbprint."
    }
    if (-not $Signature.TimeStamperCertificate) {
        throw "The signature on '$FilePath' has no timestamp."
    }

    & $signTool verify /pa /all /tw /v $FilePath
    if ($LASTEXITCODE -ne 0) {
        throw "SignTool verification failed for '$FilePath' with exit code $LASTEXITCODE."
    }
}

$storeCertificate = $null
foreach ($releasePath in $Path) {
    $file = Get-Item -LiteralPath $releasePath
    if ($file -isnot [IO.FileInfo] -or $file.Extension -notin @('.exe', '.dll', '.msi', '.msix', '.msixbundle')) {
        throw "Specify an application-owned Windows executable or package: $releasePath"
    }

    $isPackage = $file.Extension -in @('.msix', '.msixbundle')
    $signature = if ($isPackage) { $null } else { Get-AuthenticodeSignature -LiteralPath $file.FullName }
    if ($VerifyOnly) {
        if ($isPackage) {
            throw 'Standalone pinned-signer verification for MSIX packages is not supported by this helper.'
        }
        Confirm-ReleaseSignature -FilePath $file.FullName -Signature $signature
        continue
    }
    if ($isPackage) {
        $archive = [IO.Compression.ZipFile]::OpenRead($file.FullName)
        try {
            if ($archive.GetEntry('AppxSignature.p7x')) {
                throw "Preserving the existing package signature on '$($file.FullName)'."
            }
        } finally {
            $archive.Dispose()
        }
    } elseif ($signature.Status -ne 'NotSigned') {
        try {
            Confirm-ReleaseSignature -FilePath $file.FullName -Signature $signature
            continue
        } catch {
            if (-not $ReplaceExistingSignature) {
                throw "Preserving the existing signature on '$($file.FullName)'. $($_.Exception.Message) Use -ReplaceExistingSignature to explicitly replace it."
            }
        }
    }

    if (-not $storeCertificate) {
        $storeCertificate = Get-Item -LiteralPath "Cert:/CurrentUser/My/$ExpectedThumbprint" -ErrorAction SilentlyContinue
        if (-not $storeCertificate -or -not $storeCertificate.HasPrivateKey) {
            throw "Connect SimplySign Desktop in this Windows account to use certificate $ExpectedThumbprint."
        }
        if ($storeCertificate.Subject -notmatch '(^|,\s*)CN=Open Source Developer Umberto Giacobbi(,|$)' -or
            $storeCertificate.Issuer -notmatch '(^|,\s*)CN=Certum[^,]*(,|$)' -or
            $storeCertificate.Subject -ceq $storeCertificate.Issuer) {
            throw 'The selected certificate is not the personal Certum signing certificate.'
        }
        $now = Get-Date
        if ($now -lt $storeCertificate.NotBefore -or $now -gt $storeCertificate.NotAfter) {
            throw "Certificate $ExpectedThumbprint is outside its validity period for signing."
        }
    }

    # Preserve the input if signing or timestamp validation fails.
    $staged = Join-Path $file.DirectoryName ('.release-sign-' + [guid]::NewGuid().ToString('N') + $file.Extension)
    try {
        [IO.File]::Copy($file.FullName, $staged)
        & $signTool sign /s My /sha1 $ExpectedThumbprint /fd SHA256 /tr $timestampUrl /td SHA256 $staged
        if ($LASTEXITCODE -ne 0) {
            throw "SignTool signing failed for '$($file.FullName)' with exit code $LASTEXITCODE."
        }

        $stagedSignature = if ($isPackage) { $null } else { Get-AuthenticodeSignature -LiteralPath $staged }
        Confirm-ReleaseSignature -FilePath $staged -Signature $stagedSignature
        [IO.File]::Replace($staged, $file.FullName, [NullString]::Value)
    } finally {
        [IO.File]::Delete($staged)
    }
}
