"use client";

import type { ToastState } from "@/shared/hooks/useToast";

interface ToastBannerProps {
  toast: ToastState;
  onUndo: () => void;
  onDismiss: () => void;
}

export function ToastBanner({ toast, onUndo, onDismiss }: ToastBannerProps) {
  return (
    <div className="toast" role="status">
      <span>{toast.message}</span>
      {toast.undo !== undefined && (
        <button type="button" onClick={onUndo}>
          Desfazer
        </button>
      )}
      <button type="button" onClick={onDismiss}>
        Fechar
      </button>
    </div>
  );
}
