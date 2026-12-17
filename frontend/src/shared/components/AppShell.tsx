"use client";

import { useCallback, useEffect, useState } from "react";
import {
  CalendarDays,
  CircleHelp,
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
  generatePlans,
  removeHymn,
  removeMusician,
  saveHymn,
  setResponse,
  setUnavailable,
  updatePlan,
} from "@/shared/lib/api";
import { formatDate } from "@/shared/lib/format";
import { useAppState } from "@/shared/hooks/useAppState";
import { useToast } from "@/shared/hooks/useToast";
import { ToastBanner } from "@/shared/components/ToastBanner";
import { WhatsAppDialog } from "@/shared/components/WhatsAppDialog";
import type {
  AppTab,
  GeneratePayload,
  Hymn,
  Instrument,
  Musician,
  Problem,
  ResponseStatus,
} from "@/shared/types/types";
import { DashboardScreen } from "@/screens/dashboard";
import { EscalasScreen } from "@/screens/escalas";
import { MinhaEscalaScreen } from "@/screens/minha-escala";
import { RepertorioScreen } from "@/screens/repertorio";
import { EquipeScreen } from "@/screens/equipe";
import { AjudaScreen, Tour } from "@/screens/ajuda";

const TABS: { value: AppTab; rotulo: string; icon: typeof Home }[] = [
  { value: "inicio", rotulo: "Início", icon: Home },
  { value: "escalas", rotulo: "Escalas", icon: CalendarDays },
  { value: "minha", rotulo: "Minha escala", icon: UserRound },
  { value: "hinos", rotulo: "Hinos", icon: ListMusic },
  { value: "equipe", rotulo: "Equipe", icon: Users },
  { value: "ajuda", rotulo: "Ajuda", icon: CircleHelp },
];

export function AppShell() {
  const {
    loadState,
    selectedDate,
    setSelectedDate,
    busy,
    actionError,
    reload,
    retry,
    run,
  } = useAppState();
  const { toast, showToast, dismissToast } = useToast();

  const [tab, setTab] = useState<AppTab>("inicio");
  const [showGuided, setShowGuided] = useState(false);
  const [showTour, setShowTour] = useState(false);
  const [largeText, setLargeText] = useState(false);
  const [whatsAppText, setWhatsAppText] = useState<string | null>(null);

  useEffect(() => {
    if (window.localStorage.getItem("hinos-tour-done") !== "1") {
      setShowTour(true);
    }
    setLargeText(window.localStorage.getItem("hinos-large-text") === "1");
  }, []);

  const handleGenerate = useCallback(
    async (payload: GeneratePayload): Promise<void> => {
      await run(async () => {
        const { escalas } = await generatePlans(payload);
        await reload();
        if (escalas[0] !== undefined) setSelectedDate(escalas[0].date);
        setShowGuided(false);
        setTab("escalas");
        showToast({
          message: "Escala montada. Confira os domingos e confirme quando estiver certo.",
        });
      });
    },
    [reload, run, setSelectedDate, showToast],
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
      });
    },
    [run],
  );

  const handleRespond = useCallback(
    async (
      date: string,
      musicoId: number,
      instrumento: Instrument,
      status: ResponseStatus,
    ): Promise<Musician | null> => {
      let sugestao: Musician | null = null;
      await run(async () => {
        const result = await setResponse({ date, musicoId, instrumento, status });
        sugestao = result.sugestao;
        await reload();
      });
      return sugestao;
    },
    [reload, run],
  );

  const handleApplySubstitute = useCallback(
    async (date: string, instrumento: Instrument, musicoId: number): Promise<void> => {
      await run(async () => {
        await applySubstitute({ date, instrumento, musicoId });
        await reload();
        showToast({ message: "Troca feita. A escala foi atualizada." });
      });
    },
    [reload, run, showToast],
  );

  const handleFixProblem = useCallback(
    async (problem: Problem): Promise<void> => {
      const correcao = problem.correcao;
      if (correcao === null) return;
      if (correcao.kind === "confirm-plan") {
        await handleConfirmPlan(correcao.date);
        return;
      }
      if (correcao.instrumento !== undefined && correcao.musicoId !== undefined) {
        await handleApplySubstitute(correcao.date, correcao.instrumento, correcao.musicoId);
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

  const state = loadState.status === "success" ? loadState.data : null;
  const confirmedCount = state?.escalas.filter((plan) => plan.status === "confirmed").length ?? 0;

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
              {state.escalas.length} domingo(s) · {confirmedCount} confirmado(s)
            </p>
          )}
          <button type="button" onClick={toggleLargeText} aria-pressed={largeText}>
            <Type size={18} aria-hidden /> {largeText ? "Letras normais" : "Letras maiores"}
          </button>
        </div>
      </header>

      <nav className="tabs" aria-label="Seções do aplicativo">
        {TABS.map(({ value, rotulo, icon: Icon }) => (
          <button
            key={value}
            type="button"
            className={tab === value ? "tab active" : "tab"}
            aria-current={tab === value ? "page" : undefined}
            onClick={() => setTab(value)}
          >
            <Icon size={18} aria-hidden /> {rotulo}
          </button>
        ))}
      </nav>

      {actionError !== "" && (
        <p className="error" role="alert">
          {actionError}
        </p>
      )}

      {loadState.status === "loading" ? (
        <p className="card" aria-live="polite">
          Carregando…
        </p>
      ) : loadState.status === "error" ? (
        <section className="card" role="alert">
          <p>{loadState.message}</p>
          <div className="actions">
            <button type="button" className="primary" onClick={() => void retry()}>
              Tentar novamente
            </button>
          </div>
        </section>
      ) : tab === "inicio" ? (
        <DashboardScreen
          escalas={loadState.data.escalas}
          hinos={loadState.data.hinos}
          musicos={loadState.data.musicos}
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
      ) : tab === "escalas" ? (
        <EscalasScreen
          escalas={loadState.data.escalas}
          hinos={loadState.data.hinos}
          musicos={loadState.data.musicos}
          selectedDate={selectedDate}
          showGuided={showGuided}
          busy={busy}
          onSelectDate={setSelectedDate}
          onOpenGuided={() => setShowGuided(true)}
          onGenerate={handleGenerate}
          onUpdatePlan={handleUpdatePlan}
          onWhatsApp={handleWhatsApp}
          onExportExcel={async (datas) => {
            await run(async () => {
              await downloadExcel(datas);
            });
          }}
        />
      ) : tab === "minha" ? (
        <MinhaEscalaScreen
          escalas={loadState.data.escalas}
          hinos={loadState.data.hinos}
          musicos={loadState.data.musicos}
          respostas={loadState.data.respostas}
          busy={busy}
          onRespond={handleRespond}
          onApplySubstitute={handleApplySubstitute}
        />
      ) : tab === "hinos" ? (
        <RepertorioScreen
          hinos={loadState.data.hinos}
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
        <EquipeScreen
          musicos={loadState.data.musicos}
          indisponiveis={loadState.data.indisponiveis}
          busy={busy}
          onCreate={async (payload: Pick<Musician, "name" | "instrumentos">) => {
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
          onSetUnavailable={async (musicoId: number, datas: string[]) => {
            await run(async () => {
              await setUnavailable(musicoId, datas);
              await reload();
            });
          }}
        />
      ) : (
        <AjudaScreen
          largeText={largeText}
          onOpenTour={() => setShowTour(true)}
          onToggleLargeText={toggleLargeText}
        />
      )}

      {showTour && <Tour onClose={closeTour} />}

      {whatsAppText !== null && (
        <WhatsAppDialog text={whatsAppText} onClose={() => setWhatsAppText(null)} />
      )}

      {toast !== null && (
        <ToastBanner
          toast={toast}
          onUndo={() =>
            void run(async () => {
              await toast.undo?.();
              dismissToast();
            })
          }
          onDismiss={dismissToast}
        />
      )}
    </main>
  );
}
