"use client";

import { useEffect, useState } from "react";
import type { ReactNode } from "react";
import { Type } from "lucide-react";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useUi } from "@/shared/context/UiContext";
import { SidebarNav } from "@/shared/components/SidebarNav";
import { ToastBanner } from "@/shared/components/ToastBanner";
import { WhatsAppDialog } from "@/shared/components/WhatsAppDialog";
import { Tour } from "@/screens/ajuda";

export function AppLayout({ children }: { children: ReactNode }) {
  const { loadState, refetch } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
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

  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  useEffect(() => {
    if (!mobileMenuOpen) return;
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setMobileMenuOpen(false);
      }
    };
    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [mobileMenuOpen]);

  const state = loadState.status === "success" ? loadState.data : null;
  const confirmedCount =
    state?.escalas.filter((plan) => plan.status === "confirmed").length ?? 0;

  const shellClassName = [
    "app-shell",
    largeText ? "large-text" : "",
    sidebarCollapsed ? "sidebar-collapsed" : "",
    mobileMenuOpen ? "mobile-menu-open" : "",
  ]
    .filter(Boolean)
    .join(" ");

  return (
    <div className={shellClassName}>
      <SidebarNav
        collapsed={sidebarCollapsed}
        mobileOpen={mobileMenuOpen}
        onToggleCollapse={() => setSidebarCollapsed((prev) => !prev)}
        onToggleMobile={() => setMobileMenuOpen((prev) => !prev)}
        onCloseMobile={() => setMobileMenuOpen(false)}
      />

      <main className="page">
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
              <Type size={18} aria-hidden />{" "}
              {largeText ? "Letras normais" : "Letras maiores"}
            </button>
          </div>
        </header>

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
              <button type="button" className="primary" onClick={() => void refetch()}>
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
    </div>
  );
}
