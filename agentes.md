# AGENTS.md — Diretrizes de Engenharia Frontend (React + Next.js)

Este documento define os padrões e melhores práticas de mercado que todo agente (e desenvolvedor) deve seguir ao criar, refatorar ou manter o frontend em **Next.js (App Router) + React + TypeScript**.

---

## 1. Arquitetura Baseada em Telas (`src/screens/`)

Organize as telas e seus arquivos por **domínio/tela** dentro de `src/screens/`.

```text
frontend/src/
├── app/                     # Camada fina de roteamento (Next.js App Router)
│   ├── layout.tsx           # Layout raiz, fontes e providers globais
│   ├── page.tsx             # Apenas compõe/renderiza a tela correspondente
│   ├── loading.tsx          # Skeleton/carregamento da rota
│   ├── error.tsx            # Error boundary da rota ("use client")
│   ├── not-found.tsx        # Página 404
│   └── (rotas)/.../page.tsx # Cada rota importa a tela de src/screens/<tela>
├── screens/                 # Telas da aplicação e arquivos co-localizados
│   └── <nome-da-tela>/
│       ├── <Nome>Screen.tsx # Componente principal da tela
│       ├── components/      # Componentes exclusivos desta tela
│       ├── hooks/           # Hooks customizados da tela
│       ├── services/        # Chamadas de API e adaptadores de dados
│       ├── schemas/         # Validação de formulários e contratos
│       ├── types/           # Tipos TypeScript específicos da tela
│       └── index.ts         # API pública da tela (barrel controlado)
├── shared/                  # Código genuinamente reutilizado por 2+ telas
│   ├── components/          # UI primitiva / Design System (Button, Modal, Input)
│   ├── hooks/               # Hooks genéricos (ex.: useDebounce)
│   ├── lib/                 # Cliente HTTP base, formatadores, utilitários puros
│   └── types/               # Tipos globais compartilhados
└── styles/                  # Tokens CSS e estilos globais (ou app/globals.css)
```

### Regras de Fronteira (Boundaries)
- **`src/app/` é fino**: arquivos `page.tsx` não devem conter regra de negócio nem JSX extenso; eles apenas resolvem parâmetros/dados da rota e renderizam uma tela de `src/screens/`.
- **Isolamento entre telas**: uma tela **não** deve importar arquivos internos de outra tela. Se algo precisa ser compartilhado entre telas, mova para `src/shared/` ou exponha explicitamente via `index.ts`.
- **Regra dos 3 (YAGNI)**: só extraia um componente para `src/shared/` quando ele for realmente reutilizado em pelo menos 2 telas.

---

## 2. Next.js App Router & Server/Client Components

- **Server Components por padrão**: mantenha componentes como Server Components sempre que possível (menos JS enviado ao cliente, melhor LCP/TTI).
- **`"use client"` apenas nas folhas**: mova a diretiva `"use client"` para o menor componente interativo possível (botões, formulários, filtros, modais), mantendo o wrapper/layout no servidor.
- **Evite waterfalls**: busque dados independentes em paralelo com `Promise.all` ou segmente com `<Suspense fallback={<Skeleton />}>`.
- **Assets e Fontes**: use `next/image` para imagens (com `width`/`height` ou `fill` e `alt` descritivo) e `next/font` (ou fontes locais) para evitar layout shift (CLS).
- **Metadados e SEO**: defina `metadata` ou `generateMetadata` nas rotas relevantes.

---

## 3. Boas Práticas de React

- **Componentes pequenos e coesos**: um componente deve ter uma única responsabilidade clara. Se passar de ~150–200 linhas ou acumular múltiplos estados não relacionados, quebre em subcomponentes ou extraia um hook.
- **Derive estado durante o render**: **não** use `useEffect` para sincronizar estado derivado de props ou de outro estado. Calcule diretamente no corpo do componente (ou `useMemo` apenas se o cálculo for comprovadamente custoso).
- **Use `useEffect` apenas para sincronização externa**: subscriptions, timers, APIs do navegador (`window`, `localStorage`, microfone) ou bibliotecas imperativas — sempre com função de cleanup.
- **Composição sobre props booleanas**: prefira `children` e slots explícitos em vez de dezenas de flags booleanas (`isCompact`, `showHeader`, `hasFooter`).
- **Estados de UI obrigatórios**: toda tela ou seção assíncrona deve tratar explicitamente os 4 estados:
  1. **Loading** (skeleton ou indicador acessível)
  2. **Empty** (mensagem clara + ação principal quando aplicável)
  3. **Error** (mensagem amigável em português + botão "Tentar novamente")
  4. **Success** (conteúdo principal)
- **Estabilidade de chaves**: nunca use o índice do array como `key` em listas que podem ser reordenadas, filtradas ou alteradas.

---

## 4. TypeScript Estrito

- **Zero `any`**: use `unknown` + type guards ou validação de schema quando o tipo de entrada não for garantido.
- **Sem type assertions perigosas**: evite `as Tipo` para silenciar o compilador; corrija a modelagem do tipo.
- **Tipos explícitos em contratos**: tipar explicitamente props de componentes, retornos de serviços de API e payloads de requisição.
- **Discriminated Unions** para estados complexos (ex.: `{ status: "idle" } | { status: "loading" } | { status: "error"; message: string } | { status: "success"; data: T }`) em vez de múltiplos booleanos conflitantes.

---

## 5. UI, Design System e Acessibilidade (a11y)

- **HTML semântico primeiro**: use `<main>`, `<nav>`, `<header>`, `<section>`, `<button>`, `<a href>`, `<label htmlFor>` em vez de `<div>` clicável.
- **Navegação por teclado**: todos os elementos interativos devem ser alcançáveis via `Tab`, acionáveis via `Enter`/`Space` e ter estado `:focus-visible` claro.
- **Contraste e toque**: contraste mínimo WCAG AA (`≥ 4.5:1` para texto normal, `≥ 3:1` para texto grande/componentes) e alvos de toque `≥ 44x44px`.
- **Acessibilidade em formulários**: todo input deve ter `<label>` associado, mensagens de erro vinculadas (`aria-describedby` / `aria-invalid`) e feedback claro.
- **Tokens centralizados**: cores, espaçamentos, raios e tipografia devem vir de tokens CSS — evite valores mágicos espalhados.

---

## 6. Consumo de API, Erros e Segurança

- **Camada de serviço dedicada**: componentes nunca chamam `fetch` diretamente com URLs hardcoded; use `services/` + cliente HTTP centralizado em `shared/lib/`.
- **Tratamento de erro padronizado**: interprete respostas de erro estruturadas (ex.: RFC 7807 `ProblemDetails`) e exiba mensagens claras ao usuário sem expor stack traces ou detalhes internos.
- **Segurança**:
  - Nunca use `dangerouslySetInnerHTML` sem sanitização rigorosa.
  - Nunca exponha segredos em variáveis `NEXT_PUBLIC_*`.
  - Valide entradas do usuário no cliente para UX, sabendo que a validação real de segurança mora no backend.

---

## 7. Performance & Clean Code

- **KISS, DRY e YAGNI**: prefira código simples, legível e direto; evite abstrações prematuras.
- **Early returns**: reduza aninhamento tratando casos de borda/erro no início das funções e componentes.
- **Sem otimização prematura**: não envolva tudo em `useMemo`/`useCallback`/`React.memo` sem necessidade real; priorize boa estrutura de estado (estado próximo de onde é usado).
- **Bundle enxuto**: use `next/dynamic` para componentes pesados usados sob demanda (ex.: gráficos, editores ricos, modais complexos) e evite dependências desnecessárias.

---

## 8. Testes e Validação Antes de Entregar

Antes de considerar qualquer tarefa concluída, o agente deve:
1. Rodar `npm run typecheck` (0 erros).
2. Rodar `npm run lint` (0 erros e 0 warnings novos).
3. Rodar `npm run build` quando houver mudanças estruturais, de rotas ou de configuração.
4. Garantir testes para regras críticas, hooks complexos e fluxos principais quando houver suíte configurada.

---

## 9. Checklist Rápido do Agente

- [ ] A tela foi criada/mantida em `src/screens/<tela>/` e apenas conectada em `src/app/`?
- [ ] Não há importações cruzadas internas entre telas diferentes?
- [ ] `"use client"` está restrito apenas aos componentes que realmente precisam de interatividade?
- [ ] Nenhum `any` ou `as` inseguro foi introduzido?
- [ ] Estados de `loading`, `empty` e `error` estão tratados?
- [ ] HTML semântico, labels, foco visível e responsividade (mobile + desktop) foram respeitados?
- [ ] `typecheck` e `lint` passaram sem erros?

---

## 10. Diretrizes do Backend (.NET / C#)

- **Idioma padrão (Português-BR)**: todo o código de domínio, entidades, propriedades, métodos, casos de uso, DTOs, mensagens e comentários do backend devem ser escritos em **português do Brasil**.
- **Exceção para padrões de projeto e termos técnicos consagrados**: mantenha em inglês apenas nomes de padrões de arquitetura/projeto e convenções do framework, como `Result` / `ResultPattern`, `CircuitBreaker`, `Controller`, `Repository`, `Middleware`, `Service`, `UseCase`, `Dto`, `Handler`, `Validator`.
- **Organização por contexto compartilhado**: separe o `Domain` e espelhe os mesmos contextos nas demais camadas (`Application/UseCases`, `Infrastructure/Persistence/Configurations`, `Api/Controllers`):
  - `Compartilhado/` (`Result`, `Error`, `Instrument`, `SeedData`)
  - `Repertorio/`
  - `Equipe/`
  - `Escalas/`
  - `Voluntarios/`
  - `Assistente/`

