#!/usr/bin/env pwsh
# 把 exe、web 静态站点、package.json、readme 和 LICENSE stage 到 artifacts/npm,
# 供 npm publish 使用。运行前需先执行 scripts/publish.ps1 与 scripts/publish-web.ps1。
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$stage = Join-Path $repoRoot 'artifacts/npm'
$exe = Join-Path $repoRoot 'artifacts/publish/bulkban.exe'
$web = Join-Path $repoRoot 'artifacts/web'

if (-not (Test-Path -LiteralPath $exe)) {
    throw "找不到发布产物:$exe (先运行 scripts/publish.ps1)"
}

if (-not (Test-Path -LiteralPath $web)) {
    throw "找不到站点产物:$web (先运行 scripts/publish-web.ps1)"
}

# 每次重建 stage,避免上一次的残留文件混进包。
Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Copy-Item -LiteralPath (Join-Path $repoRoot 'package.json'),
    (Join-Path $repoRoot 'readme.md'),
    (Join-Path $repoRoot 'LICENSE_AGPL_V3_0.md') -Destination $stage
Copy-Item -LiteralPath $exe -Destination $stage

# 目标目录不存在,直接复制目录;Copy-Item -Force 会包含隐藏项/点文件(如 .nojekyll)。
Copy-Item -LiteralPath $web -Destination (Join-Path $stage 'web') -Recurse -Force

$index = Join-Path $stage 'web/index.html'
if (-not (Test-Path -LiteralPath $index)) {
    throw "web/index.html 不存在,站点发布可能失败:$index"
}

Write-Host "staged: $stage"
