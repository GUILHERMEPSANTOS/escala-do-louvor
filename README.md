# Escala do Louvor — Hinos e Escalas de Domingo da Igreja

Aplicativo para montar as escalas de domingo da igreja: escolhe 2 hinos
por domingo a partir da palavra do líder, faz rodízio justo de músicos e
cantores, confirma presença e exporta em Excel. Backend C#/.NET (Clean
Architecture + DDD) com PostgreSQL e frontend Next.js/React/TypeScript.

Agentes de IA e novos contribuidores: comecem por
[AGENTS.md](AGENTS.md), que resume regras de negócio, comandos e
convenções do projeto.

Este projeto é a versão em código aberto (para estudar, rodar e evoluir)
do aplicativo usado pela equipe, atualizado para a versão atual do app
(painel de trabalho, montagem guiada, modo voluntário, assistente e design
system profissional). Stack: **Next.js (App Router)**, **React** e
**TypeScript** no frontend; **C#/.NET 9** (ASP.NET Core) e **PostgreSQL**
no backend, seguindo as diretrizes de engenharia do Guilherme (Clean
Code, KISS, DRY, SOLID/YAGNI quando agregam valor, separação de
responsabilidades, tipagem explícita sem `any`, componentes pequenos,
testes nas regras de negócio e sem overengineering).

O backend nasceu como Route Handlers do Next.js com persistência em
arquivo JSON e foi migrado para .NET + PostgreSQL preservando os mesmos
contratos HTTP/JSON e o mesmo algoritmo de escala. O diagnóstico da
migração (arquitetura anterior, mapa de regras, decisões e riscos) está
em `docs/diagnostico-e-migracao.md`.

## Como rodar

### Backend + banco (Docker Compose)

Pré-requisito: Docker com Compose.

```bash
docker compose up --build   # PostgreSQL em :5432 e API em http://localhost:5080
```

A API aplica as migrations e o seed (3 hinos e 12 músicos/cantores) na
subida. Documentação interativa em http://localhost:5080/swagger e
saúde em http://localhost:5080/health. As credenciais padrão são de
desenvolvimento; ajuste `POSTGRES_PASSWORD` em um `.env` (ver
`.env.example`) para qualquer outro ambiente.

### Backend sem Docker

Pré-requisitos: .NET SDK 9 e um PostgreSQL acessível.

```bash
cd backend
dotnet run --project src/EscalaDoLouvor.Api   # API em http://localhost:5080
```

A connection string fica em `ConnectionStrings:Default`
(`appsettings.json`) ou na variável `ConnectionStrings__Default`.
Migrations novas:

```bash
cd backend
dotnet tool restore   # instala o dotnet-ef local (primeira vez)
dotnet ef migrations add NomeDaMigration \
  --project src/EscalaDoLouvor.Infrastructure --output-dir Persistence/Migrations
dotnet ef database update --project src/EscalaDoLouvor.Infrastructure
```

### Frontend

Pré-requisito: Node.js 20 ou mais recente, com o backend rodando.

```bash
cd frontend
npm install     # instala as dependências
npm run dev     # sobe o aplicativo em http://localhost:3000
```

Outros comandos:

```bash
npm run typecheck # checagem de tipos (tsc --noEmit)
npm run lint      # ESLint
npm run build     # build de produção
npm start         # roda o build de produção
```

### Testes do backend

```bash
cd backend
dotnet test   # unitários (domínio) + integração (HTTP + PostgreSQL)
```

Os testes de integração sobem um PostgreSQL descartável com
Testcontainers (requer Docker). Sem Docker, aponte
`ESCALA_TEST_CONNECTION` para um PostgreSQL local (connection string
administrativa do banco `postgres`); a suíte cria e apaga um banco
temporário sozinha.

## O que o aplicativo faz

- **Início (painel de trabalho):** próximo domingo com hinos, tons e
  equipe; pendências detectadas pelo assistente com conserto em um toque;
  próximos domingos em lista; "Pedir ajuda" em linguagem natural (com
  sugestões prontas e microfone quando o navegador permite).
- **Escalas:** montagem guiada em 3 passos (período → palavra do líder →
  conferir e montar, com Voltar sem perder as escolhas), calendário
  clicável, lista, detalhe do domingo com "Por que esta escala?", ajuste
  manual, confirmação com Desfazer, mensagem pronta para o WhatsApp e
  exportação em Excel.
- **Minha escala (modo voluntário):** a pessoa toca no próprio nome, vê só
  os domingos dela e responde "Posso" / "Não posso"; ao recusar, o
  assistente sugere um substituto da mesma função em um toque.
- **Hinos:** repertório com tom da equipe editável ao lado do nome,
  palavras-chave e cadastro de novos hinos.
- **Equipe:** músicos e cantores por função, indisponibilidades.
- **Ajuda:** tour de primeiro uso (3 telas), botão "Letras maiores" e
  perguntas frequentes em linguagem simples.

O **assistente** usa regras do próprio domínio (sem serviço externo):
explica por que cada hino e cada pessoa foram escolhidos, detecta
problemas (indisponível escalado, recusa sem troca, função vazia, pessoa
em duas funções, hino sem tom, repetição em domingos seguidos, sobrecarga,
domingo próximo sem confirmar) e responde perguntas como "Quem está
sobrecarregado?" e "Conferir problemas".

## Design system

Neutros quentes + um acento funcional (azul sóbrio `#1D4ED8`); Inter com
escala tipográfica contida (corpo 16px; modo "Letras maiores" em 19px);
hierarquia por peso e cor; superfícies separadas por borda de 1px (sombra
só em diálogos e toast); raios contidos (8px em controles, 12px em
superfícies); selos de status discretos (rascunho âmbar, confirmado verde);
ícones Lucide de traço fino sempre com texto; alvos de toque ≥44px e
contraste ≥4.5:1. Os tokens ficam em `frontend/src/app/globals.css`.

## Arquitetura

```
backend/
  src/EscalaDoLouvor.Domain/        Regras de negócio puras, sem EF nem HTTP:
             - Hymn, Musician, SundayPlan, VolunteerResponse (entidades
               com invariantes: 2 hinos por domingo, ninguém em duas
               funções, snapshot ao confirmar)
             - ScheduleGenerator: geração (trimestre/mês/data), palavra
               do líder, equilíbrio de uso, rodízio justo, preservação
               de domingos confirmados
             - SubstituteSuggester, ProblemDetector, PlanExplainer,
               AssistantQuestions, WhatsAppSummaryBuilder
             - ExcelRows: conteúdo das abas Escala, Repertório e Equipe
             - Result/Error: Result Pattern (Validation, NotFound,
               Conflict, Unauthorized, Forbidden, Failure)
             - SeedData: dados reais (3 hinos com tons G/F e
               palavras-chave, 12 músicos/cantores)
  src/EscalaDoLouvor.Application/   Casos de uso por operação (gerar,
             ajustar domingo, CRUD, respostas, assistente, exportar),
             DTOs do contrato HTTP e validação com FluentValidation
  src/EscalaDoLouvor.Infrastructure/ EF Core + Npgsql (configurações por
             entidade, migrations, índices, transações), repositórios,
             seed idempotente e exportador Excel com ClosedXML
  src/EscalaDoLouvor.Api/           Controllers finos, ProblemDetails,
             middleware global de exceções, Swagger e CORS
  tests/     xUnit v3: unitários do domínio (inclui os 20 testes de
             domínio originais portados) e integração HTTP + PostgreSQL
             (inclui os 7 testes de API originais portados)
frontend/
  src/
    app/       page.tsx: abas Início, Escalas, Minha escala, Hinos,
               Equipe e Ajuda; toast com Desfazer, diálogo de WhatsApp, tour
    components/ Componentes React pequenos: Dashboard, GuidedGenerate,
               CalendarView, SundayDetail, MySchedule, AssistantPanel,
               Repertorio, Equipe, Tour
    lib/       Cliente da API (api.ts), tipos do contrato (types.ts) e
               formatação (format.ts)
```

Separação de responsabilidades: os controllers não contêm regra de
negócio; os casos de uso orquestram; o domínio decide. A interface só
apresenta e coleta entradas — nenhuma regra de escala mora em componente
nem em controller. Erros de negócio usam o Result Pattern e viram
ProblemDetails (RFC 7807) numa única estratégia: Validation → 400,
NotFound → 404, Conflict → 409, Unauthorized → 401, Forbidden → 403,
Failure → 500, sempre com a mensagem em português em `detail`/`message`
e o código estável em `code`. Exceções inesperadas viram um 500 genérico
sem stack trace (o detalhe fica só no log do servidor).

Bibliotecas do backend, cada uma com um motivo concreto: **EF Core +
Npgsql** (persistência relacional com migrations), **EFCore.NamingConventions**
(snake_case no PostgreSQL), **FluentValidation** (validação de entrada
com as mensagens originais), **ClosedXML** (gerar o .xlsx),
**Swashbuckle** (Swagger), **xUnit v3 + Microsoft Testing Platform**
(testes) e **Testcontainers** (PostgreSQL descartável nos testes de
integração). Sem MediatR: os casos de uso são classes simples chamadas
pelos controllers.

## API

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/state` | Estado completo: hinos, músicos, escalas, indisponíveis, respostas |
| POST | `/api/generate` | Gera escalas. Corpo: `{ mode: "quarter" \| "month" \| "date", date?, year?, month?, leaderWords }` |
| PATCH | `/api/plans/:date` | Ajusta um domingo: `hymnIds`, `assignments`, `leaderWords`, `status` (`draft`/`confirmed`) |
| POST | `/api/responses` | Registra "Posso"/"Não posso" (`{ date, musicianId, instrument, status }`) e devolve o substituto sugerido |
| POST | `/api/substitute` | Aplica a troca de substituto (`{ date, instrument, musicianId }`) |
| POST | `/api/assistant` | Assistente: `{ kind: "problems" }`, `{ kind: "explain", date }`, `{ kind: "ask", question }`, `{ kind: "whatsapp", date }` |
| POST | `/api/hymns` | Cadastra um hino |
| PUT | `/api/hymns/:id` | Edita um hino (título, tons, letra, palavras-chave) |
| DELETE | `/api/hymns/:id` | Remove um hino (bloqueia se já estiver em escala) |
| POST | `/api/musicians` | Cadastra músico/cantor |
| PUT | `/api/musicians/:id` | Edita nome e funções |
| DELETE | `/api/musicians/:id` | Remove da equipe e das escalas |
| PUT | `/api/unavailable` | Define as datas indisponíveis de uma pessoa |
| GET/POST | `/api/export` | Baixa o `.xlsx` (POST aceita `{ dates: [...] }`; sem datas, exporta tudo) |

Erros retornam ProblemDetails (RFC 7807) com `detail`/`message` em
português, `status` e `code` estável — por exemplo, excluir um hino já
usado em alguma escala retorna **409 Conflict**. A porta da API é a
**5080** e o CORS libera a origem do frontend (`http://localhost:3000`).

## Regras de negócio

1. Cada domingo tem exatamente **2 hinos**.
2. A geração pode ser por **trimestre** (13 domingos), por **mês**
   (apenas os domingos restantes — nunca cria escala para domingo
   passado) ou por **data específica** (ajustada para o domingo da
   semana).
3. A **palavra do líder** é comparada com as palavras-chave (e a letra)
   de cada hino; o hino que casa sobe na escolha, sem dominar o período:
   o uso dos hinos fica equilibrado.
4. O **rodízio** da equipe alterna quem tem substituto, nunca escala a
   mesma pessoa em duas funções no mesmo domingo e respeita as
   indisponibilidades.
5. **Domingos confirmados são preservados** ao remontar um período; só
   os rascunhos são refeitos.
6. **Respostas dos voluntários:** "Não posso" não troca ninguém sozinho —
   o assistente sugere o substituto (mesma função, livre no dia, menos
   escalado no período) e a troca só acontece com um toque de confirmação.
7. **Problemas detectados** pelo assistente sempre explicam o que é e,
   quando dá, oferecem o conserto em um toque; nada é alterado sem a
   pessoa confirmar.

Exemplo garantido por teste: com a palavra **"Poder"**, domingo
20/12/2026 traz **Na unção de Deus + Vem cantar louvores**.

## Dados e persistência

A persistência é **PostgreSQL** via EF Core, com uma tabela por agregado
(`hymns`, `musicians`, `sunday_plans`, `sunday_plan_assignments`,
`musician_unavailabilities`, `volunteer_responses`), FKs com cascatas
equivalentes ao comportamento original, índices nas consultas reais
(ex.: resposta única por data+músico+função) e transações na geração de
período. O seed idempotente insere os dados reais na primeira subida:
3 hinos (Ele é exaltado em **G**, Na unção de Deus em **F**, Vem cantar
louvores com tom a definir), palavras-chave carregadas e os 12 músicos e
cantores.

Os contadores de uso (`timesUsed`, `timesScheduled` e últimas datas) são
**derivados das escalas** no momento da leitura, nunca gravados — assim
não divergem da escala real. Confirmar um domingo grava um **snapshot**
do conteúdo confirmado (hinos, equipe, palavra do líder e instante) e
protege o domingo de regeneração; o snapshot é registro interno e não
altera nenhuma resposta da API.

## Exportação em Excel

O botão **Exportar Excel** baixa `escala-hinos-de-domingo.xlsx` com três
abas: **Escala** (domingos, status, palavra do líder, hinos com tom e
quem toca cada função), **Repertório** (hinos, tons, palavras-chave,
vezes cantado) e **Equipe** (nomes, funções, vezes escalado).

## Como as diretrizes foram aplicadas

- **Clean Code / KISS:** soluções simples, nomes que expressam intenção,
  métodos pequenos, retornos antecipados.
- **Separação de responsabilidades:** domínio puro e testável (escala +
  assistente); serviço orquestra; handlers finos; componentes só
  apresentam.
- **TypeScript:** tipagem explícita em props, retornos e estruturas;
  nenhum `any`; sem asserções para contornar o compilador.
- **React:** componentes pequenos, Hooks corretos, estado perto de onde
  é usado, estados de carregamento/erro/vazio, HTML semântico e layout
  responsivo.
- **Testes:** os 27 testes originais foram portados para xUnit
  (20 de domínio + 7 de API) e a suíte cresceu com invariantes do
  domínio, Result Pattern, validadores, CRUD, conflitos e
  ProblemDetails; a integração roda contra HTTP e PostgreSQL reais.
- **Segurança:** validação de entrada na API, erros estruturados sem
  stack trace, logs sem dados sensíveis.
- **Dependências mínimas e justificadas:** no frontend, Next.js/React,
  `lucide-react` (ícones do design system) e
  `@fontsource-variable/inter` (fonte Inter local, sem depender de rede
  no build); no backend, as bibliotecas listadas na Arquitetura, cada
  uma resolvendo um problema concreto (persistência, validação, Excel,
  Swagger, testes).

## Limitações conhecidas

- Sem autenticação: pensado para uso local/estudo. Para publicar,
  adicione login (o `ErrorType` já prevê 401/403) e restrinja o CORS e
  o Swagger, que hoje ficam abertos para facilitar o estudo local.
- IDs são gerados pelo banco (identidade) e não são reutilizados após
  exclusão — diferente do `max + 1` da versão JSON, e mais seguro.
- `unavailable` só inclui no JSON quem tem pelo menos uma data
  indisponível (a versão JSON gravava a chave com lista vazia); a
  interface trata a ausência como lista vazia.
- Com apenas 3 hinos, um trimestre tem 26 espaços, então alguma
  repetição é inevitável — o algoritmo equilibra o uso (diferença máxima
  de 2) e a variedade melhora ao cadastrar mais hinos.
- O tom de "Vem cantar louvores" começa "a definir"; cadastre-o na aba
  Hinos quando a equipe fechar.
- O assistente responde por regras do domínio (sem modelo de linguagem
  externo): cobre explicações, problemas, sobrecarga, sugestões por
  palavra e resumo de WhatsApp.
