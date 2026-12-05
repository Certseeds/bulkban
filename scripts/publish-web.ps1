#!/usr/bin/env pwsh
# 发布 Blazor WASM 站点到 artifacts/web。
# 产物是纯静态文件,可直接用任意静态服务器托管(不需要 .NET 运行时)。
# 不生成 .br/.gz 预压缩副本:GitHub Pages 和常见静态服务器会自行压缩;
# 预压缩只在专门配置了 precompressed 的服务上才有收益,却会让 npm 包体积翻倍。
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src/bulkban.web/bulkban.web.csproj'
$publishDir = Join-Path $repoRoot 'artifacts/web-publish'
$target = Join-Path $repoRoot 'artifacts/web'

# 每次先清掉中间目录:dotnet publish -o 不会删除上一次多出来的文件,
# 否则旧的指纹文件会混进站点。
Remove-Item -LiteralPath $publishDir -Recurse -Force -ErrorAction SilentlyContinue

$publishArgs = @(
    $project,
    '-c', $Configuration,
    '-o', $publishDir,
    '-p:EnableDefaultCompressionFormats=false'
)
if ($NoRestore) {
    $publishArgs += '--no-restore'
}

dotnet publish @publishArgs

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

# 静态站点只需要 wwwroot;publish 目录里的 runtimeconfig 等不属于站点内容。
Remove-Item -LiteralPath $target -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $target -Force | Out-Null
# -Force 才会复制隐藏项/点文件(如 .nojekyll),通配符 * 不会匹配它们。
Get-ChildItem -LiteralPath (Join-Path $publishDir 'wwwroot') -Force |
    Copy-Item -Destination $target -Recurse -Force

$index = Join-Path $target 'index.html'
if (-not (Test-Path -LiteralPath $index)) {
    throw "站点产物缺少 index.html:$index"
}

# 中间目录不属于发布契约,避免在 artifacts 下留第二份站点;删除失败不影响已发布的站点。
Remove-Item -LiteralPath $publishDir -Recurse -Force -ErrorAction SilentlyContinue

Write-Output "站点已发布到 $target"
Write-Output "本地预览:dotnet serve -d `"$target`" 或任意静态服务器"
exit 0
