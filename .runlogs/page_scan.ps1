$files = Get-ChildItem -Recurse src/Booknova.SharedUI/Pages,src/Booknova.Web/Booknova.Web/Components/Pages,src/Booknova.Mobile/Components/Pages -Filter *.razor
foreach($f in $files){
  $content = Get-Content $f.FullName
  $routes = ($content | Where-Object { $_ -match '^@page\s+"' }) -join ' | '
  $injects = ($content | Where-Object { $_ -match '^@inject\s+' }) -join ' | '
  $apiCalls = ([regex]::Matches(($content -join "`n"), 'Api\.([A-Za-z0-9_]+)\(') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique) -join ', '
  $navCalls = ([regex]::Matches(($content -join "`n"), 'Nav(?:igationManager)?\.NavigateTo\(') | Measure-Object).Count
  $dialogs = ([regex]::Matches(($content -join "`n"), 'Dialog|MudDialog|Show<|ShowAsync<') | Measure-Object).Count
  Write-Output "FILE: $($f.FullName)"
  Write-Output "ROUTES: $routes"
  Write-Output "INJECTS: $injects"
  Write-Output "APIS: $apiCalls"
  Write-Output "NAVCALLS: $navCalls | DIALOG_HINTS: $dialogs"
  Write-Output "---"
}
