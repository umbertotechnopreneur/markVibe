# VBWR B
# Project: MarkVibe | Creator: Umberto Giacobbi
# Modified with AI: OpenAI Codex; select the owner's official signing certificate
# Human guidance: use the personal Certum certificate for local Windows packages
# Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
# VBWR E

<# .SYNOPSIS
Select the owner's valid Certum code-signing certificate without changing the store.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$configured = [Environment]::GetEnvironmentVariable('VIBEWARE_RELEASE_CERTIFICATE_THUMBPRINT', 'Process')
if ($configured -and $configured -notmatch '^[0-9a-fA-F]{40}$') {
    throw 'VIBEWARE_RELEASE_CERTIFICATE_THUMBPRINT must contain 40 hexadecimal characters.'
}
$now = Get-Date
$certificates = @(Get-ChildItem Cert:\CurrentUser\My | Where-Object {
    $_.Subject -match '(^|,\s*)CN=Open Source Developer Umberto Giacobbi(,|$)' -and
    $_.Issuer -match '(^|,\s*)CN=Certum[^,]*(,|$)' -and
    $_.Subject -cne $_.Issuer -and $_.HasPrivateKey -and
    $_.NotBefore -le $now -and $_.NotAfter -gt $now -and
    @($_.EnhancedKeyUsageList | Where-Object { $_.ObjectId -eq '1.3.6.1.5.5.7.3.3' }).Count -gt 0 -and
    (-not $configured -or $_.Thumbprint -ieq $configured)
})
if ($certificates.Count -ne 1) {
    throw 'Expected exactly one valid personal Certum code-signing certificate with a private key. Connect SimplySign or set the official certificate thumbprint.'
}
$certificates[0]
