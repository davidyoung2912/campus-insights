/** Pure rules for a list of page links with pins (shared/ui/LinkList.tsx). Pins are page codes kept on the device; a pinned link moves to the top, in its usual order. */

export const MAX_LINK_PINS = 12

/** The saved pins, tolerating anything stored: a non-list, non-text entries and repeats are dropped. */
export function parseLinkPins(raw: string | null): string[] {
  if (!raw) return []
  try {
    const value: unknown = JSON.parse(raw)
    if (!Array.isArray(value)) return []
    return [...new Set(value.filter((v): v is string => typeof v === 'string' && v.length > 0 && v.length <= 80))].slice(0, MAX_LINK_PINS)
  } catch {
    return []
  }
}

/** Pins a link, or unpins it when it is already pinned. A full list stays as it is. */
export function togglePin(pins: readonly string[], code: string): string[] {
  if (pins.includes(code)) return pins.filter((p) => p !== code)
  return pins.length >= MAX_LINK_PINS ? [...pins] : [...pins, code]
}

/** Pinned links first, each group in the order given. Pins that name no link on this page are ignored. */
export function orderPinned<T extends { code: string }>(items: readonly T[], pins: readonly string[]): T[] {
  return [...items.filter((i) => pins.includes(i.code)), ...items.filter((i) => !pins.includes(i.code))]
}
