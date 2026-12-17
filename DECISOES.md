# Decisões técnicas

Este documento registra o que foi encontrado na aplicação de referência (`legado/`), o que foi decidido para a nova solução e os trade-offs avaliados. Tudo o que está aqui foi verificado executando os dois sistemas contra o mesmo banco carregado pelos scripts do desafio (seed `20261130`).

## 1. Diagnóstico do legado

O legado funciona, mas carrega problemas estruturais que explicam a lentidão e tornam o resultado pouco confiável.

### 1.1 Padrão N+1 em todas as rotas

Cada rota faz uma consulta principal e depois, para cada linha, abre novas consultas (planta, pessoa, pilar, indicador, meta, escalonamentos, comentários, autor de cada comentário). O próprio legado conta as consultas no campo `consultas_sql` da resposta:

| Rota | Consultas SQL por requisição |
|---|---|
| `/api/reunioes` | 61 |
| `/api/dashboard/1` | 96 |
| `/api/piaps` | 45 |
| `/api/escalonamentos` | 20 |
| `/api/reunioes/1/resumo` | 28 |

### 1.2 Conexão nova por consulta, sem pool

A connection string fixa `Pooling=false` (comentário no código cita um "incidente de conexões presas"). Cada uma das dezenas de consultas por requisição paga handshake e autenticação com o PostgreSQL. É o principal custo fixo do legado; até o 404 de reunião inexistente leva cerca de 25 ms.

### 1.3 SQL montado por concatenação de texto

Nenhuma consulta é parametrizada. Os filtros passam por regex antes de entrar na string, o que reduz o risco, mas o padrão é frágil e impede plano de execução reaproveitado.

### 1.4 Resultados não determinísticos

- `meta_indicador` tem até 25 linhas para a mesma combinação planta/indicador/período (uma por tipo de período). O legado faz `LIMIT 1` sem `ORDER BY`, então o `tipo_periodo` devolvido depende da ordem física da tabela.
- No dashboard, as medições do dia vêm com `LIMIT 8` sem `ORDER BY`, enquanto há em média 17 e até 51 medições por planta/dia. O painel mostra um subconjunto arbitrário e repete a mesma lista para snapshots do mesmo período.

### 1.5 Regra de semáforo do OEE errada no resumo da reunião

O dashboard e o resumo implementam o semáforo duas vezes, com regras diferentes. No resumo, o OEE (indicador em que maior é melhor, verde ≥ 85, amarelo ≥ 75) é avaliado assim: se o valor for menor que o limite amarelo, verifica se é maior ou igual ao limite verde. Essa condição nunca é verdadeira, logo o OEE no resumo nunca fica amarelo e qualquer valor acima de 75 vira verde. Caso real na base: medição `40004` da reunião 4, OEE `83,32`, legado devolve `VERDE`; a regra correta (a mesma que o legado usa no dashboard) devolve `AMARELO`.

### 1.6 Outros pontos

- Health check devolve HTTP 500 quando o banco cai; para sonda de orquestrador o código correto é 503.
- Erros internos devolvem `ex.Message` ao cliente.
- Estado mutável estático (dicionários, listas, contadores) protegido por um único `lock` global, nunca limpo, sem utilidade para a resposta.
- Servidor em `HttpListener` com `Task.Run` por requisição e sem cancelamento.
- Limites de página fixos (12 reuniões, 10 snapshots, 12 PIAPS, 15 escalonamentos) sem forma de pedir a próxima página.
- Telemetria interna (`tempo_ms`, `consultas_sql`) misturada ao payload de negócio.
- Quatro cópias dos mesmos conversores de tipo, uma por classe.

## 2. Decisões da nova solução

### 2.1 Stack

.NET 10 LTS, ASP.NET Core Minimal API, Npgsql direto (sem ORM) e xUnit. O enunciado permite .NET 10 ou Node.js e a referência está em C#; ficar na mesma linguagem facilita a comparação lado a lado. ORM foi descartado porque o problema é de consulta: as rotas são leitura agregada e o ganho vem de controlar exatamente o SQL executado.

### 2.2 Uma ida ao banco por rota

Cada rota monta um `NpgsqlBatch` com todas as instruções necessárias e executa em uma única ida ao servidor. As listas aninhadas (participantes, pilares, planos, comentários, escalonamentos) voltam como conjuntos de resultados separados, filtrados pela mesma subconsulta de página, e são costuradas em memória por id.

| Rota | Instruções no lote | Idas ao banco |
|---|---|---|
| `/api/reunioes` | 3 (total, página com agregados, planos da página) | 1 |
| `/api/dashboard/:plantaId` | 3 (planta, snapshots, KPIs dos períodos) | 1 |
| `/api/piaps` | 4 (total, página com autor, escalonamentos, 5 comentários recentes por PIAP) | 1 |
| `/api/escalonamentos` | 2 (total, página com anterior, PIAP e profundidade da cadeia) | 1 |
| `/api/reunioes/:id/resumo` | 9 (um bloco por seção do resumo) | 1 |

A contagem foi confirmada com o log do Npgsql em nível `Debug`: uma entrada `Batch execution completed` por requisição.

### 2.3 Pool de conexões

`NpgsqlDataSource` único por aplicação, pool de 2 a 50 conexões, timeout de comando de 15 s. O "incidente de conexões presas" do legado é sintoma de conexões não descartadas; a nova solução usa `await using` em lote e leitor, então o pool é seguro.

### 2.4 SQL parametrizado

Todo valor vindo do cliente entra como parâmetro Npgsql. A única montagem dinâmica é a cláusula `WHERE`, feita a partir de condições fixas no código (`r.planta_id = @planta_id`), nunca de texto do usuário.

### 2.5 Índices

O esquema original só tem chaves primárias. `sql/indices.sql` cria índices nas chaves estrangeiras e nas colunas de filtro e ordenação usadas pelas rotas, com `CREATE INDEX IF NOT EXISTS` para ser idempotente. Os mais relevantes:

- `indicador_valor (planta_id, periodo, indicador_id, id DESC)` e `meta_indicador (planta_id, indicador_id, periodo, id DESC)`: atendem os `LATERAL ... LIMIT 1` do dashboard sem varrer 64 mil linhas.
- `comentario (entidade_tipo, entidade_id, criado_em DESC, id DESC)`: comentários recentes por entidade em uma leitura de índice.
- `dashboard_snapshot (planta_id, periodo DESC, id DESC)`: snapshots mais recentes sem ordenação em memória.
- `piap (upper(status), id)`: filtro de status insensível a caixa sem `seq scan`.

Sem os índices a nova API já ficava entre 10 e 90 ms por rota (570 ms no dashboard); com eles, entre 1 e 5 ms. O custo é espaço em disco e escrita um pouco mais cara, aceitável para um módulo de leitura intensiva.

### 2.6 Regras de negócio em um único lugar

O projeto `CrDigital.Dominio` concentra as regras, sem dependência de banco ou HTTP, e é coberto por testes unitários:

- **Semáforo**: uma única regra para todos os indicadores. A direção (maior ou menor é melhor) é deduzida dos próprios limites: se `limite_verde > limite_amarelo` o indicador é "maior melhor" (OEE), senão "menor melhor" (Delay, Speed Loss, Waste). Isso elimina a comparação por nome e o bug descrito em 1.5.
- **Override**: valor efetivo é o override quando numérico, senão o real; o real original é sempre preservado na resposta para auditoria.
- **Meta**: meta do período quando existe (preferindo `tipo_periodo = DIA`, depois a mais recente), senão a meta padrão do indicador. Determinístico.
- **Tendência**: lida do `kpi_json` (`tendencia` ou `trend`); se ausente, calculada comparando o OEE com o snapshot anterior.
- **Nível hierárquico**: normalização N1..N5 e classificação do salto (direto, acelerado, emergencial, reabertura, devolução).
- **Plano de ação aberto**: não concluído e status diferente de CONCLUIDO/CANCELADO, mesma regra que o legado aplicava inline.
- **PIAP aberto**: status fora de CONCLUIDO/FECHADO/RESOLVIDO.
- **Paginação e identificadores**: validação centralizada com mensagens de erro descritivas.

### 2.7 Contratos de resposta

Os nomes de campo e a estrutura do legado foram mantidos (`snake_case`, `itens`, `planta_nome`, `campo_escalonado_id`, `piap_resumo` etc.), com estas mudanças deliberadas:

- Listas trazem `total` (quantidade total que atende ao filtro), `pagina` e `tamanho`; os parâmetros `pagina` e `tamanho` (máximo 100) permitem percorrer tudo. Tamanhos padrão iguais aos do legado.
- `tempo_ms` e `consultas_sql` saíram do corpo; medição fica no benchmark.
- Datas em ISO 8601 (`2026-02-13T15:00:00`) em vez de `2026-02-13 15:00:00`.
- Dashboard: `kpis` passa a ter exatamente os 4 indicadores por snapshot, cada um com a última medição do dia (`real`, `acumulado`, `override_valor`, `valor_efetivo`, `origem`), a quantidade de medições do dia (`medicoes`), a meta resolvida e o semáforo. Substitui a lista arbitrária de até 8 medições.
- Campos novos: `aberto` em planos e PIAPS, `tipo_movimento` e `profundidade_cadeia` em escalonamentos (calculada com CTE recursiva e proteção contra ciclo), `total_presentes`/`total_ausentes` no resumo, `dias` no dashboard.
- Erros: `400` para parâmetro inválido, `404` para reunião ou planta inexistente, `405` para método diferente de GET, `503` para banco indisponível no health. Sempre `{"erro": "..."}` sem detalhe interno.

### 2.8 Configuração

Mesmas variáveis do legado (`PGR_DB_HOST`, `PGR_DB_PORT`, `PGR_DB_NAME`, `PGR_DB_USER`, `PGR_DB_PASSWORD`, `PORT`) e mesmos padrões (`localhost:55432`, `pgr_teste`, `pgr_dev`, porta `3300`). Valor inválido de porta derruba a aplicação na subida com a mensagem nomeando a variável.

## 3. Resultado medido

Mesma máquina, mesmo banco (índices aplicados para os dois), 3 requisições de aquecimento e 30 medidas por rota com `bench/medir.ps1`. Detalhes em `bench/novo/medicao.csv` e `bench/legado-com-indices/medicao.csv`; a medição original do legado sem índices está em `bench/legado/medicao.csv`.

| Rota | Legado p50 | Nova p50 | Legado consultas | Nova idas ao banco |
|---|---|---|---|---|
| `/api/reunioes` | 520,9 ms | 3,4 ms | 61 | 1 |
| `/api/dashboard/1` | 860,1 ms | 2,7 ms | 96 | 1 |
| `/api/piaps` | 468,1 ms | 3,3 ms | 45 | 1 |
| `/api/escalonamentos` | 304,0 ms | 2,6 ms | 20 | 1 |
| `/api/reunioes/1/resumo` | 453,0 ms | 4,5 ms | 28 | 1 |
| `/api/reunioes/999999/resumo` (404) | 23,2 ms | 3,5 ms | 1 | 1 |

Os valores devolvidos foram conferidos contra o legado para a reunião 1 (participantes, pilares, tempo total, indicadores, comentários) e são idênticos onde a regra do legado está correta.

## 4. Testes

- **Unitários (151)**: regras do domínio (semáforo nas duas direções e nos limites, override com vírgula e ponto, meta, tendência, níveis e saltos, plano/PIAP aberto, paginação, identificadores) e configuração (variáveis, padrões, portas inválidas, connection string, senha fora do `ToString`).
- **Integração (42)**: todas as rotas contra o banco real carregado pelo desafio, incluindo filtros, paginação, valores conhecidos da base (reunião 1 e 2, planta 1, PIAP 1, escalonamento 5), 400 para cada parâmetro inválido, 404 de reunião e planta, 405 e health com banco fora.

Um dos testes unitários detectou um defeito durante o desenvolvimento (`NaN` passava na conversão numérica); a correção foi feita no domínio e o teste permaneceu.

## 5. Trade-offs e o que ficou de fora

- **Frontend**: não construído. A entrega tem foco em backend, conforme o enunciado permite.
- **Cache de aplicação**: não adotado. Com uma ida ao banco por rota e tempos de poucos milissegundos, um cache só adicionaria risco de dado desatualizado no painel.
- **Materialização de agregados**: descartada pelo mesmo motivo; os índices resolvem o volume atual (64 mil medições) com folga.
- **Índices fora do `schema.sql` original**: mantidos em arquivo separado para não alterar o esquema fornecido pelo desafio e deixar explícito o que foi adicionado.
- **Compatibilidade de contrato**: as mudanças da seção 2.7 quebram clientes que dependiam de `tempo_ms`/`consultas_sql` ou do formato de data com espaço. Foram aceitas porque melhoram o contrato e estão documentadas.
- **`turno` em `/api/reunioes`**: filtro não documentado do legado, não reimplementado.
