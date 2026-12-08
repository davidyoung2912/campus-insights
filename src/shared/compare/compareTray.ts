/** Up to this many properties can be pinned to compare. */
export const MAX_PINNED = 4

export const trayKey = (userId: string): string => `compare-tray:${userId}`

export function readTray(stored: string | null): string[] {
  try {
    const value: unknown = JSON.parse(stored ?? '[]')
    return Array.isArray(value) ? value.filter((x): x is string => typeof x === 'string').slice(0, MAX_PINNED) : []
  } catch {
    return []
  }
}

/** Pin or unpin. A full tray is left as it is, so nothing disappears without the person asking. */
export const togglePin = (tray: readonly string[], id: string): string[] =>
  tray.includes(id) ? tray.filter((x) => x !== id) : tray.length >= MAX_PINNED ? [...tray] : [...tray, id]
