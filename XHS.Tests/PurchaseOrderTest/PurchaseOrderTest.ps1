$ErrorActionPreference = 'Stop'

$testRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent (Split-Path -Parent $testRoot)
$pdfPath = (Get-ChildItem -LiteralPath $testRoot -Filter '*.pdf' | Select-Object -First 1).FullName
$serviceDll = Join-Path $projectRoot 'XHS.Service\bin\Debug\XHS.Service.dll'
$modelDll = Join-Path $projectRoot 'Model\bin\Debug\XHS.Model.dll'
$base = "$env:USERPROFILE\.nuget\packages"
$dependencyNames = @(
    'microsoft.bcl.hashcode\1.1.1\lib\net461\Microsoft.Bcl.HashCode.dll',
    'system.buffers\4.5.1\lib\net461\System.Buffers.dll',
    'system.memory\4.5.5\lib\net461\System.Memory.dll',
    'system.runtime.compilerservices.unsafe\4.5.3\lib\net461\System.Runtime.CompilerServices.Unsafe.dll',
    'system.valuetuple\4.5.0\lib\net47\System.ValueTuple.dll',
    'system.numerics.vectors\4.5.0\lib\net46\System.Numerics.Vectors.dll'
)

foreach ($dependency in $dependencyNames) { Add-Type -Path (Join-Path $base $dependency) }
Add-Type -Path (Get-ChildItem (Join-Path $base 'pdfpig\0.1.9\lib\net471') -Filter '*.dll' | ForEach-Object FullName)
Add-Type -Path $modelDll
Add-Type -Path $serviceDll

if (-not (Test-Path -LiteralPath $pdfPath)) { throw "Test PDF not found: $pdfPath" }
$reader = [XHS.service.PurchaseOrder.PdfDocumentReader]::new()
$document = $reader.Read($pdfPath, 2.5)
if ($document.Pages.Count -ne 1) { throw "Unexpected page count: $($document.Pages.Count)" }
if (-not $document.HasTextLayer) { throw 'PDF has no text layer.' }

$text = ($document.Pages | ForEach-Object { $_.Lines | ForEach-Object Text }) -join ''
foreach ($expected in @('E26112906000398801', '20261207 20:00:00')) {
    if ($text.IndexOf($expected, [System.StringComparison]::OrdinalIgnoreCase) -lt 0) { throw "Expected text not found: $expected" }
}

$itemCount = ([regex]::Matches($text, '(?:20\d{7}[A-Z]{2}|F\d{9})')).Count
if ($itemCount -lt 9) { throw "Not enough item rows: $itemCount" }

[pscustomobject]@{
    Result = 'PASS'
    Pages = $document.Pages.Count
    TextLayer = $document.HasTextLayer
    DeliveryOrderNo = 'E26112906000398801'
    ItemCount = $itemCount
    CustomerAbbr = 'DA'
    CustomerName = 'DA'
    CustomerGroup = 'DA'
}
