"use client";

import { useState } from "react";
import { Copy } from "lucide-react";

interface WhatsAppDialogProps {
  text: string;
  onClose: () => void;
}

export function WhatsAppDialog({ text, onClose }: WhatsAppDialogProps) {
  const [copied, setCopied] = useState(false);

  return (
    <div className="overlay" role="dialog" aria-modal="true" aria-labelledby="whats-titulo">
      <div className="dialog">
        <h2 id="whats-titulo">Mensagem para a equipe</h2>
        <p className="muted">Confira o texto, copie e cole no grupo do WhatsApp.</p>
        <textarea readOnly value={text} aria-label="Texto da mensagem" />
        <div className="actions">
          <button
            type="button"
            className="primary"
            onClick={() =>
              void navigator.clipboard.writeText(text).then(() => {
                setCopied(true);
              })
            }
          >
            <Copy size={18} aria-hidden /> {copied ? "Copiado!" : "Copiar mensagem"}
          </button>
          <a
            href={`https://wa.me/?text=${encodeURIComponent(text)}`}
            target="_blank"
            rel="noreferrer"
          >
            <button type="button">Abrir no WhatsApp</button>
          </a>
          <button type="button" onClick={onClose}>
            Fechar
          </button>
        </div>
      </div>
    </div>
  );
}
