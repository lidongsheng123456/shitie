param([string]$Repository = 'lidongsheng123456/shitie', [string]$GhPath = '')
$ErrorActionPreference = 'Stop'
if (-not $GhPath) {
    $command = Get-Command gh -ErrorAction SilentlyContinue
    if ($command) { $GhPath = $command.Source }
    else { $GhPath = Join-Path $env:LOCALAPPDATA 'Programs\GitHubCLI-portable\bin\gh.exe' }
}
if (-not (Test-Path -LiteralPath $GhPath)) { throw 'GitHub CLI is required.' }
$account = & $GhPath api user --jq .login
if ($LASTEXITCODE -ne 0) { throw 'Run gh auth login first.' }
if ($account -ne ($Repository -split '/')[0]) { throw 'Authenticate as the repository owner before configuring.' }
& $GhPath repo edit $Repository --description '拾贴 Shitie｜离线 Windows 剪贴板助手：分组标签、图片缩放、文件副本与持久历史。WPF，MIT 开源。' --homepage "https://github.com/$Repository/releases/latest" --default-branch main --enable-issues=true --enable-squash-merge=true --delete-branch-on-merge=true --add-topic clipboard --add-topic clipboard-manager --add-topic clipboard-history --add-topic windows --add-topic wpf --add-topic csharp --add-topic productivity --add-topic offline --add-topic local-first --add-topic desktop-app
if ($LASTEXITCODE -ne 0) { throw 'Repository metadata update failed.' }
& $GhPath api --method PUT "repos/$Repository/vulnerability-alerts"
if ($LASTEXITCODE -ne 0) { throw 'Dependency vulnerability alerts update failed.' }
& $GhPath api --method PUT "repos/$Repository/automated-security-fixes"
if ($LASTEXITCODE -ne 0) { throw 'Automated dependency security fixes update failed.' }
$privateReports = & $GhPath api "repos/$Repository/private-vulnerability-reporting" --jq .enabled
if ($privateReports -ne 'true') {
    & $GhPath api --method PUT "repos/$Repository/private-vulnerability-reporting"
    if ($LASTEXITCODE -ne 0) { throw 'Private vulnerability reporting was not enabled.' }
}
$scanning = & $GhPath api "repos/$Repository" --jq .security_and_analysis.secret_scanning.status
if ($scanning -ne 'enabled') {
    & $GhPath repo edit $Repository --enable-secret-scanning=true
    if ($LASTEXITCODE -ne 0) { throw 'Secret scanning update failed.' }
}
$protection = & $GhPath api "repos/$Repository" --jq .security_and_analysis.secret_scanning_push_protection.status
if ($protection -ne 'enabled') {
    & $GhPath repo edit $Repository --enable-secret-scanning-push-protection=true
    if ($LASTEXITCODE -ne 0) { throw 'Secret scanning push protection update failed.' }
}
& $GhPath api "repos/$Repository" --jq '{html_url,description,homepage,default_branch,has_issues,delete_branch_on_merge,topics,security_and_analysis}'
& $GhPath api "repos/$Repository/private-vulnerability-reporting" --jq .enabled
if ($LASTEXITCODE -ne 0) { throw 'Configuration verification failed.' }
