import { deviceStore } from '../data/deviceStorage'

/** The introductions seen on this device for the four new apps, one entry per app and demonstration profile ("family:guarantor"). Reset Demonstration clears them with the rest. */
export const CONSTITUENT_INTRO_KEY = 'campus-insights:constituent-intro-seen'

type ReadStore = Pick<Storage, 'getItem'>
type WriteStore = Pick<Storage, 'getItem' | 'setItem'>

function read(storage: ReadStore | null): string[] {
  try {
    const raw = storage?.getItem(CONSTITUENT_INTRO_KEY)
    const parsed: unknown = raw ? JSON.parse(raw) : []
    return Array.isArray(parsed) ? parsed.filter((x): x is string => typeof x === 'string') : []
  } catch { return [] }
}

const entry = (appId: string, profileCode: string): string => `${appId}:${profileCode}`

/** With no usable storage the introduction shows each time rather than never: it has a Continue button. */
export const constituentIntroSeen = (appId: string, profileCode: string, storage: ReadStore | null = deviceStore()): boolean => read(storage).includes(entry(appId, profileCode))

export function markConstituentIntroSeen(appId: string, profileCode: string, storage: WriteStore | null = deviceStore()): void {
  try {
    const seen = read(storage)
    if (!seen.includes(entry(appId, profileCode))) storage?.setItem(CONSTITUENT_INTRO_KEY, JSON.stringify([...seen, entry(appId, profileCode)]))
  } catch { /* blocked storage: the introduction simply shows again */ }
}
