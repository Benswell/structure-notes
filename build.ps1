[CmdletBinding()]
param([switch]$Test)

$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'src'
$output = Join-Path $PSScriptRoot 'artifacts\Release'
$application = Join-Path $output '结构手记练习版.exe'
$compiler = @('Framework64', 'Framework') | ForEach-Object {
    Join-Path $env:WINDIR "Microsoft.NET\$_\v4.0.30319\csc.exe"
} | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw '请先安装适用于 Windows 的 .NET Framework 4.8。' }

New-Item -ItemType Directory -Force -Path $output | Out-Null
[xml]$project = Get-Content -LiteralPath (Join-Path $source 'StructureNotes.csproj') -Raw -Encoding UTF8
$options = @('/nologo', '/codepage:65001', '/utf8output', '/platform:anycpu')
$references = foreach ($reference in $project.Project.ItemGroup.Reference) {
    if ($reference.HintPath) { "/reference:$(Join-Path $source $reference.HintPath)" }
    else { "/reference:$($reference.Include).dll" }
}
$resources = foreach ($resource in $project.Project.ItemGroup.EmbeddedResource) {
    "/resource:$($resource.Include),$($resource.LogicalName)"
}

# Keep resource paths relative so paths with spaces or Chinese names work unchanged.
Push-Location -LiteralPath $source
try {
    $sources = Get-ChildItem -File -Filter '*.cs' | Sort-Object Name | ForEach-Object Name
    & $compiler @options @references @resources /target:winexe /win32icon:StructureNotes.ico /main:Studio /optimize+ "/out:$application" @sources
    if ($LASTEXITCODE -ne 0) { throw "主程序编译失败（$LASTEXITCODE）。" }
} finally {
    Pop-Location
}
function Copy-WebViewRuntime([string]$Destination) {
    $vendor = Join-Path $source 'vendor\webview2'
    Get-ChildItem -LiteralPath $vendor -Filter '*.dll' | Copy-Item -Destination $Destination -Force
    Copy-Item -LiteralPath (Join-Path $vendor 'runtimes') -Destination $Destination -Recurse -Force
}
Copy-WebViewRuntime $output
Write-Host "已生成 $application"

if ($Test) {
    $testDir = Join-Path $PSScriptRoot 'artifacts\tests'
    New-Item -ItemType Directory -Force -Path $testDir | Out-Null
    Copy-WebViewRuntime $testDir
    Copy-Item -LiteralPath $application -Destination $testDir -Force
    $previousAppData = $env:APPDATA
    Push-Location -LiteralPath $testDir
    try {
        $env:APPDATA = Join-Path $testDir ([guid]::NewGuid().ToString('N'))
        $suites = Get-ChildItem -LiteralPath (Join-Path $source 'qa') -File -Filter '*Check.cs' | Sort-Object Name
        foreach ($suite in $suites) {
            $runner = Join-Path $testDir ($suite.BaseName + '.exe')
            & $compiler @options @references "/reference:$application" /target:exe "/out:$runner" $suite.FullName
            if ($LASTEXITCODE -ne 0) { throw "$($suite.Name) 编译失败（$LASTEXITCODE）。" }
            & $runner
            if ($LASTEXITCODE -ne 0) { throw "$($suite.Name) 测试失败（$LASTEXITCODE）。" }
        }
    } finally {
        $env:APPDATA = $previousAppData
        Pop-Location
    }
}
