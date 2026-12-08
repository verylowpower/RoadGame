param()

$ErrorActionPreference = 'Stop'

$repoRoot = (git rev-parse --show-toplevel).Trim()
if (-not $repoRoot) {
    throw "Could not determine Git repository root."
}

Push-Location $repoRoot
try {
    Write-Host "1/4 Installing Git LFS..."
    $postCheckoutPath = Join-Path $repoRoot ".git\hooks\post-checkout"
    $postMergePath = Join-Path $repoRoot ".git\hooks\post-merge"
    $hasLfsHooks = (Test-Path $postCheckoutPath) -and (Test-Path $postMergePath) -and
        ((Get-Content $postCheckoutPath -Raw) -match 'git lfs post-checkout') -and
        ((Get-Content $postMergePath -Raw) -match 'git lfs post-merge')

    if ($hasLfsHooks) {
        git lfs install --skip-repo
    } else {
        git lfs install
    }
    if ($LASTEXITCODE -ne 0) { throw "git lfs install failed." }

    Write-Host "2/4 Running unity vcs doctor --fix..."
    unity vcs doctor --fix
    if ($LASTEXITCODE -ne 0) { throw "unity vcs doctor --fix failed." }

    Write-Host "3/4 Configuring UnityYAMLMerge..."
    unity vcs merge-setup
    if ($LASTEXITCODE -ne 0) { throw "unity vcs merge-setup failed." }

    Write-Host "4/4 Installing Unity VCS hooks and RoadGame pre-commit guard..."
    unity vcs hooks install
    if ($LASTEXITCODE -ne 0) { throw "unity vcs hooks install failed." }

    $preCommitPath = Join-Path $repoRoot ".git\hooks\pre-commit"
    $beginMarker = "# BEGIN ROADGAME PRE-COMMIT GUARD"
    $endMarker = "# END ROADGAME PRE-COMMIT GUARD"
    $guardBlock = @(
        ""
        $beginMarker
        'if [ -f ".github/scripts/pre-commit-guard.sh" ]; then'
        '    sh .github/scripts/pre-commit-guard.sh || exit $?'
        'fi'
        $endMarker
        ""
    ) -join "`n"

    $existing = ""
    if (Test-Path $preCommitPath) {
        $existing = [System.IO.File]::ReadAllText($preCommitPath)
    }

    if ($existing -notmatch [regex]::Escape($beginMarker)) {
        if (-not $existing) {
            $existing = "#!/bin/sh`n"
        }
        $normalized = ($existing -replace "`r`n", "`n").TrimEnd("`n") + "`n" + $guardBlock
        $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
        [System.IO.File]::WriteAllText($preCommitPath, $normalized, $utf8NoBom)
        Write-Host "Added RoadGame pre-commit guard block to .git/hooks/pre-commit."
    } else {
        Write-Host "RoadGame pre-commit guard block already present in .git/hooks/pre-commit."
    }

    Write-Host "Local Git pipeline setup completed."
}
finally {
    Pop-Location
}
