# MarkVibe workflows

Open the repository Actions tab when the owner requests a CI run. Both workflows use manual dispatch.

| Workflow | Selection | Result |
| --- | --- | --- |
| Verify MarkVibe | Rapida defaults to Windows. RapidaLinux selects Linux. RapidaTutte selects both. InterfacciaWindows and Completa select their Windows profiles. | Verification reports |
| Package MarkVibe for Windows | Debug x64 by default. Select Release, ARM64 or both architectures when requested. Supply a four-part version. | Selected Windows packages, checksums and build metadata |

For an explicitly requested local check use `scripts/check.ps1 -Profile <profile>`. For an explicitly requested package use `scripts/package-windows.ps1`. The developer machine's local Release x64 delivery follows [AGENTS.md](../../AGENTS.md).

A successful run replaces previous artifacts for the same workflow, branch, channel and target once all its artifacts are available. A combined Windows package has a separate target from a single-architecture package. GitHub expiration still applies. Existing artifacts with older names expire under their original retention settings.
