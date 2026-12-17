# Diagnóstico e estratégia de migração — backend .NET

Documento produzido antes da implementação do backend em C#/.NET, a partir da
leitura integral do código TypeScript original (domínio, camada de serviço,
Route Handlers, cliente `src/lib/api.ts` e os 27 testes). Ele registra a
arquitetura atual, onde cada regra de negócio vive, os problemas encontrados,
a estratégia de migração adotada e as dúvidas resolvidas preservando o
comportamento atual.

## 1. Arquitetura atual (TypeScript/Next.js)

```
src/
  domain/    Regras puras, sem framework
    types.ts     Hymn, Musician, SundayPlan, VolunteerResponse, INSTRUMENTS
    schedule.ts  datas, palavra do líder, escolha de hinos, rodízio, geração
    assistant.ts substituto, problemas, explicações, perguntas, WhatsApp
    excel.ts     linhas das abas Escala, Repertório e Equipe + CSV
    seed.ts      3 hinos e 12 músicos/cantores reais
  server/    Aplicação + persistência (só servidor)
    service.ts   casos de uso; orquestra e delega regras ao domínio
    validation.ts validação de entrada e ApiError (status + mensagem)
    store.ts     estado inteiro em data/state.json (escrita atômica via tmp)
    http.ts      leitura de JSON e resposta de erro { error: { message, status } }
  app/api/   Route Handlers finos (runtime Node, force-dynamic)
  lib/api.ts Cliente HTTP tipado consumido pela interface
tests/
  domain/    schedule.test.ts (12) + assistant.test.ts (8) = 20 unitários
  api/       api.test.ts (7) integração chamando os Route Handlers
```

Fluxo típico: Route Handler lê o JSON → `service.ts` carrega o estado inteiro
do arquivo → valida → aplica regras do domínio → recalcula contadores →
salva o estado inteiro. Não há banco de dados, autenticação nem concorrência
controlada: é um projeto de estudo local, com um único arquivo JSON como
fonte da verdade.

## 2. Mapa de regras de negócio (onde vive cada uma hoje)

| # | Regra | Onde vive hoje |
|---|---|---|
| R1 | Cada domingo tem exatamente 2 hinos diferentes | `types.ts` (`hymnIds: [number, number]`), `service.validateHymnIds`, `schedule.pickHymns` |
| R2 | Domingo da semana: qualquer data é ajustada para o domingo dela | `schedule.sundayOfWeek`, usado em `service` (PATCH, respostas, substituto, assistente) |
| R3 | Trimestre = 13 domingos a partir do primeiro domingo | `schedule.sundaysOfQuarter` |
| R4 | Mês = só domingos restantes (nunca passado), relativo a "hoje" local | `schedule.sundaysOfMonth` + `validation.todayIso` |
| R5 | Palavra do líder casa com palavras-chave **e letra**, sem acento/caixa, por substring | `schedule.leaderMatchScore` + `normalize` (NFD, remove diacríticos) |
| R6 | Escolha do 1º hino: pontos = casamento − uso no período; desempates: maior casamento, depois uso mais antigo | `schedule.pickHymns` (`byPoints`) |
| R7 | Escolha do 2º hino: mesmos pontos, depois complementaridade (palavras-chave em comum com o 1º), depois `byPoints` | `schedule.pickHymns` |
| R8 | Equilíbrio: o uso dentro do período gerado (e o histórico fora dele) alimenta os pontos, para o hino do líder não dominar | `schedule.generateSchedule` (`registerUsage`) + `service.generatePlans` (contadores só do histórico fora do período) |
| R9 | Rodízio: por função na ordem Violão, Teclado, Baixo, Bateria, Guitarra, Voz; escolhe menos escalado, depois quem descansou há mais tempo | `schedule.buildTeam` |
| R10 | Ninguém ocupa 2 funções no mesmo domingo (geração, ajuste manual e substituto) | `schedule.buildTeam` (`alreadyAssigned`), `service.validateAssignments` |
| R11 | Indisponível fica fora da geração e da sugestão de substituto | `schedule.buildTeam`, `assistant.suggestSubstitute` |
| R12 | Domingo confirmado é preservado ao remontar; só rascunhos são refeitos; o confirmado ainda conta no rodízio/equilíbrio | `schedule.generateSchedule` |
| R13 | Contadores (`timesUsed`, `timesScheduled`, últimas datas) são derivados das escalas, recalculados a cada mutação | `service.recomputeCounters` |
| R14 | Ajuste manual valida: hinos existem e são 2 diferentes; músico existe, toca a função e não está duplicado | `service.validateHymnIds`, `service.validateAssignments` |
| R15 | "Não posso" não troca ninguém: sugere substituto da mesma função, livre no dia, que não recusou, menos escalado no período | `assistant.suggestSubstitute`, `service.setResponse` |
| R16 | Troca de substituto reaplica a validação completa das atribuições | `service.applySubstitute` |
| R17 | Resposta só vale para quem está escalado naquela função naquele domingo; nova resposta substitui a anterior | `service.setResponse` |
| R18 | Problemas detectados (8 tipos) com conserto em um toque quando possível | `assistant.detectProblems` |
| R19 | Explicações "por que esta escala?" por hino e por função | `assistant.explainHymnChoice`, `explainMusicianChoice`, `explainPlan` |
| R20 | Perguntas em linguagem natural por palavras-chave (sobrecarga, problemas, explicação, WhatsApp, sugestão de hino, próximo domingo) | `assistant.askAssistant` |
| R21 | Resumo de WhatsApp com hinos/tons e equipe, em texto fixo | `assistant.whatsAppSummary` |
| R22 | Excel com abas Escala, Repertório e Equipe; tom vazio vira "a definir" | `domain/excel.ts`, `service.exportWorkbook` (lib `xlsx`) |
| R23 | Excluir hino em uso é bloqueado; repertório nunca fica abaixo de 2 hinos | `service.deleteHymn` |
| R24 | Excluir músico remove suas atribuições e indisponibilidades e recalcula contadores | `service.deleteMusician` |
| R25 | Validação de entrada com limites e mensagens pt-BR específicas por campo | `validation.ts`, `service.ts`, rotas |
| R26 | Erros estruturados sem stack trace; erro interno vira mensagem genérica | `http.errorResponse` |
| R27 | Seed: 3 hinos (G, F, sem tom) com palavras-chave; 12 músicos/cantores | `seed.ts`, `store.initialState` |
| R28 | Exemplo garantido: palavra "Poder" → 20/12/2026 com Na unção de Deus + Vem cantar louvores | testes em `schedule.test.ts` e `api.test.ts` |

Detalhes de comportamento que precisam ser preservados fielmente:

- **Ordenações estáveis**: `Array.prototype.sort` é estável; vários desempates
  dependem da ordem original (hinos/músicos por id, planos por data). Em C#,
  `OrderBy` também é estável — os comparadores serão portados na mesma ordem
  de critérios.
- **`leaderMatchScore` conta por substring**, não por palavra inteira: a
  palavra do líder "poder" casa dentro de "poderoso". É o comportamento
  atual e os testes dependem dele.
- **Pontos do hino** usam o uso *do período em geração* somado ao histórico
  fora do período (R8); domingos confirmados dentro do período entram na
  contagem via `registerUsage`.
- **`optionalString` não faz trim** (só `requireString` e itens de lista
  fazem). Tons e palavra do líder são gravados como vieram.
- **PATCH de domingo normaliza a data** para o domingo da semana antes de
  procurar o plano (R2); o mesmo vale para respostas, substituto e
  assistente (explain/whatsapp).
- **`assignments` no PATCH substitui o objeto inteiro**: função ausente ou
  `null` significa "sem ninguém"; chaves desconhecidas são ignoradas.
- **Resposta repetida substitui a anterior** e volta para o fim da lista.
- **"Hoje" é a data local do servidor** (`todayIso`), não UTC.
- **Exportação sem datas exporta tudo**; com datas, filtra; os contadores
  das abas Repertório/Equipe são sempre globais.

## 3. Problemas da arquitetura atual

1. **Persistência em arquivo JSON único**: sem transações, sem concorrência
   segura (duas requisições simultâneas podem se sobrescrever), sem índices,
   sem migração de esquema além de um remendo manual (`responses`).
2. **Estado inteiro carregado/salvo a cada requisição**: simples, mas não
   escala e mistura leitura/escrita de agregados diferentes.
3. **Contadores denormalizados gravados no estado**: são derivados (R13),
   mas ficam persistidos e podem divergir se algum caminho esquecer o
   recálculo.
4. **Regras espalhadas entre domínio e serviço**: parte das invariantes
   (2 hinos, pessoa duplicada, capacidade por função) vive só no
   `service.ts` como validação procedural, não no modelo.
5. **Erros por exceção** (`ApiError` lançado): funciona, mas mistura fluxo
   normal de negócio com exceção e não distingue conflito de validação
   (excluir hino em uso retorna 400, quando semanticamente é 409).
6. **IDs por `max + 1`**: reutiliza ids após exclusão e não é seguro sob
   concorrência.
7. **Sem snapshot de confirmação**: confirmar só muda o status; não há
   registro do que foi confirmado (quando e com qual conteúdo).
8. **Testes de API acoplados ao arquivo de estado** (`HINOS_DATA_FILE`):
   não exercitam HTTP de verdade nem um banco real.
9. **Sem autenticação/autorização** (limitação conhecida e documentada no
   README atual; fora do escopo desta migração).

## 4. Estratégia de migração adotada

Migração **comportamental**, não apenas estrutural: o backend .NET reproduz
os mesmos contratos HTTP/JSON (rotas, payloads, respostas camelCase,
mensagens pt-BR e o exemplo garantido R28) e porta o algoritmo do domínio
fielmente, trocando apenas a infraestrutura.

```
backend/
  src/EscalaDoLouvor.Domain/        entidades ricas, Result Pattern,
                                    Domain Services (geração, assistente,
                                    linhas do Excel) — sem EF, sem HTTP
  src/EscalaDoLouvor.Application/   casos de uso por operação, DTOs,
                                    FluentValidation, portas (repositórios,
                                    exportador Excel, relógio)
  src/EscalaDoLouvor.Infrastructure/ EF Core + Npgsql, configurações,
                                    migrations, repositórios, ClosedXML, seed
  src/EscalaDoLouvor.Api/           controllers finos, ProblemDetails,
                                    middleware global, Swagger, CORS
  tests/EscalaDoLouvor.UnitTests/        os 20 testes de domínio + invariantes
  tests/EscalaDoLouvor.IntegrationTests/ os 7 testes de API via HTTP real
```

Decisões principais:

- **Result Pattern** (`Result`, `Result<T>`, `Error` com `ErrorType`) em
  vez de exceções para fluxo de negócio. A API traduz cada `ErrorType` para
  ProblemDetails (400/404/409/401/403/500) numa única estratégia, incluindo
  as extensões `code` e `message` que o cliente atual lê.
- **Contadores derivados, não persistidos**: `timesUsed`/`timesScheduled`
  são calculados a partir das escalas ao montar os DTOs — mesma saída da
  R13, sem risco de divergência (resolve o problema 3).
- **Invariantes no domínio**: `SundayPlan` garante exatamente 2 hinos
  distintos, domingo válido e ninguém em duas funções; confirmar gera um
  **snapshot** (conteúdo + instante) e protege o domingo de regeneração
  (resolve os problemas 4 e 7).
- **PostgreSQL via EF Core**: uma tabela por agregado, FKs com cascatas
  equivalentes ao comportamento atual, índices nas consultas reais,
  transações na geração de período (resolve os problemas 1 e 2).
- **IDs por identidade do banco** (resolve o problema 6; ver §6).
- **Testes de integração com HTTP real** (`WebApplicationFactory`) contra
  PostgreSQL (Testcontainers ou banco local via variável de ambiente).

## 5. Riscos

| Risco | Mitigação |
|---|---|
| Divergência sutil no algoritmo (desempates, ordem estável) | Porte literal dos comparadores; os 27 testes portados incluem o exemplo R28 e o equilíbrio do trimestre |
| Diferenças de normalização de texto (acentos) entre JS e .NET | `Normalize(FormD)` + remoção de marcas não espaçadas; teste com "Poder"/"Unção" cobre o caminho |
| Fusos: "hoje" local muda conforme o servidor | `TimeProvider` injetável; em contêiner, `TZ=America/Sao_Paulo` documentado |
| Contrato de erro mudar e quebrar a interface | ProblemDetails com `detail` = mensagem pt-BR idêntica + extensões `code`/`message`; o cliente atual já lê esse formato |
| Seed divergir dos dados reais | Seed portado literalmente de `seed.ts` (ids, tons, palavras-chave, funções) e idempotente |
| Excel gerado por outra biblioteca (ClosedXML vs `xlsx`) | Mesmo conteúdo de linhas (domínio); teste de integração abre o `.xlsx` e confere abas e células |

## 6. Dúvidas e decisões (comportamento atual preservado quando ambíguo)

1. **Excluir hino em uso: 400 ou 409?** O TS retorna 400. A missão pede
   conflito → **409 Conflict**, com a mesma mensagem. O mesmo vale para
   "repertório com menos de 2 hinos" (conflito com o estado atual). A
   interface exibe a mensagem, não o status, então nada quebra.
2. **`pickHymns` com menos de 2 hinos**: no TS lança exceção genérica
   (viraria 500), mas é inalcançável pela API (exclusão bloqueada em 2).
   No .NET retorna erro de validação 400 com a mesma mensagem.
3. **IDs reutilizados**: o TS usa `max + 1`; o banco usa identidade e não
   reutiliza. Diferença observável apenas após excluir o maior id e criar
   outro — considerada melhoria, documentada aqui.
4. **`unavailable` com lista vazia**: o TS grava a chave com `[]`; no banco,
   lista vazia = nenhuma linha, e a chave some do JSON. O cliente usa
   `?? []`, então o comportamento visível é o mesmo.
5. **Respostas de músico excluído**: o TS mantém as respostas órfãs. O
   .NET preserva isso (sem FK em `VolunteerResponse.MusicianId`), para o
   estado devolvido ser idêntico. Atribuições e indisponibilidades, como
   no TS, são removidas (FK com cascata).
6. **Snapshot de confirmação**: o TS não tem snapshot; a missão pede um. O
   .NET grava o conteúdo confirmado (hinos, equipe, palavra do líder e
   instante). O snapshot **não** altera nenhuma resposta da API — é
   proteção interna e registro do que foi confirmado. Editar um domingo
   confirmado continua permitido (como no TS); reconfirmar atualiza o
   snapshot.
7. **Precedência de erros de validação**: quando vários campos estão
   errados ao mesmo tempo, a primeira mensagem pode diferir da ordem do
   TS. As mensagens individuais são idênticas; só a ordem entre erros
   simultâneos pode variar.
8. **Corpo JSON inválido**: o TS responde "O corpo da requisição deve ser
   JSON válido." O .NET usa o mesmo texto no ProblemDetails para falhas
   de leitura do corpo.
9. **Autenticação**: continua fora de escopo (o `ErrorType` prevê
   401/403 para evolução futura, sem inventar login agora — YAGNI).
