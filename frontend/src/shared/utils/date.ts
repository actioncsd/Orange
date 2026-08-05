export function hoje(): string {
  return new Date().toISOString().slice(0, 10);
}
