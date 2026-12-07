/**
 * What a briefing item or an answer hands to the Work screen so the New action dialog opens prefilled (router state, never stored). Only a public exception id, an optional public
 * property id and a title are read, each checked; the person still reviews and saves.
 */
export interface DraftException { exceptionId: string; propertyId?: string; title: string }

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function readDraftException(state: unknown): DraftException | undefined {
  const d = (state as { draftException?: unknown } | null | undefined)?.draftException as Partial<Record<keyof DraftException, unknown>> | undefined
  if (!d || typeof d.exceptionId !== 'string' || !GUID.test(d.exceptionId) || typeof d.title !== 'string' || d.title.trim() === '') return undefined
  const propertyId = typeof d.propertyId === 'string' && GUID.test(d.propertyId) ? d.propertyId : undefined
  return { exceptionId: d.exceptionId, ...(propertyId ? { propertyId } : {}), title: d.title.trim().slice(0, 200) }
}
