import { deviceStore } from '../data/deviceStorage'

/** The role codes whose first-sign-in introduction has been seen on this device (a display preference, so it lives with the other device settings and Reset Demonstration clears it). */
export const PERSONA_INTRO_KEY = 'campus-insights:persona-intro-seen'

type ReadStore = Pick<Storage, 'getItem'>
type WriteStore = Pick<Storage, 'getItem' | 'setItem'>

function read(storage: ReadStore | null): string[] {
  try {
    const raw = storage?.getItem(PERSONA_INTRO_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : []
    return Array.isArray(parsed) ? parsed.filter((x): x is string => typeof x === 'string') : []
  } catch { return [] }
}

/** With no usable storage the introduction shows each sign-in rather than never: it has a Continue button. */
export function personaIntroSeen(code: string, storage: ReadStore | null = deviceStore()): boolean {
  return read(storage).includes(code)
}

export function markPersonaIntroSeen(code: string, storage: WriteStore | null = deviceStore()): void {
  try {
    const seen = read(storage)
    if (!seen.includes(code)) storage?.setItem(PERSONA_INTRO_KEY, JSON.stringify([...seen, code]))
  } catch { /* blocked storage: the introduction simply shows again next sign-in */ }
}
