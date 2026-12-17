import type { Hymn, Musician } from "./types";

/**
 * Dados reais informados pelo Guilherme em 16/12/2026, com as
 * palavras-chave pesquisadas nas cifras públicas em 17/12/2026.
 * Tons da equipe definidos em 17/12/2026: Ele é exaltado em G maior
 * (hino inteiro em G) e Na unção de Deus em F (tom que a equipe toca).
 * Vem cantar louvores segue com tom a definir (referência da gravação: G).
 */
export const seedHymns: Hymn[] = [
  {
    id: 1,
    title: "Ele é exaltado",
    musicalKey: "G",
    referenceKey: "F",
    lyrics: "",
    keywords: ["exaltado", "rei", "louvor", "reinar", "santo nome"],
    timesUsed: 0,
    lastUsedDate: null,
  },
  {
    id: 2,
    title: "Vem cantar louvores",
    musicalKey: "",
    referenceKey: "G",
    lyrics: "",
    keywords: ["louvores", "fé", "vitória", "Mar Vermelho", "profetizar"],
    timesUsed: 0,
    lastUsedDate: null,
  },
  {
    id: 3,
    title: "Na unção de Deus",
    musicalKey: "F",
    referenceKey: "Db",
    lyrics: "",
    keywords: ["unção", "poder", "glória", "lutas", "fé", "vitória"],
    timesUsed: 0,
    lastUsedDate: null,
  },
];

export const seedMusicians: Musician[] = [
  { id: 1, name: "Cora", instruments: ["Violão"], timesScheduled: 0, lastScheduledDate: null },
  { id: 2, name: "Samuel", instruments: ["Teclado"], timesScheduled: 0, lastScheduledDate: null },
  { id: 3, name: "André", instruments: ["Teclado"], timesScheduled: 0, lastScheduledDate: null },
  { id: 4, name: "Hudson", instruments: ["Baixo"], timesScheduled: 0, lastScheduledDate: null },
  { id: 5, name: "Isaac", instruments: ["Baixo"], timesScheduled: 0, lastScheduledDate: null },
  { id: 6, name: "Maísa", instruments: ["Bateria"], timesScheduled: 0, lastScheduledDate: null },
  { id: 7, name: "Heitor", instruments: ["Bateria"], timesScheduled: 0, lastScheduledDate: null },
  { id: 8, name: "Guilherme", instruments: ["Bateria", "Guitarra"], timesScheduled: 0, lastScheduledDate: null },
  { id: 9, name: "Emerson", instruments: ["Voz"], timesScheduled: 0, lastScheduledDate: null },
  { id: 10, name: "Carol", instruments: ["Voz"], timesScheduled: 0, lastScheduledDate: null },
  { id: 11, name: "Claudinha", instruments: ["Voz"], timesScheduled: 0, lastScheduledDate: null },
  { id: 12, name: "Jaqueline", instruments: ["Voz"], timesScheduled: 0, lastScheduledDate: null },
];
