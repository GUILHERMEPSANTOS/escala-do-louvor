"use client";

import type { ReactNode } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  CalendarDays,
  CircleHelp,
  Home,
  ListMusic,
  Type,
  UserRound,
  Users,
} from "lucide-react";
import { useAppState } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import { ToastBanner } from "@/shared/components/ToastBanner";
import { WhatsAppDialog } from "@/shared/components/WhatsAppDialog";
import { Tour } from "@/screens/ajuda";

const NAV_ITEMS = [
  { href: "/", label: "Início", icon: Home },
  { href: "/escalas", label: "Escalas", icon: CalendarDays },
  { href: "/minha-escala", label: "Minha escala", icon: UserRound },
  { href: "/hinos", label: "Hinos", icon: ListMusic },
  { href: "/equipe", label: "Equipe", icon: Users },
  { href: "/ajuda", label: "Ajuda", icon: CircleHelp },
] as const;

export function AppLayout({ children }: { children: ReactNode }) {
  const pathname = usePathname();
  const { loadState, retry } = useAppState();
  const {
    actionError,
    setActionError,
    largeText,
    toggleLargeText,
    showTour,
    closeTour,
    whatsAppText,
    setWhatsAppText,
    toast,
    dismissToast,
  } = useUi();

  const state = loadState.status === "success" ? loadState.data : null;
  const confirmedCount =
    state?.escalas.filter((plan) => plan.status === "confirmed").length ?? 0;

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
        {NAV_ITEMS.map(({ href, label, icon: Icon }) => {
          const active = pathname === href;
          return (
            <Link
              key={href}
              href={href}
              className={active ? "tab active" : "tab"}
              aria-current={active ? "page" : undefined}
            >
              <Icon size={18} aria-hidden /> {label}
            </Link>
          );
        })}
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
      ) : (
        children
      )}

      {showTour && <Tour onClose={closeTour} />}

      {whatsAppText !== null && (
        <WhatsAppDialog text={whatsAppText} onClose={() => setWhatsAppText(null)} />
      )}

      {toast !== null && (
        <ToastBanner
          toast={toast}
          onUndo={() => {
            setActionError("");
            void toast.undo?.()
              .then(() => dismissToast())
              .catch((cause: unknown) =>
                setActionError(
                  cause instanceof Error
                    ? cause.message
                    : "Algo deu errado. Tente novamente.",
                ),
              );
          }}
          onDismiss={dismissToast}
        />
      )}
    </main>
  );
}
