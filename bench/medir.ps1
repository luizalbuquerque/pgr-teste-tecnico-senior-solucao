param(
  [int]$Porta = 3300,
  [int]$Repeticoes = 20,
  [int]$Aquecimento = 3,
  [string]$Saida = ''
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http

$base = "http://localhost:$Porta"
$rotas = @(
  '/health',
  '/api/reunioes',
  '/api/dashboard/1',
  '/api/piaps',
  '/api/escalonamentos',
  '/api/reunioes/1/resumo',
  '/api/reunioes/999999/resumo'
)

$cliente = New-Object System.Net.Http.HttpClient
$cliente.Timeout = [TimeSpan]::FromSeconds(120)
$cultura = [System.Globalization.CultureInfo]::InvariantCulture

if ($Saida) { New-Item -ItemType Directory -Force -Path $Saida | Out-Null }

$linhas = @('rota,http,media_ms,p50_ms,p95_ms,max_ms,bytes')

foreach ($rota in $rotas) {
  $url = $base + $rota
  for ($i = 0; $i -lt $Aquecimento; $i++) {
    $cliente.GetAsync($url).GetAwaiter().GetResult().Dispose()
  }

  $tempos = New-Object System.Collections.Generic.List[double]
  $http = 0
  $corpo = ''
  for ($i = 0; $i -lt $Repeticoes; $i++) {
    $relogio = [System.Diagnostics.Stopwatch]::StartNew()
    $resposta = $cliente.GetAsync($url).GetAwaiter().GetResult()
    $corpo = $resposta.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    $relogio.Stop()
    $http = [int]$resposta.StatusCode
    $resposta.Dispose()
    $tempos.Add($relogio.Elapsed.TotalMilliseconds)
  }

  $ordenados = @($tempos | Sort-Object)
  $media = ($tempos | Measure-Object -Average).Average
  $p50 = $ordenados[[math]::Floor(($ordenados.Count - 1) * 0.50)]
  $p95 = $ordenados[[math]::Floor(($ordenados.Count - 1) * 0.95)]
  $max = $ordenados[-1]
  $bytes = [System.Text.Encoding]::UTF8.GetByteCount($corpo)

  $linha = [string]::Format($cultura, '{0},{1},{2:0.0},{3:0.0},{4:0.0},{5:0.0},{6}', $rota, $http, $media, $p50, $p95, $max, $bytes)
  $linhas += $linha
  Write-Host $linha

  if ($Saida) {
    $nome = ($rota.Trim('/') -replace '[^a-zA-Z0-9]+', '_')
    [System.IO.File]::WriteAllText((Join-Path $Saida "$nome.json"), $corpo, [System.Text.UTF8Encoding]::new($false))
  }
}

$cliente.Dispose()

if ($Saida) {
  [System.IO.File]::WriteAllLines((Join-Path $Saida 'medicao.csv'), $linhas, [System.Text.UTF8Encoding]::new($false))
  Write-Host "Resultado gravado em $Saida"
}
