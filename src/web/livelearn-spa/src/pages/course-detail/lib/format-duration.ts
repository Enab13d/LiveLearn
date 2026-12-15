// One lecture's length as a clock: 5:07, 1:02:05.
export function formatClock(seconds: number): string {
  const h = Math.floor(seconds / 3600);
  const m = Math.floor((seconds % 3600) / 60);
  const s = Math.floor(seconds % 60);
  const mm = h > 0 ? String(m).padStart(2, '0') : String(m);
  return [...(h > 0 ? [h] : []), mm, String(s).padStart(2, '0')].join(':');
}

// A section's total length in words: 45 min, 1 h 5 min; under a minute rounds up to 1 min.
export function formatTotal(seconds: number): string {
  const minutes = Math.max(1, Math.round(seconds / 60));
  const h = Math.floor(minutes / 60);
  const m = minutes % 60;
  if (h === 0) return `${m} min`;
  return m === 0 ? `${h} h` : `${h} h ${m} min`;
}

// ISO 8601 duration for <time datetime>, so assistive tech gets the length unambiguously.
export function toIsoDuration(seconds: number): string {
  return `PT${Math.floor(seconds)}S`;
}
