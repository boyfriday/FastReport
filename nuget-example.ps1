$env:NUGET_API_KEY = "API_KEY_HERE"
$source = "https://api.nuget.org/v3/index.json"

$packages = @(
  "FastReport.OpenSource.Skia.Drawing.2026.2.0.nupkg",
  "FastReport.OpenSource.Skia.Compat.2026.2.0.nupkg",
  "FastReport.OpenSource.Skia.2026.2.0.nupkg",
  "FastReport.OpenSource.Skia.Export.PdfSimple.2026.2.0.nupkg",
  "FastReport.OpenSource.Skia.Web.2026.2.0.nupkg"
)

foreach ($pkg in $packages) {
  dotnet nuget push "fr_packages\$pkg" `
    --api-key $env:NUGET_API_KEY `
    --source $source `
    --skip-duplicate
}