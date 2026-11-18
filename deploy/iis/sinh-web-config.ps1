<#
.SYNOPSIS
  Sinh giới hạn tải tệp cho IIS (Phần 15.4): maxAllowedContentLength và trang lỗi 413 JSON tiếng Việt.

.DESCRIPTION
  Đọc MỘT tham số Files:GioiHanToiDaMB theo thứ tự: biến môi trường Files__GioiHanToiDaMB, rồi appsettings.json
  cạnh web.config, rồi mặc định 100. Ghi vào web.config do `dotnet publish` tạo:
    - requestFiltering/requestLimits maxAllowedContentLength = trần × 1,1 (byte), khớp GioiHanTaiLen.TranByte của API;
    - httpErrors: 413 và 404.13 (IIS trả 404.13 khi vượt maxAllowedContentLength) trỏ tới tep-qua-lon.json,
      để không hiện trang HTML mặc định.
  Chạy lại nhiều lần đều an toàn (thay phần đã sinh trước đó).

.PARAMETER ThuMucPublish
  Thư mục đã publish của API (có web.config và appsettings.json).

.EXAMPLE
  dotnet publish src\Upm.Api -c Release -o C:\inetpub\upm-api
  .\deploy\iis\sinh-web-config.ps1 -ThuMucPublish C:\inetpub\upm-api
#>
param(
    [Parameter(Mandatory = $true)] [string] $ThuMucPublish
)

$ErrorActionPreference = 'Stop'
$utf8KhongBom = New-Object System.Text.UTF8Encoding($false)

$thu = (Resolve-Path $ThuMucPublish).Path
$webConfig = Join-Path $thu 'web.config'
if (-not (Test-Path $webConfig)) {
    throw "Không thấy web.config trong $thu. Hãy chạy dotnet publish cho API trước."
}

# 1) Tham số duy nhất: biến môi trường, rồi appsettings.json, rồi mặc định.
[int]$gioiHanMB = 100
$appSettings = Join-Path $thu 'appsettings.json'
if (Test-Path $appSettings) {
    $cauHinh = Get-Content $appSettings -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($cauHinh.Files -and $null -ne $cauHinh.Files.GioiHanToiDaMB) {
        $gioiHanMB = [int]$cauHinh.Files.GioiHanToiDaMB
    }
}
if ($env:Files__GioiHanToiDaMB) {
    $gioiHanMB = [int]$env:Files__GioiHanToiDaMB
}
if ($gioiHanMB -lt 1 -or $gioiHanMB -gt 1024) {
    throw "Files:GioiHanToiDaMB phải trong khoảng 1–1024 MB (đang $gioiHanMB)."
}

# 2) Dẫn xuất: truyền tải = trần × 1,1 theo byte (khớp GioiHanTaiLen.TranByte); trang 413 ghi số MB làm tròn lên.
[int64]$goc = [int64]$gioiHanMB * 1048576
[int64]$tranByte = $goc + [int64][math]::Floor($goc * 0.10)
[int]$tranMB = [int][math]::Floor(($gioiHanMB * 11 + 9) / 10)

# 3) Trang lỗi 413 (ProblemDetails tiếng Việt, mã nghiệp vụ) đặt cạnh web.config.
$tenTrang = 'tep-qua-lon.json'
$duongTrang = Join-Path $thu $tenTrang
$chiTiet = "Tệp vượt giới hạn tải lên $tranMB MB của hệ thống. Hãy nén tệp hoặc tách nhỏ rồi tải lại."
$noiDung = [ordered]@{
    type   = 'about:blank'
    title  = 'Tệp quá lớn'
    status = 413
    code   = 'UPM_TEP_VUOT_TRAN_GIOI_HAN'
    detail = $chiTiet
} | ConvertTo-Json -Compress
[System.IO.File]::WriteAllText($duongTrang, $noiDung, $utf8KhongBom)

# 4) web.config: giữ phần ASP.NET Core do publish sinh, thay phần security/httpErrors.
[xml]$xml = Get-Content $webConfig -Raw -Encoding UTF8
$cfg = $xml.configuration
if (-not $cfg) { throw "web.config không có phần <configuration>." }
$sys = $cfg.SelectSingleNode('system.webServer')
if (-not $sys) {
    $sys = $xml.CreateElement('system.webServer')
    [void]$cfg.AppendChild($sys)
}
foreach ($ten in @('security', 'httpErrors')) {
    foreach ($cu in @($sys.SelectNodes($ten))) { [void]$sys.RemoveChild($cu) }
}

$security = $xml.CreateElement('security')
$requestFiltering = $xml.CreateElement('requestFiltering')
$requestLimits = $xml.CreateElement('requestLimits')
$requestLimits.SetAttribute('maxAllowedContentLength', [string]$tranByte)
[void]$requestFiltering.AppendChild($requestLimits)
[void]$security.AppendChild($requestFiltering)
[void]$sys.AppendChild($security)

$httpErrors = $xml.CreateElement('httpErrors')
$httpErrors.SetAttribute('errorMode', 'Custom')
$httpErrors.SetAttribute('existingResponse', 'Replace')
foreach ($ma in @(@{ s = '413'; sub = '-1' }, @{ s = '404'; sub = '13' })) {
    $bo = $xml.CreateElement('remove')
    $bo.SetAttribute('statusCode', $ma.s)
    $bo.SetAttribute('subStatusCode', $ma.sub)
    [void]$httpErrors.AppendChild($bo)
    $loi = $xml.CreateElement('error')
    $loi.SetAttribute('statusCode', $ma.s)
    $loi.SetAttribute('subStatusCode', $ma.sub)
    $loi.SetAttribute('path', $duongTrang)
    $loi.SetAttribute('responseMode', 'File')
    [void]$httpErrors.AppendChild($loi)
}
[void]$sys.AppendChild($httpErrors)

$xml.Save($webConfig)
Write-Output "IIS: maxAllowedContentLength = $tranByte byte ($tranMB MB; trần $gioiHanMB MB). Trang 413: $duongTrang"
