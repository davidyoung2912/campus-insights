import { deviceStore, type DeviceStore } from '../../../shared/data/deviceStorage'
import type { AssistantDuty } from '../../../shared/api/types'

/** Framework-free words and the device draft for the community assistant's pages (LVP5). */

/** A half-done inspection kept on the device: the area, the list version and the answers. Nothing typed, no photo and no name, and it is revalidated by the server on submit. */
export interface InspectionDraft { area: string; listVersion: number; answers: Readonly<Record<string, 'pass' | 'fail'>> }

const key = (userId: string) => `campus-living.inspection-draft.${userId}`

export function readDraft(userId: string, store: DeviceStore | null = deviceStore()): InspectionDraft | null {
  try {
    const v = JSON.parse(store?.getItem(key(userId)) ?? 'null') as Partial<InspectionDraft> | null
    if (!v || typeof v.area !== 'string' || typeof v.listVersion !== 'number' || typeof v.answers !== 'object' || !v.answers) return null
    const answers = Object.fromEntries(Object.entries(v.answers).filter(([, a]) => a === 'pass' || a === 'fail'))
    return { area: v.area, listVersion: v.listVersion, answers }
  } catch { return null }
}

/** Returns false when the device will not keep it, so the page can say so. */
export function saveDraft(userId: string, draft: InspectionDraft, store: DeviceStore | null = deviceStore()): boolean {
  try { if (!store) return false; store.setItem(key(userId), JSON.stringify(draft)); return true } catch { return false }
}

export function discardDraft(userId: string, store: DeviceStore | null = deviceStore()): void {
  try { store?.removeItem(key(userId)) } catch { /* a blocked store holds no draft */ }
}

export const unanswered = (items: readonly { code: string }[], answers: InspectionDraft['answers']): number => items.filter((i) => !answers[i.code]).length

export const inspectionBody = (items: readonly { code: string }[], draft: InspectionDraft) => ({
  area: draft.area, listVersion: draft.listVersion,
  passed: items.filter((i) => draft.answers[i.code] === 'pass').map((i) => i.code),
  failed: items.filter((i) => draft.answers[i.code] === 'fail').map((i) => i.code),
})

export const dutyState = (d: AssistantDuty): string =>
  d.state !== 'Open' ? d.state : d.blocked ? 'Blocked' : d.overdue ? 'Overdue' : `${d.steps.filter((s) => s.done).length} of ${d.steps.length} steps done`

export const canComplete = (d: AssistantDuty, evidence: string): boolean =>
  d.state === 'Open' && !d.blocked && d.steps.every((s) => s.done) && (!d.evidenceRequired || evidence.trim().length >= 4)
