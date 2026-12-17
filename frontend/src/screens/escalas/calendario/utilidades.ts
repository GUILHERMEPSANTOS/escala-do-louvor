export function monthKey(iso: string): string {
  return iso.slice(0, 7);
}

export function shiftMonth(key: string, delta: number): string {
  const [ano = 1970, mes = 1] = key.split("-").map(Number);
  const date = new Date(Date.UTC(ano, mes - 1 + delta, 1));
  return `${date.getUTCFullYear()}-${String(date.getUTCMonth() + 1).padStart(2, "0")}`;
}

export function daysOfMonth(key: string): { iso: string; day: number; weekday: number }[] {
  const [ano = 1970, mes = 1] = key.split("-").map(Number);
  const total = new Date(Date.UTC(ano, mes, 0)).getUTCDate();
  const days: { iso: string; day: number; weekday: number }[] = [];
  for (let day = 1; day <= total; day++) {
    const date = new Date(Date.UTC(ano, mes - 1, day));
    days.push({
      iso: `${key}-${String(day).padStart(2, "0")}`,
      day,
      weekday: date.getUTCDay(),
    });
  }
  return days;
}
