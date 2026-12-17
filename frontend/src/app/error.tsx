"use client";

export default function ErrorPage({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <main className="page">
      <section className="card" role="alert">
        <h1>Algo deu errado</h1>
        <p className="muted">
          {error.message || "Não foi possível carregar esta página."}
        </p>
        <div className="actions">
          <button type="button" className="primary" onClick={reset}>
            Tentar novamente
          </button>
        </div>
      </section>
    </main>
  );
}
