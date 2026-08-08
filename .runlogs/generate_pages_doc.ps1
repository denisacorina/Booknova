$ErrorActionPreference = 'Stop'
$roots = @(
  'src/Booknova.SharedUI/Pages',
  'src/Booknova.Web/Booknova.Web/Components/Pages',
  'src/Booknova.Mobile/Components/Pages'
)
$files = Get-ChildItem -Recurse $roots -Filter *.razor | Sort-Object FullName

$ignoreComponents = @(
  'PageTitle','MudAlert','MudButton','MudIcon','MudGrid','MudItem','MudSkeleton','MudText','MudTextField','MudSelect','MudSelectItem',
  'MudNumericField','MudSwitch','MudStack','MudPaper','MudTable','MudTd','MudTh','MudCard','MudCardContent','MudProgressCircular',
  'MudTabs','MudTabPanel','MudDatePicker','MudMenu','MudMenuItem','MudCheckBox','MudLink','MudChart','ChartSeries','HeaderContent','RowTemplate',
  'InputFile','BooknovaApiClient','Guid','DateOnly','DateTime','DayOfWeek','System','Settings','IJSObjectReference'
)

$out = @()
$out += '# Current Pages And Functionalities'
$out += ''
$out += "Generated on $(Get-Date -Format 'yyyy-MM-dd HH:mm') from current `.razor` pages."
$out += ''
$out += '## Scope'
$out += '- Shared UI pages: `src/Booknova.SharedUI/Pages`'
$out += '- Web host pages: `src/Booknova.Web/Booknova.Web/Components/Pages`'
$out += '- Mobile pages: `src/Booknova.Mobile/Components/Pages`'
$out += ''

foreach($f in $files){
  $raw = Get-Content $f.FullName -Raw
  $lines = Get-Content $f.FullName
  $rel = Resolve-Path -Relative $f.FullName
  $rel = $rel -replace '^\.\\',''
  $rel = $rel -replace '\\','/'

  $routes = @($lines | Where-Object { $_ -match '^@page\s+"' } | ForEach-Object { ($_ -replace '^@page\s+"','') -replace '"$','' })
  if($routes.Count -eq 0){ $routes = @('(no @page route declared)') }

  $components = [regex]::Matches($raw, '<([A-Z][A-Za-z0-9_]+)\b') |
    ForEach-Object { $_.Groups[1].Value } |
    Where-Object { $ignoreComponents -notcontains $_ } |
    Sort-Object -Unique

  $apis = [regex]::Matches($raw, 'Api\.([A-Za-z0-9_]+)\(') |
    ForEach-Object { $_.Groups[1].Value } |
    Sort-Object -Unique

  $navCount = ([regex]::Matches($raw, 'Nav(?:igationManager)?\.NavigateTo\(') | Measure-Object).Count
  $authChecks = ([regex]::Matches($raw, 'AuthState\.IsAuthenticated|InitializeAsync\(') | Measure-Object).Count

  $out += "## $rel"
  $out += "- Routes: " + ($routes -join ', ')

  if($components.Count -gt 0){
    $out += "- Includes: " + ($components -join ', ')
  } else {
    $out += '- Includes: no major custom child components detected.'
  }

  if($apis.Count -gt 0){
    $out += "- Current functionalities (API-backed): " + ($apis -join ', ')
  } else {
    $out += '- Current functionalities (API-backed): none detected in this page file.'
  }

  if($navCount -gt 0){ $out += "- Navigation actions: $navCount route transitions detected." }
  if($authChecks -gt 0){ $out += '- Auth/session handling logic is present in page code.' }

  $out += ''
}

$outPath = 'CURRENT_PAGES_FUNCTIONALITY.md'
$out -join "`r`n" | Set-Content $outPath -Encoding UTF8
Write-Output "WROTE: $outPath"
