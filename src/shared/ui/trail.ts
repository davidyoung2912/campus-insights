/** True when the browser history holds an earlier entry inside this app, so Back can go there instead of leaving (React Router stores an `idx` on each entry). */
export function canGoBack(state: unknown = typeof history === 'undefined' ? null : history.state): boolean {
  const idx = state && typeof state === 'object' ? (state as { idx?: unknown }).idx : undefined
  return typeof idx === 'number' && idx > 0
}
