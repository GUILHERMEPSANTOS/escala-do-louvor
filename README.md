# Hinos de Domingo da Igreja — Node.js + Next.js + React

Aplicativo para montar as escalas de hinos dos domingos da igreja: escolhe
2 hinos por domingo variando o repertório, casa os hinos com a palavra do
líder, monta a equipe em rodízio sem repetir pessoa quando há alternativa
e exporta a escala em Excel.

Este projeto é a versão em código aberto (para estudar, rodar e evoluir)
do aplicativo usado pela equipe, atualizado para a versão atual do app
(painel de trabalho, montagem guiada, modo voluntário, assistente e design
system profissional). Stack: **Node.js**, **Next.js (App Router)**,
**React** e **TypeScript**, seguindo as diretrizes de engenharia do
Guilherme (Clean Code, KISS, DRY, SOLID/YAGNI quando agregam valor,
separação de responsabilidades, tipagem explícita sem `any`, componentes
pequenos, testes nas regras de negócio e sem overengineering).

## Como rodar

Pré-requisito: Node.js 20 ou mais recente.

```bash
npm install     # instala as dependências
npm run dev     # sobe o aplicativo em http://localhost:3000
```

Outros comandos:

```bash
npm test          # testes unitários do domínio + integração da API
npm run typecheck # checagem de tipos (tsc --noEmit)
npm run lint      # ESLint
npm run build     # build de produção
npm start         # roda o build de produção
```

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
contraste ≥4.5:1. Os tokens ficam em `src/app/globals.css`.

## Arquitetura

```
src/
  domain/    Regras de negócio puras, sem framework:
             - types.ts    tipos do domínio (Hymn, Musician, SundayPlan,
                           VolunteerResponse)
             - schedule.ts geração de escalas (trimestre, mês, data),
                           palavra do líder, rodízio, preservação de
                           domingos confirmados
             - assistant.ts explicações, detecção de problemas,
                           sugestão de substituto, perguntas e resumo
                           para WhatsApp
             - excel.ts    linhas das abas Escala, Repertório e Equipe
             - seed.ts     dados reais (3 hinos com tons G/F e
                           palavras-chave, 12 músicos/cantores)
  server/    Camada de aplicação (só roda no servidor):
             - service.ts  casos de uso; delega as regras ao domínio
             - store.ts    persistência em arquivo JSON (com migração
                           simples de estados antigos)
             - validation.ts validação de entrada e erros estruturados
             - http.ts     leitura de JSON e respostas de erro
  app/
    api/     Route Handlers do Next.js (runtime Node): handlers finos
             que traduzem HTTP para a camada de serviço
    page.tsx Abas Início, Escalas, Minha escala, Hinos, Equipe e Ajuda;
             toast com Desfazer, diálogo de WhatsApp, tour
  components/ Componentes React pequenos: Dashboard, GuidedGenerate,
             CalendarView, SundayDetail, MySchedule, AssistantPanel,
             Repertorio, Equipe, Tour
  lib/       Cliente da API (api.ts) e formatação (format.ts)
tests/
  domain/    Testes unitários das regras de escala e do assistente
  api/       Testes de integração dos Route Handlers
```

Separação de responsabilidades: os Route Handlers não contêm regra de
negócio; o serviço orquestra; o domínio decide. A interface só apresenta
e coleta entradas — nenhuma regra de escala mora em componente.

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

Erros retornam JSON estruturado: `{ "error": { "message": "...", "status": 400 } }`.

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

A persistência é um **arquivo JSON** em `data/state.json`, criado na
primeira execução a partir dos dados de `src/domain/seed.ts`: 3 hinos
(Ele é exaltado em **G**, Na unção de Deus em **F**, Vem cantar louvores
com tom a definir), palavras-chave carregadas e os 12 músicos e cantores.
O `data/state.json` é dado de runtime e fica fora do Git (`.gitignore`);
o seed no código é a fonte dos dados iniciais. É uma escolha simples e
transparente para estudo local; para produção, troque `src/server/store.ts`
por um banco de dados (SQLite, Postgres) sem tocar no domínio. A variável
`HINOS_DATA_FILE` muda o caminho do arquivo (usada nos testes).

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
- **Testes:** unitários cobrem as regras de escala e do assistente
  (substituto, problemas, explicações); integração cobre geração,
  preservação de confirmados, respostas/assistente, erros de validação
  e o `.xlsx`.
- **Segurança:** validação de entrada na API, erros estruturados sem
  stack trace, logs sem dados sensíveis.
- **Dependências mínimas e justificadas:** Next.js/React (a stack
  pedida), `xlsx` (gerar o arquivo Excel), `lucide-react` (ícones do
  design system) e `@fontsource-variable/inter` (fonte Inter local, sem
  depender de rede no build); o resto é ferramenta de desenvolvimento
  (TypeScript, Vitest, ESLint).

## Limitações conhecidas

- Sem autenticação: pensado para uso local/estudo. Para publicar,
  adicione login e troque a persistência JSON por um banco de dados.
- Com apenas 3 hinos, um trimestre tem 26 espaços, então alguma
  repetição é inevitável — o algoritmo equilibra o uso (diferença máxima
  de 2) e a variedade melhora ao cadastrar mais hinos.
- O tom de "Vem cantar louvores" começa "a definir"; cadastre-o na aba
  Hinos quando a equipe fechar.
- O assistente responde por regras do domínio (sem modelo de linguagem
  externo): cobre explicações, problemas, sobrecarga, sugestões por
  palavra e resumo de WhatsApp.
