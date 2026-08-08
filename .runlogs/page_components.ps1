$files = Get-ChildItem -Recurse src/Booknova.SharedUI/Pages,src/Booknova.Web/Booknova.Web/Components/Pages,src/Booknova.Mobile/Components/Pages -Filter *.razor
foreach($f in $files){
  $text = Get-Content $f.FullName -Raw
  $components = [regex]::Matches($text, '<([A-Z][A-Za-z0-9_]+)\b') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
  Write-Output "FILE: $($f.FullName)"
  Write-Output "COMPONENTS: $($components -join ', ')"
  Write-Output "---"
}
