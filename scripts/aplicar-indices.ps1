$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$Compose = Join-Path $Root 'docker-compose.yml'
$Arquivo = Join-Path $Root 'sql/indices.sql'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { throw 'Docker não encontrado' }

$sql = Get-Content -Raw -Encoding UTF8 $Arquivo
$sql | docker compose -f $Compose exec -T pgr-postgres psql -v ON_ERROR_STOP=1 -U pgr_dev -d pgr_teste
if ($LASTEXITCODE -ne 0) { throw "Aplicação de índices falhou (código $LASTEXITCODE)" }

Write-Host 'Índices aplicados'
