/**
 * Pinned tools, kept per person in `/me/preferences` (only the codes). The endpoint replaces the whole set, so a change is merged into what was just read. Framework-free.
 * A code the person can no longer use is simply not listed; it is kept so it returns with the access.
 */
export const PINNED_KEY = 'tools.pinned'
/** Starting value, untuned: enough to be useful, few enough to stay a short list. */
export const MAX_PINS = 8

type Preferences = Readonly<Record<string, unknown>>

export function readPins(preferences: Preferences | undefined): string[] {
  const value = preferences?.[PINNED_KEY]
  return Array.isArray(value) ? value.filter((c): c is string => typeof c === 'string') : []
}

/** The whole preference set with one tool pinned or unpinned; every other preference is sent back as it was. A ninth pin drops the oldest. */
export function withPin(preferences: Preferences, code: string, pinned: boolean): Record<string, unknown> {
  const others = readPins(preferences).filter((c) => c !== code)
  return { ...preferences, [PINNED_KEY]: pinned ? [...others, code].slice(-MAX_PINS) : others }
}
