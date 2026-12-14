import { deviceStore } from '../data/deviceStorage'

/** The lease phases whose introduction has been seen on this device. A resident who moves on sees the next phase's introduction once; Reset Demonstration clears the lot. */
export const LIVING_INTRO_KEY = 'campus-living:phase-intro-seen'

type ReadStore = Pick<Storage, 'getItem'>
type WriteStore = Pick<Storage, 'getItem' | 'setItem'>

function read(storage: ReadStore | null): string[] {
  try {
    const raw = storage?.getItem(LIVING_INTRO_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : []
    return Array.isArray(parsed) ? parsed.filter((x): x is string => typeof x === 'string') : []
  } catch { return [] }
}

/** With no usable storage the introduction shows each sign-in rather than never: it has a Continue button. */
export function livingIntroSeen(stageCode: string, storage: ReadStore | null = deviceStore()): boolean {
  return read(storage).includes(stageCode)
}

export function markLivingIntroSeen(stageCode: string, storage: WriteStore | null = deviceStore()): void {
  try {
    const seen = read(storage)
    if (!seen.includes(stageCode)) storage?.setItem(LIVING_INTRO_KEY, JSON.stringify([...seen, stageCode]))
  } catch { /* blocked storage: the introduction simply shows again next sign-in */ }
}
