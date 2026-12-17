import Link from "next/link";

export default function NotFound() {
  return (
    <main className="page">
      <section className="card empty">
        <h1>Página não encontrada</h1>
        <p className="muted">O endereço que você acessou não existe.</p>
        <div className="actions" style={{ justifyContent: "center" }}>
          <Link href="/">
            <button type="button" className="primary">
              Voltar para o início
            </button>
          </Link>
        </div>
      </section>
    </main>
  );
}
