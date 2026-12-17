"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  CalendarDays,
  CircleHelp,
  Copy,
  FileSpreadsheet,
  Home,
  ListMusic,
  Type,
  UserRound,
  Users,
} from "lucide-react";
import {
  applySubstitute,
  assistantWhatsApp,
  createHymn,
  createMusician,
  downloadExcel,
  fetchState,
  generatePlans,
  removeHymn,
  removeMusician,
  saveHymn,
  setResponse,
  setUnavailable,
  updatePlan,
  type AppState,
  type GeneratePayload,
} from "@/lib/api";
import { formatDate, hymnTitle } from "@/lib/format";
import { AssistantPanel } from "@/components/AssistantPanel";
import { CalendarView } from "@/components/CalendarView";
import { Dashboard } from "@/components/Dashboard";
import { Equipe } from "@/components/Equipe";
import { GuidedGenerate } from "@/components/GuidedGenerate";
import { MySchedule } from "@/components/MySchedule";
import { Repertorio } from "@/components/Repertorio";
import { SundayDetail } from "@/components/SundayDetail";
import { Tour } from "@/components/Tour";
import type { Problem } from "@/domain/assistant";
import type {
  Hymn,
  Instrument,
  Musician,
  ResponseStatus,
} from "@/domain/types";

type Tab = "inicio" | "escalas" | "minha" | "hinos" | "equipe" | "ajuda";
type ViewMode = "calendar" | "list";

const TABS: { value: Tab; label: string; icon: typeof Home }[] = [
  { value: "inicio", label: "Início", icon: Home },
  { value: "escalas", label: "Escalas", icon: CalendarDays },
  { value: "minha", label: "Minha escala", icon: UserRound },
  { value: "hinos", label: "Hinos", icon: ListMusic },
  { value: "equipe", label: "Equipe", icon: Users },
  { value: "ajuda", label: "Ajuda", icon: CircleHelp },
];

interface ToastState {
  message: string;
  undo?: () => Promise<void>;
}

export default function HomePage() {
  const [state, setState] = useState<AppState | null>(null);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>("");
  const [tab, setTab] = useState<Tab>("inicio");
  const [viewMode, setViewMode] = useState<ViewMode>("calendar");
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const [showGuided, setShowGuided] = useState(false);
  const [showTour, setShowTour] = useState(false);
  const [largeText, setLargeText] = useState(false);
  const [whatsAppText, setWhatsAppText] = useState<string | null>(null);
  const [whatsCopied, setWhatsCopied] = useState(false);
  const [toast, setToast] = useState<ToastState | null>(null);
  const toastTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const reload = useCallback(async (): Promise<void> => {
    const next = await fetchState();
    setState(next);
    setSelectedDate((current) => {
      if (current !== null && next.plans.some((plan) => plan.date === current)) {
        return current;
      }
      const sorted = [...next.plans].sort((a, b) => a.date.localeCompare(b.date));
      return sorted[0]?.date ?? null;
    });
  }, []);

  useEffect(() => {
    let cancelled = false;
    fetchState()
      .then((next) => {
        if (cancelled) return;
        setState(next);
        const sorted = [...next.plans].sort((a, b) => a.date.localeCompare(b.date));
        setSelectedDate(sorted[0]?.date ?? null);
      })
      .catch((cause: unknown) => {
        if (!cancelled) {
          setError(
            cause instanceof Error
              ? cause.message
              : "Não foi possível carregar os dados.",
          );
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    if (window.localStorage.getItem("hinos-tour-done") !== "1") {
      setShowTour(true);
    }
    setLargeText(window.localStorage.getItem("hinos-large-text") === "1");
    return () => {
      cancelled = true;
    };
  }, []);

  const showToast = useCallback((next: ToastState): void => {
    setToast(next);
    if (toastTimer.current !== null) clearTimeout(toastTimer.current);
    toastTimer.current = setTimeout(() => setToast(null), 8000);
  }, []);

  const run = useCallback(
    async (action: () => Promise<void>): Promise<void> => {
      setBusy(true);
      setError("");
      try {
        await action();
      } catch (cause: unknown) {
        setError(
          cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
        );
      } finally {
        setBusy(false);
      }
    },
    [],
  );

  const handleGenerate = useCallback(
    async (payload: GeneratePayload): Promise<void> => {
      await run(async () => {
        const { plans } = await generatePlans(payload);
        await reload();
        if (plans[0] !== undefined) setSelectedDate(plans[0].date);
        setShowGuided(false);
        setTab("escalas");
        showToast({ message: "Escala montada. Confira os domingos e confirme quando estiver certo." });
      });
    },
    [reload, run, showToast],
  );

  const handleUpdatePlan = useCallback(
    async (date: string, patch: Record<string, unknown>): Promise<void> => {
      await run(async () => {
        await updatePlan(date, patch);
        await reload();
      });
    },
    [reload, run],
  );

  const handleConfirmPlan = useCallback(
    async (date: string): Promise<void> => {
      await run(async () => {
        await updatePlan(date, { status: "confirmed" });
        await reload();
        showToast({
          message: `Domingo ${formatDate(date)} confirmado.`,
          undo: async () => {
            await updatePlan(date, { status: "draft" });
            await reload();
          },
        });
      });
    },
    [reload, run, showToast],
  );

  const handleWhatsApp = useCallback(
    async (date: string): Promise<void> => {
      await run(async () => {
        const { text } = await assistantWhatsApp(date);
        setWhatsAppText(text);
        setWhatsCopied(false);
      });
    },
    [run],
  );

  const handleRespond = useCallback(
    async (
      date: string,
      musicianId: number,
      instrument: Instrument,
      status: ResponseStatus,
    ): Promise<Musician | null> => {
      let suggestion: Musician | null = null;
      await run(async () => {
        const result = await setResponse({ date, musicianId, instrument, status });
        suggestion = result.suggestion;
        await reload();
      });
      return suggestion;
    },
    [reload, run],
  );

  const handleApplySubstitute = useCallback(
    async (date: string, instrument: Instrument, musicianId: number): Promise<void> => {
      await run(async () => {
        await applySubstitute({ date, instrument, musicianId });
        await reload();
        showToast({ message: "Troca feita. A escala foi atualizada." });
      });
    },
    [reload, run, showToast],
  );

  const handleFixProblem = useCallback(
    async (problem: Problem): Promise<void> => {
      const fix = problem.fix;
      if (fix === null) return;
      if (fix.kind === "confirm-plan") {
        await handleConfirmPlan(fix.date);
        return;
      }
      if (fix.instrument !== undefined && fix.musicianId !== undefined) {
        await handleApplySubstitute(fix.date, fix.instrument, fix.musicianId);
      }
    },
    [handleApplySubstitute, handleConfirmPlan],
  );

  const toggleLargeText = useCallback((): void => {
    setLargeText((current) => {
      const next = !current;
      window.localStorage.setItem("hinos-large-text", next ? "1" : "0");
      return next;
    });
  }, []);

  const closeTour = useCallback((): void => {
    window.localStorage.setItem("hinos-tour-done", "1");
    setShowTour(false);
  }, []);

  const selectedPlan = useMemo(
    () => state?.plans.find((plan) => plan.date === selectedDate) ?? null,
    [state, selectedDate],
  );

  const confirmedCount = state?.plans.filter(
    (plan) => plan.status === "confirmed",
  ).length;

  return (
    <main className={largeText ? "page large-text" : "page"}>
      <header className="app-header">
        <div>
          <h1>Hinos de Domingo da Igreja</h1>
          <p>Escalas de domingo com rodízio de hinos, músicos e cantores.</p>
        </div>
        <div className="actions" style={{ marginTop: 0 }}>
          {state !== null && (
            <p className="header-status" aria-live="polite">
              {state.plans.length} domingo(s) · {confirmedCount ?? 0} confirmado(s)
            </p>
          )}
          <button type="button" onClick={toggleLargeText} aria-pressed={largeText}>
            <Type size={18} aria-hidden /> {largeText ? "Letras normais" : "Letras maiores"}
          </button>
        </div>
      </header>

      <nav className="tabs" aria-label="Seções do aplicativo">
        {TABS.map(({ value, label, icon: Icon }) => (
          <button
            key={value}
            type="button"
            className={tab === value ? "tab active" : "tab"}
            aria-current={tab === value ? "page" : undefined}
            onClick={() => setTab(value)}
          >
            <Icon size={18} aria-hidden /> {label}
          </button>
        ))}
      </nav>

      {error !== "" && (
        <p className="error" role="alert">
          {error}
        </p>
      )}

      {loading ? (
        <p className="card" aria-live="polite">
          Carregando…
        </p>
      ) : state === null ? (
        <p className="card">Não foi possível carregar os dados.</p>
      ) : tab === "inicio" ? (
        <>
          <Dashboard
            plans={state.plans}
            hymns={state.hymns}
            musicians={state.musicians}
            busy={busy}
            onOpenSchedules={() => setTab("escalas")}
            onOpenGuided={() => {
              setTab("escalas");
              setShowGuided(true);
            }}
            onSelectPlan={(date) => {
              setSelectedDate(date);
              setTab("escalas");
            }}
            onConfirmPlan={handleConfirmPlan}
            onWhatsApp={handleWhatsApp}
            onFixProblem={handleFixProblem}
          />
          <AssistantPanel busy={busy} />
        </>
      ) : tab === "escalas" ? (
        <>
          {showGuided ? (
            <GuidedGenerate busy={busy} onGenerate={handleGenerate} />
          ) : (
            <section className="card toolbar" aria-label="Montar e exportar">
              <button type="button" className="primary" onClick={() => setShowGuided(true)}>
                Montar ou ajustar a escala
              </button>
              <div className="view-toggle" role="group" aria-label="Modo de visualização">
                <button
                  type="button"
                  className={viewMode === "calendar" ? "toggle active" : "toggle"}
                  onClick={() => setViewMode("calendar")}
                >
                  Calendário
                </button>
                <button
                  type="button"
                  className={viewMode === "list" ? "toggle active" : "toggle"}
                  onClick={() => setViewMode("list")}
                >
                  Lista
                </button>
              </div>
              <button
                type="button"
                disabled={busy || state.plans.length === 0}
                onClick={() =>
                  void run(async () => {
                    await downloadExcel(state.plans.map((plan) => plan.date));
                  })
                }
              >
                <FileSpreadsheet size={18} aria-hidden /> Exportar Excel
              </button>
            </section>
          )}

          {state.plans.length === 0 ? (
            <p className="card empty">
              Nenhuma escala montada ainda. Use “Montar ou ajustar a escala”.
            </p>
          ) : viewMode === "calendar" ? (
            <CalendarView
              plans={state.plans}
              hymns={state.hymns}
              selectedDate={selectedDate}
              onSelect={setSelectedDate}
            />
          ) : (
            <section className="card" aria-labelledby="lista-titulo">
              <h2 id="lista-titulo">Domingos montados</h2>
              <ul className="plan-list">
                {state.plans.map((plan) => (
                  <li key={plan.date}>
                    <button
                      type="button"
                      className={selectedDate === plan.date ? "plan-row selected" : "plan-row"}
                      onClick={() => setSelectedDate(plan.date)}
                    >
                      <span>
                        <strong>{formatDate(plan.date)}</strong> ·{" "}
                        {plan.status === "confirmed" ? "Confirmada" : "Rascunho"}
                      </span>
                      <span className="plan-hymns">
                        {plan.hymnIds
                          .map((id) => hymnTitle(state.hymns, id))
                          .join(" + ")}
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            </section>
          )}

          {selectedPlan !== null && (
            <SundayDetail
              key={`${selectedPlan.date}-${selectedPlan.hymnIds.join("-")}-${selectedPlan.status}`}
              plan={selectedPlan}
              hymns={state.hymns}
              musicians={state.musicians}
              busy={busy}
              onUpdate={handleUpdatePlan}
              onWhatsApp={handleWhatsApp}
            />
          )}
        </>
      ) : tab === "minha" ? (
        <MySchedule
          plans={state.plans}
          hymns={state.hymns}
          musicians={state.musicians}
          responses={state.responses}
          busy={busy}
          onRespond={handleRespond}
          onApplySubstitute={handleApplySubstitute}
        />
      ) : tab === "hinos" ? (
        <Repertorio
          hymns={state.hymns}
          busy={busy}
          onSave={async (hymn: Hymn) => {
            await run(async () => {
              await saveHymn(hymn);
              await reload();
            });
          }}
          onCreate={async (payload) => {
            await run(async () => {
              await createHymn(payload);
              await reload();
            });
          }}
          onRemove={async (id: number) => {
            await run(async () => {
              await removeHymn(id);
              await reload();
            });
          }}
        />
      ) : tab === "equipe" ? (
        <Equipe
          musicians={state.musicians}
          unavailable={state.unavailable}
          busy={busy}
          onCreate={async (payload: Pick<Musician, "name" | "instruments">) => {
            await run(async () => {
              await createMusician(payload);
              await reload();
            });
          }}
          onRemove={async (id: number) => {
            await run(async () => {
              await removeMusician(id);
              await reload();
            });
          }}
          onSetUnavailable={async (musicianId: number, dates: string[]) => {
            await run(async () => {
              await setUnavailable(musicianId, dates);
              await reload();
            });
          }}
        />
      ) : (
        <section className="card" aria-labelledby="ajuda-titulo">
          <h2 id="ajuda-titulo">Ajuda</h2>
          <div className="actions">
            <button type="button" onClick={() => setShowTour(true)}>
              Rever o tour de primeiro uso
            </button>
            <button type="button" onClick={toggleLargeText} aria-pressed={largeText}>
              <Type size={18} aria-hidden /> {largeText ? "Voltar às letras normais" : "Deixar as letras maiores"}
            </button>
          </div>
          <div style={{ marginTop: "1rem" }}>
            <div className="faq-item">
              <strong>Como monto a escala do trimestre?</strong>
              <p>Na aba Escalas, toque em “Montar ou ajustar a escala” e siga os 3 passos. Domingos confirmados nunca são apagados ao remontar.</p>
            </div>
            <div className="faq-item">
              <strong>O que é rascunho e confirmado?</strong>
              <p>Rascunho é a escala montada, ainda sem avisar a equipe. Confirmado é quando está fechada e pronta para avisar no WhatsApp.</p>
            </div>
            <div className="faq-item">
              <strong>Não posso tocar neste domingo. E agora?</strong>
              <p>Na aba “Minha escala”, toque no seu nome e em “Não posso neste domingo”. O aplicativo sugere um substituto na hora.</p>
            </div>
            <div className="faq-item">
              <strong>Como mudo o tom de um hino?</strong>
              <p>Na aba Hinos, edite o tom da equipe ao lado do nome do hino e salve.</p>
            </div>
          </div>
        </section>
      )}

      {showTour && <Tour onClose={closeTour} />}

      {whatsAppText !== null && (
        <div className="overlay" role="dialog" aria-modal="true" aria-labelledby="whats-titulo">
          <div className="dialog">
            <h2 id="whats-titulo">Mensagem para a equipe</h2>
            <p className="muted">Confira o texto, copie e cole no grupo do WhatsApp.</p>
            <textarea readOnly value={whatsAppText} aria-label="Texto da mensagem" />
            <div className="actions">
              <button
                type="button"
                className="primary"
                onClick={() =>
                  void navigator.clipboard.writeText(whatsAppText).then(() => {
                    setWhatsCopied(true);
                  })
                }
              >
                <Copy size={18} aria-hidden /> {whatsCopied ? "Copiado!" : "Copiar mensagem"}
              </button>
              <a
                href={`https://wa.me/?text=${encodeURIComponent(whatsAppText)}`}
                target="_blank"
                rel="noreferrer"
              >
                <button type="button">Abrir no WhatsApp</button>
              </a>
              <button type="button" onClick={() => setWhatsAppText(null)}>
                Fechar
              </button>
            </div>
          </div>
        </div>
      )}

      {toast !== null && (
        <div className="toast" role="status">
          <span>{toast.message}</span>
          {toast.undo !== undefined && (
            <button
              type="button"
              onClick={() =>
                void run(async () => {
                  await toast.undo?.();
                  setToast(null);
                })
              }
            >
              Desfazer
            </button>
          )}
          <button type="button" onClick={() => setToast(null)}>
            Fechar
          </button>
        </div>
      )}
    </main>
  );
}
