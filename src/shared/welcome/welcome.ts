import { deviceStore } from '../data/deviceStorage'

/** Whether this device has already seen the first-run welcome. It is a display preference only, so it lives with the other device settings. */
export const WELCOME_KEY = 'campus-insights:welcome-seen'

type ReadStore = Pick<Storage, 'getItem'>
type WriteStore = Pick<Storage, 'setItem'>

/** With no usable storage the welcome shows each visit rather than never: it is short and has a Close button. */
export function welcomeSeen(storage: ReadStore | null = deviceStore()): boolean {
  try { return storage?.getItem(WELCOME_KEY) === '1' } catch { return false }
}

export function markWelcomeSeen(storage: WriteStore | null = deviceStore()): void {
  try { storage?.setItem(WELCOME_KEY, '1') } catch { /* blocked storage: the welcome simply shows again next visit */ }
}
