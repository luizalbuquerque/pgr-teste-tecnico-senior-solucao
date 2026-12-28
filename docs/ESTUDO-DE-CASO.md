# Estudo de caso: modernização do backend do CR Digital

Este documento conta a história da solução: o que havia de errado no legado, o que foi corrigido e de que forma. O [DECISOES.md](../DECISOES.md) é a referência técnica completa; aqui o foco é o raciocínio por trás de cada escolha e onde ela aparece no código.

## Resumo

| | Legado | Nova API |
|---|---|---|
| Consultas ao banco por requisição | 20 a 96 | 1 ida ao banco (lote) |
| Conexões | uma nova por consulta, sem pool | pool compartilhado (2 a 50) |
| Tempo típico (p50) | 140 a 860 ms | 2,6 a 4,5 ms |
| SQL | concatenado como texto | 100% parametrizado |
| Regras de negócio | espalhadas e duplicadas, com divergência | um projeto de domínio, sem dependência de banco ou HTTP |
| Resultado | não determinístico em duas rotas | determinístico |
| Testes | nenhum | 151 unitários + 42 de integração |

Mesmas rotas, mesmas variáveis de ambiente, mesmo banco e mesmo formato de resposta, com as poucas mudanças de contrato listadas na seção 4.6.

---

## 1. Ponto de partida

O legado é um servidor `HttpListener` em .NET 8 com seis rotas de leitura sobre um PostgreSQL 16. A primeira etapa foi medir antes de mudar qualquer coisa: banco carregado com a seed do desafio (`20261130`), 3 requisições de aquecimento e 30 medidas por rota com [bench/medir.ps1](../bench/medir.ps1). Esse baseline foi versionado em [bench/legado/medicao.csv](../bench/legado/medicao.csv) antes da primeira linha da solução, para que toda comparação posterior partisse de um número real.

O próprio legado devolve no corpo da resposta quantas consultas executou (`consultas_sql`). Esse campo foi o fio da meada.

## 2. Problemas encontrados

### 2.1 N+1 em todas as rotas

Cada rota faz uma consulta principal e, para cada linha devolvida, abre novas consultas para buscar planta, pessoa, pilar, indicador, meta, escalonamentos, comentários e o autor de cada comentário.

| Rota | Consultas por requisição |
|---|---|
| `/api/reunioes` | 61 |
| `/api/dashboard/1` | 96 |
| `/api/piaps` | 45 |
| `/api/escalonamentos` | 20 |
| `/api/reunioes/1/resumo` | 28 |

O custo cresce com o tamanho da página, não com o volume de dados que o cliente realmente precisa.

### 2.2 Uma conexão nova por consulta

A connection string desliga o pool de forma explícita ([legado/Program.cs#L74-L81](../legado/Program.cs#L74-L81)):

```csharp
// Pooling desativado por causa do incidente de conexoes presas no turno C (revisar depois da parada)
";Pooling=false;Timeout=10;Command Timeout=30;"
```

Somado ao N+1, cada requisição do dashboard abre e autentica 96 conexões no PostgreSQL. O "incidente de conexões presas" é sintoma de conexão não devolvida ao pool. Desligar o pool escondeu o sintoma e transformou o problema em lentidão permanente.

### 2.3 SQL montado por concatenação

Nenhuma consulta é parametrizada. Os filtros passam por uma regex antes de entrar na string, o que reduz o risco de injeção, mas a proteção depende de cada ponto lembrar de chamar a validação. Além disso, como o texto muda a cada valor, o PostgreSQL não reaproveita o plano de execução.

### 2.4 Resultados que mudam sem ninguém alterar o dado

- **Meta do indicador**: `meta_indicador` tem até 25 linhas para a mesma combinação planta/indicador/período, uma por tipo de período. O legado faz `LIMIT 1` sem `ORDER BY` ([legado/GerenciadorCrDigital.cs#L729](../legado/GerenciadorCrDigital.cs#L729), [legado/MotorIndicadoresLegado.cs#L291](../legado/MotorIndicadoresLegado.cs#L291)). A meta exibida depende da ordem física das linhas, que o PostgreSQL não garante, e o `tipo_periodo` devolvido pode mudar sem que o dado mude.
- **Medições do dashboard**: `LIMIT 8` sem `ORDER BY` ([legado/MotorIndicadoresLegado.cs#L248](../legado/MotorIndicadoresLegado.cs#L248)), quando há em média 17 e até 51 medições por planta e dia. O painel mostra um recorte arbitrário.

### 2.5 Semáforo do OEE errado no resumo da reunião

A regra do semáforo foi escrita duas vezes. A versão do dashboard está correta ([legado/MotorIndicadoresLegado.cs#L466](../legado/MotorIndicadoresLegado.cs#L466)). A do resumo da reunião ([legado/GerenciadorCrDigital.cs#L690-L700](../legado/GerenciadorCrDigital.cs#L690-L700)) não está:

```csharp
if (valorEfetivo < limiteAmarelo)          // abaixo de 75...
{
    if (valorEfetivo >= limiteVerde)       // ...e ao mesmo tempo acima de 85? nunca
        cor = "AMARELO";
    else
        cor = "VERMELHO";
}
// entre 75 e 85 nenhum ramo é executado: a cor fica no valor inicial, VERDE
```

O OEE nunca fica amarelo no resumo. Caso real da base: medição `40004` da reunião 4, OEE `83,32`. O legado devolve `VERDE`; pela regra do próprio dashboard, o correto é `AMARELO`. É o tipo de defeito que passa despercebido justamente porque a tela "parece boa".

### 2.6 Outros pontos

- O health check devolve `500` quando o banco cai. Para sonda de orquestrador o código adequado é `503`.
- Erros internos devolvem `ex.Message` ao cliente.
- Há estado estático mutável (dicionários, listas, contadores) protegido por um único `lock` global, que nunca é limpo e não contribui para a resposta.
- Cada requisição roda em `Task.Run`, sem cancelamento.
- Os tamanhos de página são fixos e não há como pedir a página seguinte.
- A telemetria (`tempo_ms`, `consultas_sql`) vai misturada ao payload de negócio.
- Existem quatro cópias dos mesmos conversores de tipo, uma por classe.

---

## 3. O que foi resolvido

| Problema | Solução | Onde |
|---|---|---|
| N+1 | Um `NpgsqlBatch` por rota, listas aninhadas costuradas em memória | `src/CrDigital.Api/Infraestrutura/Leitura/` |
| Sem pool | `NpgsqlDataSource` singleton com pool e `await using` | [ExtensoesBanco.cs](../src/CrDigital.Api/Infraestrutura/ExtensoesBanco.cs) |
| SQL concatenado | Parâmetros Npgsql em todo valor vindo do cliente | [ConsultaSql.cs](../src/CrDigital.Api/Infraestrutura/ConsultaSql.cs) |
| Esquema só com chaves primárias | Índices nas chaves estrangeiras e nas colunas de filtro e ordenação | [sql/indices.sql](../sql/indices.sql) |
| Não determinismo | `ORDER BY` explícito e regra de desempate documentada | repositórios + [MetaIndicador.cs](../src/CrDigital.Dominio/Indicadores/MetaIndicador.cs) |
| Semáforo divergente | Uma regra única, com a direção deduzida dos limites | [Semaforo.cs](../src/CrDigital.Dominio/Indicadores/Semaforo.cs) |
| Erros vazando detalhe | Tratador global com resposta neutra, `400`/`404`/`405`/`503` corretos | [TratamentoErros.cs](../src/CrDigital.Api/Endpoints/TratamentoErros.cs) |
| Paginação fixa | `pagina`/`tamanho` validados, `total` na resposta | [Paginacao.cs](../src/CrDigital.Dominio/Consulta/Paginacao.cs) |
| Estado global e `lock` | Removidos; repositórios sem estado | — |

---

## 4. Como foi resolvido

### 4.1 Uma ida ao banco por requisição

A mudança de maior impacto. Em vez de uma consulta por linha, cada rota monta um lote com todas as instruções de que precisa e envia tudo de uma vez:

```mermaid
sequenceDiagram
    participant C as Cliente
    participant L as Legado
    participant DB as PostgreSQL
    C->>L: GET /api/dashboard/1
    loop 96 vezes
        L->>DB: abre conexão + consulta
        DB-->>L: linhas
    end
    L-->>C: 200 (~700 ms)
```

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as Nova API
    participant DB as PostgreSQL
    C->>A: GET /api/dashboard/1
    A->>DB: conexão do pool + lote (3 instruções)
    DB-->>A: 3 conjuntos de resultado
    A-->>C: 200 (~3 ms)
```

| Rota | Instruções no lote | Idas ao banco |
|---|---|---|
| `/api/reunioes` | 3 | 1 |
| `/api/dashboard/:plantaId` | 3 | 1 |
| `/api/piaps` | 4 | 1 |
| `/api/escalonamentos` | 2 | 1 |
| `/api/reunioes/:id/resumo` | 9 | 1 |

As listas filhas (participantes, pilares, planos, comentários, escalonamentos) são filtradas pela mesma subconsulta da página e voltam como conjuntos de resultado separados. A montagem final é feita em memória por id. Isso evita o produto cartesiano de um `JOIN` único e mantém cada consulta simples de ler e de indexar.

No dashboard, a meta e a última medição de cada indicador são resolvidas no próprio banco com `LEFT JOIN LATERAL ... ORDER BY ... LIMIT 1`, que é exatamente o padrão que os índices compostos atendem ([RepositorioDashboard.cs](../src/CrDigital.Api/Infraestrutura/Leitura/RepositorioDashboard.cs)).

A contagem de uma ida por requisição foi conferida no log do Npgsql em nível `Debug`: uma entrada `Batch execution completed` por chamada.

### 4.2 Pool de conexões

Um único `NpgsqlDataSource` registrado como singleton, com pool de 2 a 50 conexões, 5 s para obter conexão e 15 s de timeout de comando ([ConfiguracaoBanco.cs](../src/CrDigital.Api/Configuracao/ConfiguracaoBanco.cs)). Lote e leitor são abertos com `await using`, o que garante a devolução da conexão mesmo em exceção. O motivo original para desligar o pool (conexões presas) deixa de existir porque nenhuma conexão fica sem dono.

### 4.3 SQL parametrizado

O [ConsultaSql](../src/CrDigital.Api/Infraestrutura/ConsultaSql.cs) é um construtor pequeno: cada filtro entra como par condição fixa + parâmetro, e a única parte dinâmica é a junção das condições no `WHERE`. Texto vindo do usuário nunca vira SQL.

```csharp
// RepositorioReunioes.ListarAsync
var consulta = new ConsultaSql();
if (filtro.PlantaId.HasValue)
{
    consulta.Filtrar("r.planta_id = @planta_id", "planta_id", filtro.PlantaId.Value);
}

if (filtro.Nivel is not null)
{
    consulta.Filtrar("r.nivel = @nivel", "nivel", filtro.Nivel);
}
```

### 4.4 Índices

O esquema fornecido tem apenas chaves primárias. Os índices foram escolhidos a partir das consultas reais, coluna de igualdade primeiro e coluna de ordenação por último, para que cada `LIMIT 1` seja resolvido com uma leitura de índice:

- `indicador_valor (planta_id, periodo, indicador_id, id DESC)`
- `meta_indicador (planta_id, indicador_id, periodo, id DESC)`
- `comentario (entidade_tipo, entidade_id, criado_em DESC, id DESC)`
- `dashboard_snapshot (planta_id, periodo DESC, id DESC)`
- `piap (upper(status), id)`, para o filtro de status sem diferenciar maiúsculas

Os índices ficam em [sql/indices.sql](../sql/indices.sql), separados do `schema.sql` original, com `CREATE INDEX IF NOT EXISTS` para que o script possa ser reaplicado.

Os índices sozinhos não resolvem o legado. As duas medições dele, sem e com índices, ficaram na faixa de centenas de milissegundos, porque o custo dele está na quantidade de consultas e conexões, não na leitura de disco. Na nova API o efeito é o contrário: sem índices ela ficava entre 10 e 90 ms por rota (570 ms no dashboard), e com eles cai para 1 a 5 ms.

### 4.5 Regras de negócio em um único lugar

O projeto [CrDigital.Dominio](../src/CrDigital.Dominio) não referencia banco nem HTTP. Toda regra que decide um valor exibido mora ali e é testada isoladamente:

- **Semáforo**: uma única função para os quatro indicadores. Em vez de comparar o nome (`if (nome == "OEE")`), a direção sai dos próprios limites cadastrados. Se `limite_verde > limite_amarelo`, maior é melhor (caso do OEE); senão, menor é melhor (Delay, Speed Loss, Waste). Um indicador novo passa a funcionar sem mudar código, e o defeito da seção 2.5 deixa de ser possível.
- **Override**: o valor efetivo é o override quando numérico; senão, o real. O real original sempre volta na resposta, para auditoria.
- **Meta**: a do período, preferindo `tipo_periodo = DIA` e depois a mais recente; na falta dela, a meta padrão do indicador.
- **Tendência**: lida do `kpi_json` (`tendencia` ou `trend`); se ausente, calculada pela variação do OEE em relação ao snapshot anterior.
- **Escalonamento**: normalização N1..N5 e classificação do salto em direto, acelerado, emergencial, reabertura ou devolução.
- **Plano e PIAP abertos**, **paginação** e **identificadores**: validação centralizada, com mensagem de erro que diz o que se esperava.

### 4.6 Contratos e erros

Os nomes e a estrutura do legado foram mantidos (`snake_case`, `itens`, `planta_nome`, `campo_escalonado_id`, `piap_resumo`), para que um cliente existente precise de pouca ou nenhuma mudança. As alterações são deliberadas e documentadas:

- Listas passam a trazer `total`, `pagina` e `tamanho`, e aceitam `pagina`/`tamanho` (máximo 100).
- `tempo_ms` e `consultas_sql` saem do corpo; medição é papel do benchmark e da observabilidade, não do payload.
- As datas passam a seguir ISO 8601.
- No dashboard, cada snapshot traz exatamente os 4 KPIs, com a última medição do dia e a quantidade de medições, no lugar da lista arbitrária de até 8.
- Os erros passam a ser `400`, `404`, `405` e `503` coerentes, sempre `{"erro": "..."}` e sem detalhe interno.

---

## 5. Padrões e práticas aplicados

| Padrão / prática | Onde | Por quê |
|---|---|---|
| **Repository** (lado de leitura) | `RepositorioReunioes`, `RepositorioDashboard`, `RepositorioPiaps`, `RepositorioEscalonamentos` | Isola o SQL e a montagem do resultado; o endpoint só valida e delega |
| **Núcleo funcional, casca imperativa** | `CrDigital.Dominio` (puro) × `CrDigital.Api` (I/O) | Regras testáveis sem banco, em milissegundos |
| **Value Object** | `Paginacao` (`record`), `Medicao` (`record struct`) | Imutáveis, com igualdade por valor e invariantes no próprio tipo |
| **Builder** | `ConsultaSql` (`Filtrar` → `Comando`) | Monta filtros opcionais sem concatenar texto do usuário |
| **Lote por requisição** (anti N+1) | `NpgsqlBatch` em cada repositório | Uma ida ao banco por rota |
| **Object Pool** | `NpgsqlDataSource` | Reaproveita conexões autenticadas |
| **Injeção de dependência / Composition Root** | `AdicionarBanco()` e `Mapear*()` em [Program.cs](../src/CrDigital.Api/Program.cs) | Montagem da aplicação em um só lugar, legível em poucas linhas |
| **Try-Parse** | `Paginacao.TentarCriar`, `Nivel.TentarNormalizar`, `NumeroTexto.TentarConverter` | Entrada inválida é fluxo esperado, não exceção |
| **Fail-fast na configuração** | `ConfiguracaoServidor`, `ConfiguracaoBanco` | Porta ou variável inválida derruba a subida com a mensagem certa, em vez de falhar na primeira requisição |
| **Tratador global de erros + rota de fallback** | `TratamentoErros` | Um único ponto decide o formato de erro e os códigos `404`/`405` |
| **Fixture de aplicação em memória** | `FabricaApi : WebApplicationFactory<Program>` | Testes de integração exercitam a pilha HTTP real contra o banco real |

A ausência de ORM foi uma escolha, não omissão: as rotas são leitura agregada, e o ganho estava justamente em controlar cada instrução SQL enviada.

---

## 6. Como foi validado

- **Testes unitários (151)**: semáforo nas duas direções e exatamente nos limites, override com vírgula e ponto, meta, tendência, níveis e saltos, plano e PIAP abertos, paginação, identificadores e configuração (inclusive senha fora do `ToString`). Um deles pegou um defeito real durante o desenvolvimento: `NaN` passava na conversão numérica. A correção foi feita no domínio e o teste ficou.
- **Testes de integração (42)**: todas as rotas contra o banco carregado pelo desafio, com valores conhecidos da base (reuniões 1 e 2, planta 1, PIAP 1, escalonamento 5), um `400` para cada parâmetro inválido, os `404`, o `405` e o health com o banco fora.
- **Equivalência com o legado**: os valores da reunião 1 (participantes, pilares, tempo total, indicadores, comentários) foram comparados campo a campo e são idênticos onde a regra do legado está correta. Onde não está, a diferença é a correção documentada na seção 2.
- **Desempenho**: mesma máquina, mesmo banco e mesmo script para as três medições.

| Rota | Legado (sem índices) | Legado (com índices) | Nova API |
|---|---|---|---|
| `/api/reunioes` | 430,9 ms | 520,9 ms | 3,4 ms |
| `/api/dashboard/1` | 696,5 ms | 860,1 ms | 2,7 ms |
| `/api/piaps` | 367,8 ms | 468,1 ms | 3,3 ms |
| `/api/escalonamentos` | 139,9 ms | 304,0 ms | 2,6 ms |
| `/api/reunioes/1/resumo` | 198,9 ms | 453,0 ms | 4,5 ms |

Valores p50 de 30 medidas. Os arquivos completos (média, p95, máximo e bytes) estão em [bench/](../bench).

---

## 7. Trade-offs e próximos passos

**Deixado de fora de propósito**

- **Cache de aplicação**: com uma ida ao banco e respostas de poucos milissegundos, cache só acrescentaria o risco de painel desatualizado.
- **Visões materializadas**: os índices atendem o volume atual (64 mil medições) com folga.
- **Frontend**: a entrega é de backend, como o enunciado permite.
- **Filtro `turno` em `/api/reunioes`**: não estava documentado no legado e não foi reimplementado.

**O que eu faria numa evolução para produção**

- Tracing e métricas com OpenTelemetry, no lugar do `tempo_ms` que saiu do payload.
- Pipeline de CI rodando as duas suítes, com o banco de integração em container efêmero.
- Teste de carga com concorrência (k6 ou NBomber), para dimensionar o tamanho máximo do pool.
- Se o volume crescer em ordens de grandeza: particionar `indicador_valor` por período e, só então, avaliar a materialização dos agregados do dashboard.
