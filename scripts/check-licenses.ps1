# Kiểm tra giấy phép theo chính sách 2 mức (scripts/license-policy.json):
#   runtime = gói NuGet + dependencies npm (đi vào sản phẩm)
#   dev     = devDependencies npm (công cụ build/test)
# Cấm chung cho cả hai mức (denied). Ngoại lệ chỉ áp dụng cho runtime.
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\check-licenses.ps1
#   hoặc: scripts\check-licenses.cmd
# Mã thoát: 0 = đạt; 1 = có vi phạm (báo rõ mức runtime/dev); 2 = lỗi công cụ.
# Yêu cầu: đã 'dotnet restore' (tool nuget-license) và 'npm install' trong web/.

param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$Policy = (Join-Path $PSScriptRoot 'license-policy.json')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$chinhSach = Get-Content -Raw -Path $Policy -Encoding UTF8 | ConvertFrom-Json

function Test-KhopMau([string]$gia, [string[]]$mau) {
    foreach ($m in $mau) {
        if ($gia -like $m) { return $true }
    }
    return $false
}

# Một mã đơn (không OR/AND): đạt khi nằm trong danh sách cho phép của mức và không thuộc danh sách cấm.
function Test-MaDon([string]$ma, [string]$muc) {
    $ma = $ma.Trim()
    if ([string]::IsNullOrEmpty($ma)) { return $false }
    if (Test-KhopMau $ma $chinhSach.denied) { return $false }
    return ($chinhSach.$muc.allowed -contains $ma)
}

# Biểu thức SPDX đơn giản: "A OR B" đạt nếu một vế đạt; "A AND B" đạt nếu mọi vế đạt; bỏ ngoặc.
function Test-BieuThuc([string]$bieuThuc, [string]$muc) {
    $e = ($bieuThuc -replace '[()]', ' ').Trim()
    foreach ($or in ($e -split '\s+OR\s+')) {
        $tatCa = $true
        foreach ($and in ($or -split '\s+AND\s+')) {
            if (-not (Test-MaDon $and $muc)) { $tatCa = $false; break }
        }
        if ($tatCa) { return $true }
    }
    return $false
}

function Find-NgoaiLe([string]$nguon, [string]$id, [string]$phienBan) {
    foreach ($n in $chinhSach.runtime.ngoaiLe) {
        if ($n.nguon -ne $nguon) { continue }
        if ($id -like $n.id -and ($n.phienBan -eq '*' -or $n.phienBan -eq $phienBan)) { return $n }
    }
    return $null
}

$viPham = New-Object System.Collections.Generic.List[string]
$ngoaiLeDung = New-Object System.Collections.Generic.List[string]
$soNuGet = 0
$soNpm = 0

# ---------------------------------------------------------------- NuGet (mức runtime)
Push-Location $RepoRoot
try {
    $raw = & dotnet nuget-license -i Upm.sln -t -o Json 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($raw | Out-String))) {
        Write-Host '[LỖI] dotnet nuget-license không chạy được. Chạy: dotnet tool restore && dotnet restore.' -ForegroundColor Red
        exit 2
    }
    $goi = ($raw | Out-String) | ConvertFrom-Json
    foreach ($g in $goi) {
        $soNuGet++
        $ten = "$($g.PackageId) $($g.PackageVersion)"
        $gp = [string]$g.License
        if (Test-BieuThuc $gp 'runtime') { continue }
        $ngoai = Find-NgoaiLe 'nuget' $g.PackageId $g.PackageVersion
        if ($null -ne $ngoai) {
            $ngoaiLeDung.Add("[runtime] NuGet $ten [$gp] → ngoại lệ: $($ngoai.giayPhep). $($ngoai.lyDo)")
            continue
        }
        $viPham.Add("[runtime] NuGet $($ten): giấy phép '$gp' không được phép")
    }
} finally {
    Pop-Location
}

# ---------------------------------------------------------------- npm (runtime = --production; còn lại = dev)
$npmDir = Join-Path $RepoRoot 'web'
Push-Location $npmDir
try {
    $rawRt = & npx --no-install license-checker --production --json 2>$null
    $rawAll = & npx --no-install license-checker --json 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($rawAll | Out-String))) {
        Write-Host '[LỖI] license-checker không chạy được. Chạy npm install trong web/ trước.' -ForegroundColor Red
        exit 2
    }
    $runtimeNpm = ($rawRt | Out-String) | ConvertFrom-Json
    $tatCaNpm = ($rawAll | Out-String) | ConvertFrom-Json
    $tenRuntime = @($runtimeNpm.PSObject.Properties | ForEach-Object { $_.Name })
    foreach ($p in $tatCaNpm.PSObject.Properties) {
        $soNpm++
        $ten = $p.Name
        $goiNpm = ($ten -replace '@[^@]+$', '')
        if ($chinhSach.npmBoQua -contains $goiNpm) { continue }
        $muc = if ($tenRuntime -contains $ten) { 'runtime' } else { 'dev' }
        $gp = @($p.Value.licenses) -join ' OR '
        if (Test-BieuThuc $gp $muc) { continue }
        $viPham.Add("[$muc] npm $($ten): giấy phép '$gp' không được phép")
    }
} finally {
    Pop-Location
}

# ---------------------------------------------------------------- Báo cáo
Write-Host ("Đã kiểm {0} gói NuGet và {1} gói npm (runtime + dev)." -f $soNuGet, $soNpm)
if ($ngoaiLeDung.Count -gt 0) {
    Write-Host ''
    Write-Host ('Ngoại lệ đang áp dụng ({0}):' -f $ngoaiLeDung.Count) -ForegroundColor Yellow
    $ngoaiLeDung | ForEach-Object { Write-Host "  - $_" -ForegroundColor Yellow }
}
if ($viPham.Count -gt 0) {
    Write-Host ''
    Write-Host ('VI PHẠM ({0}):' -f $viPham.Count) -ForegroundColor Red
    $viPham | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
Write-Host 'Mọi gói đạt chính sách giấy phép (runtime và dev).' -ForegroundColor Green
exit 0
