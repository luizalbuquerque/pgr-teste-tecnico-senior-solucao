# CR Digital — API de rotinas industriais

Nova implementação do backend do CR Digital em .NET 10, substituindo a aplicação de referência em `legado/`. Mesmas rotas, mesmas variáveis de ambiente, mesmo banco; uma ida ao banco por requisição em vez de dezenas.

O enunciado original do desafio está preservado em [docs/DESAFIO.md](docs/DESAFIO.md) e os casos de uso em [docs/use-cases.md](docs/use-cases.md). As escolhas técnicas, o diagnóstico do legado e as medições estão em [DECISOES.md](DECISOES.md). O relato completo (problemas encontrados, o que foi resolvido, como e com quais padrões) está em [docs/ESTUDO-DE-CASO.md](docs/ESTUDO-DE-CASO.md).

## Estrutura

```
src/CrDigital.Dominio          regras de negócio puras (semáforo, override, meta, níveis, paginação)
src/CrDigital.Api              Minimal API, repositórios Npgsql, contratos de resposta
tests/CrDigital.Testes.Unitarios    151 testes de domínio e configuração, sem banco
tests/CrDigital.Testes.Integracao   42 testes de rota contra o banco carregado
sql/schema.sql                 esquema fornecido pelo desafio (inalterado)
sql/indices.sql                índices adicionados pela solução
scripts/                       carga do banco (desafio) e aplicação dos índices (solução)
bench/                         medidor e resultados: legado, legado com índices e nova API
legado/                        aplicação de referência original, intocada
```

## Pré-requisitos

- Docker com Docker Compose
- Node.js 20 ou superior (gerador de dados do desafio)
- .NET SDK 10.0.400 ou superior (`global.json` faz roll-forward para o patch mais novo instalado)
- .NET Runtime 8 apenas se quiser executar o legado para comparação

## Subindo o ambiente

Windows PowerShell:

```powershell
$env:PGR_DB_PORT = "55432"
.\scripts\carga.ps1
.\scripts\aplicar-indices.ps1
```

Linux, macOS ou WSL:

```bash
PGR_DB_PORT=55432 ./scripts/carga.sh
./scripts/aplicar-indices.sh
```

`carga` gera os CSV com a seed padrão `20261130`, sobe o PostgreSQL 16 no container `pgr-postgres`, aplica o esquema e carrega os dados. `aplicar-indices` cria os índices de `sql/indices.sql` (idempotente, pode ser executado mais de uma vez).

## Compilar e executar

```bash
dotnet build CrDigital.sln -c Release
dotnet run --project src/CrDigital.Api -c Release
```

A API sobe em `http://localhost:3300`. Variáveis aceitas, com os mesmos padrões do legado:

| Variável | Padrão | Uso |
|---|---|---|
| `PORT` | `3300` | porta HTTP da API |
| `PGR_DB_HOST` | `localhost` | host do PostgreSQL |
| `PGR_DB_PORT` | `55432` | porta do PostgreSQL |
| `PGR_DB_NAME` | `pgr_teste` | banco |
| `PGR_DB_USER` | `pgr_dev` | usuário |
| `PGR_DB_PASSWORD` | `pgr_dev_password` | senha |

Verificação rápida:

```bash
curl http://localhost:3300/health
curl "http://localhost:3300/api/reunioes?plantaId=2&nivel=N4&pagina=1&tamanho=5"
curl "http://localhost:3300/api/dashboard/1?dias=7"
curl "http://localhost:3300/api/piaps?status=ABERTO&top3=true"
curl "http://localhost:3300/api/escalonamentos?nivelOrigem=N3&nivelDestino=N4"
curl http://localhost:3300/api/reunioes/1/resumo
curl -i http://localhost:3300/api/reunioes/999999/resumo
```

## Rotas

| Rota | Parâmetros | Resposta |
|---|---|---|
| `GET /health` | | `200` com `status`, `servico`, `banco`; `503` se o banco não responder em 3 s |
| `GET /api/reunioes` | `plantaId`, `nivel` (N1..N5), `pagina`, `tamanho` (1..100, padrão 12) | lista paginada com planta, horários, cronômetro e totais de presença, PIAPS e planos abertos |
| `GET /api/dashboard/{plantaId}` | `dias` (1..30, padrão 10) | planta e snapshots mais recentes, cada um com os 4 KPIs (última medição do dia, acumulado, override, meta, semáforo) |
| `GET /api/piaps` | `status`, `top3` (true/false), `pagina`, `tamanho` (padrão 12) | lista paginada com autor, escalonamentos e os 5 comentários mais recentes |
| `GET /api/escalonamentos` | `nivelOrigem`, `nivelDestino`, `pagina`, `tamanho` (padrão 15) | lista paginada com escalonamento anterior, profundidade da cadeia, tipo de movimento e resumo do PIAP |
| `GET /api/reunioes/{id}/resumo` | | síntese completa da reunião; `404` descritivo se não existir |

Parâmetro inválido retorna `400` com `{"erro": "..."}`. Método diferente de GET retorna `405`. Falha interna retorna `500` sem expor detalhes.

## Testes

```bash
dotnet test tests/CrDigital.Testes.Unitarios -c Release
dotnet test tests/CrDigital.Testes.Integracao -c Release
```

Os testes unitários não precisam de banco. Os de integração sobem a API em memória e consultam o PostgreSQL carregado pelos scripts (seed padrão); usam as mesmas variáveis `PGR_DB_*` da aplicação. Para rodar tudo de uma vez: `dotnet test CrDigital.sln -c Release`.

## Benchmark

```powershell
.\bench\medir.ps1 -Porta 3300 -Repeticoes 30 -Saida .\bench\resultado
```

O script faz 3 requisições de aquecimento e `Repeticoes` medidas em cada rota, grava `medicao.csv` (média, p50, p95, máximo, bytes) e o JSON de cada resposta. Resultados já gravados:

- `bench/legado/`: legado, sem índices, medição original
- `bench/legado-com-indices/`: legado com os índices desta solução aplicados
- `bench/novo/`: esta API, com índices

Resumo (p50, mesma máquina e mesmo banco):

| Rota | Legado | Nova API |
|---|---|---|
| `/api/reunioes` | 520,9 ms | 3,4 ms |
| `/api/dashboard/1` | 860,1 ms | 2,7 ms |
| `/api/piaps` | 468,1 ms | 3,3 ms |
| `/api/escalonamentos` | 304,0 ms | 2,6 ms |
| `/api/reunioes/1/resumo` | 453,0 ms | 4,5 ms |

Para reproduzir a comparação com o legado: `dotnet build legado/Legado.csproj -c Release` e `PORT=3300 dotnet run --project legado -c Release` (precisa do runtime .NET 8).
