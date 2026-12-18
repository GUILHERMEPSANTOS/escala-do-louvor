export function nextSundayIso(): string {
  const now = new Date();
  const add = now.getDay() === 0 ? 0 : 7 - now.getDay();
  const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() + add);
  const mes = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${mes}-${day}`;
}

export function brDate(iso: string): string {
  return iso.split("-").reverse().join("/");
}

export function currentMonthIso(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
}
