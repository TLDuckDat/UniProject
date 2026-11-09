# Kiểm tra giấy phép của mọi gói NuGet (kèm phụ thuộc gián tiếp) và npm (web/).
# Chạy trên Windows PowerShell 5.1 hoặc PowerShell 7:
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\check-licenses.ps1
# Hoặc từ thư mục gốc: scripts\check-licenses.cmd
# Mã thoát: 0 = mọi gói qua chính sách; 1 = có vi phạm; 2 = lỗi công cụ.
# Chính sách: scripts/license-policy.json. Yêu cầu: đã 'dotnet restore' và 'npm install' trong web/.

param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$Policy = (Join-Path $PSScriptRoot 'license-policy.json')
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$chinhSach = Get-Content -Raw -Path $Policy -Encoding UTF8 | ConvertFrom-Json

function Test-KhopMau([string]$gia, [string[]]$mau) {
    foreach ($m in $mau) {
        if ($gia -like $m) { return $true }
    }
    return $false
}

# Một mã giấy phép đơn (không có OR/AND): cho phép khi nằm trong danh sách và không thuộc danh sách cấm.
function Test-MaDon([string]$ma) {
    $ma = $ma.Trim()
    if ([string]::IsNullOrEmpty($ma)) { return $false }
    if (Test-KhopMau $ma $chinhSach.denied) { return $false }
    return ($chinhSach.allowed -contains $ma)
}

# Biểu thức SPDX đơn giản: "A OR B" → đạt nếu một vế đạt; "A AND B" → đạt nếu mọi vế đạt; bỏ ngoặc.
function Test-BieuThuc([string]$bieuThuc) {
    $e = ($bieuThuc -replace '[()]', ' ').Trim()
    foreach ($or in ($e -split '\s+OR\s+')) {
        $tatCa = $true
        foreach ($and in ($or -split '\s+AND\s+')) {
            if (-not (Test-MaDon $and)) { $tatCa = $false; break }
        }
        if ($tatCa) { return $true }
    }
    return $false
}

function Find-NgoaiLe([string]$nguon, [string]$id, [string]$phienBan) {
    foreach ($n in $chinhSach.ngoaiLe) {
        if ($n.nguon -ne $nguon) { continue }
        if ($id -like $n.id -and ($n.phienBan -eq '*' -or $n.phienBan -eq $phienBan)) { return $n }
    }
    return $null
}

$viPham = New-Object System.Collections.Generic.List[string]
$ngoaiLeDung = New-Object System.Collections.Generic.List[string]
$soNuGet = 0
$soNpm = 0

# ---------------------------------------------------------------- NuGet
Push-Location $RepoRoot
try {
    $raw = & dotnet nuget-license -i Upm.sln -t -o Json 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($raw | Out-String))) {
        Write-Host '[LỖI] dotnet nuget-license không chạy được. Kiểm tra: dotnet tool restore, rồi dotnet restore.' -ForegroundColor Red
        exit 2
    }
    $goi = ($raw | Out-String) | ConvertFrom-Json
    foreach ($g in $goi) {
        $soNuGet++
        $ten = "$($g.PackageId) $($g.PackageVersion)"
        $gp = [string]$g.License
        if (Test-BieuThuc $gp) { continue }
        $ngoai = Find-NgoaiLe 'nuget' $g.PackageId $g.PackageVersion
        if ($null -ne $ngoai) {
            $ngoaiLeDung.Add("NuGet $ten [$gp] → ngoại lệ: $($ngoai.giayPhep). $($ngoai.lyDo)")
            continue
        }
        $viPham.Add("NuGet $($ten): giấy phép '$gp' không được phép")
    }
} finally {
    Pop-Location
}

# ---------------------------------------------------------------- npm
$npmDir = Join-Path $RepoRoot 'web'
Push-Location $npmDir
try {
    $rawNpm = & npx --no-install license-checker --json 2>$null
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace(($rawNpm | Out-String))) {
        Write-Host '[LỖI] license-checker không chạy được. Chạy npm install trong web/ trước.' -ForegroundColor Red
        exit 2
    }
    $npm = ($rawNpm | Out-String) | ConvertFrom-Json
    foreach ($p in $npm.PSObject.Properties) {
        $soNpm++
        $ten = $p.Name
        $goiNpm = ($ten -replace '@[^@]+$', '')
        if ($chinhSach.npmBoQua -contains $goiNpm) { continue }
        $gp = @($p.Value.licenses) -join ' OR '
        if (Test-BieuThuc $gp) { continue }
        $viPham.Add("npm $($ten): giấy phép '$gp' không được phép")
    }
} finally {
    Pop-Location
}

# ---------------------------------------------------------------- Báo cáo
Write-Host ("Đã kiểm {0} gói NuGet và {1} gói npm." -f $soNuGet, $soNpm)
if ($ngoaiLeDung.Count -gt 0) {
    Write-Host ''
    Write-Host ('Ngoại lệ đang áp dụng ({0}) – cần người phụ trách xác nhận:' -f $ngoaiLeDung.Count) -ForegroundColor Yellow
    $ngoaiLeDung | ForEach-Object { Write-Host "  - $_" -ForegroundColor Yellow }
}
if ($viPham.Count -gt 0) {
    Write-Host ''
    Write-Host ('VI PHẠM ({0}):' -f $viPham.Count) -ForegroundColor Red
    $viPham | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}
Write-Host 'Mọi gói đạt chính sách giấy phép.' -ForegroundColor Green
exit 0
