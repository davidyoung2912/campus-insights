import { z } from 'zod'
import type { CrewBatchCandidateData, CrewBatchData, CrewBatchUnitData, CrewBatchesData } from '../../../shared/api/types'
import { formatDay } from './familyTasks'

/**
 * Campus Crew turn crews (CRW5): framework-free words and checks. Which batches a person sees, who may plan or mark, the lead's day and every readiness are the server's decisions
 * (CrewBatchRules.cs); nothing here decides them. The one thing repeated is which candidate turns the plan form lists for a phase, so a person is not offered a unit the server would refuse.
 */

export type Tone = 'good' | 'warn' | 'bad' | 'neutral'
export type BatchState = CrewBatchData['state']

export const batchTone = (s: BatchState): Tone => (s === 'COMPLETE' ? 'good' : s === 'REWORK' || s === 'LATE' ? 'bad' : s === 'TODAY' ? 'warn' : 'neutral')
export const readinessTone = (r: CrewBatchUnitData['readiness']): Tone => (r === 'READY' ? 'good' : r === 'WAITING' ? 'warn' : 'neutral')
export const unitTone = (s: CrewBatchUnitData['state']): Tone => (s === 'DONE' ? 'good' : s === 'REWORK' ? 'bad' : 'neutral')

/** "Brightwater, building A, floor 2": property, building and floor by code, never a resident. */
export const placeText = (b: Pick<CrewBatchData | CrewBatchCandidateData, 'propertyName' | 'buildingCode' | 'floorNumber'>): string => `${b.propertyName}, building ${b.buildingCode}, floor ${b.floorNumber}`

export const batchTitle = (b: Pick<CrewBatchData, 'phaseTitle' | 'propertyName' | 'buildingCode' | 'floorNumber'>): string => `${b.phaseTitle}: ${placeText(b)}`

export const progressText = (b: Pick<CrewBatchData, 'doneCount' | 'unitCount' | 'progressPercent'>): string => `${b.doneCount} of ${b.unitCount} done (${b.progressPercent}%)`

/** The crew lead's day, or what the property cannot see. */
export function leadText(b: Pick<CrewBatchData, 'leadGivenName' | 'leadIsYou' | 'leadUnitsThatDay'>, capacity: number): string {
  if (!b.leadGivenName) return 'Crew lead not shown'
  return `Lead: ${b.leadIsYou ? 'you' : b.leadGivenName}, ${b.leadUnitsThatDay} of ${capacity} units that day`
}

/** One sentence at the top of the page. */
export function batchSummary(d: Pick<CrewBatchesData, 'roleCode' | 'batchCount' | 'todayCount' | 'reworkUnitCount'>): string {
  if (d.roleCode === 'INVOICE_SUBMITTER') return 'Your role does not work the crew batches.'
  if (d.batchCount === 0) return d.roleCode === 'TECHNICIAN' ? 'You do not lead a batch right now.' : 'No crew batches are planned.'
  const parts = [`${d.batchCount} ${d.batchCount === 1 ? 'batch' : 'batches'}`, `${d.todayCount} today`]
  if (d.reworkUnitCount > 0) parts.push(`${d.reworkUnitCount} ${d.reworkUnitCount === 1 ? 'unit' : 'units'} sent back`)
  return parts.join(', ') + '.'
}

/** Batches whose day is the as-of day. */
export const todaysBatches = (batches: readonly CrewBatchData[], asOf: string): CrewBatchData[] => batches.filter((b) => b.workDate === asOf)

/** Units sent back, with the batch each belongs to: the rework queue. */
export function reworkQueue(batches: readonly CrewBatchData[]): { batch: CrewBatchData; unit: CrewBatchUnitData }[] {
  return batches.flatMap((batch) => batch.units.filter((u) => u.state === 'REWORK').map((unit) => ({ batch, unit })))
}

/** True when a done mark is not yet allowed for the batch (its day has not come). The server repeats this. */
export const doneNotYet = (b: Pick<CrewBatchData, 'workDate'>, asOf: string): boolean => b.workDate > asOf

/** The stages a unit may be in and still join a batch for the phase: the phase's own stage or an earlier one. Mirrors CrewBatchRules.JoinableStages; the server decides. */
const ORDER = ['INSPECT', 'REPAIR', 'PAINT', 'CLEAN', 'FURNISH'] as const
export const canJoinPhase = (phase: string, stage: string): boolean => {
  const p = ORDER.indexOf(phase as (typeof ORDER)[number])
  const s = ORDER.indexOf(stage as (typeof ORDER)[number])
  return p > 0 && s >= 0 && s <= p
}

export type FloorGroup = { key: string; label: string; units: CrewBatchCandidateData[] }

/** The turns the plan form lists for a property and phase, grouped by building and floor (a batch is one floor of one building). Groups with the most units come first. */
export function floorGroups(candidates: readonly CrewBatchCandidateData[], propertyId: string, phase: string): FloorGroup[] {
  const map = new Map<string, FloorGroup>()
  for (const c of candidates) {
    if (c.propertyId !== propertyId || !canJoinPhase(phase, c.turnStage)) continue
    const key = `${c.buildingCode}|${c.floorNumber}`
    const g = map.get(key) ?? { key, label: `Building ${c.buildingCode}, floor ${c.floorNumber}`, units: [] }
    g.units.push(c)
    map.set(key, g)
  }
  return [...map.values()].sort((a, b) => b.units.length - a.units.length || a.label.localeCompare(b.label))
}

/** The properties that have at least one candidate, as the form's property choices. */
export function candidateProperties(candidates: readonly CrewBatchCandidateData[]): { id: string; name: string }[] {
  const seen = new Map<string, string>()
  for (const c of candidates) if (!seen.has(c.propertyId)) seen.set(c.propertyId, c.propertyName)
  return [...seen].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name))
}

/** The days a batch can be planned for: from the as-of day, one a day, for the horizon. Whole days, never times. */
export function dayOptions(asOf: string, horizonDays: number): { value: string; label: string }[] {
  const [y, m, d] = asOf.split('-').map(Number)
  if (!y || !m || !d) return []
  const out: { value: string; label: string }[] = []
  for (let i = 0; i <= horizonDays; i++) {
    const iso = new Date(Date.UTC(y, m - 1, d + i)).toISOString().slice(0, 10)
    out.push({ value: iso, label: i === 0 ? `Today, ${formatDay(iso)}` : formatDay(iso) })
  }
  return out
}

export const planSchema = z.object({
  propertyId: z.string().min(1, 'Choose the property.'),
  phaseCode: z.string().min(1, 'Choose the phase.'),
  workDate: z.string().min(1, 'Choose the day.'),
  leadId: z.string().min(1, 'Choose the crew lead.'),
  turnIds: z.array(z.string()).min(1, 'Choose at least one unit.'),
})
export type PlanValues = z.infer<typeof planSchema>

/** The form's problems by field, including the unit limit the server states. Empty when valid. */
export function planProblems(v: PlanValues, maxUnits: number): Partial<Record<keyof PlanValues, string>> {
  const r = planSchema.safeParse(v)
  const out: Partial<Record<keyof PlanValues, string>> = {}
  if (!r.success) for (const i of r.error.issues) { const k = i.path[0] as keyof PlanValues; out[k] ??= i.message }
  if (!out.turnIds && v.turnIds.length > maxUnits) out.turnIds = `A batch holds at most ${maxUnits} units.`
  return out
}

/** The server's per-field messages (a 422), first message per field. */
export function planServerErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof PlanValues, string>> {
  const out: Partial<Record<keyof PlanValues, string>> = {}
  if (!fieldErrors) return out
  for (const k of ['propertyId', 'phaseCode', 'workDate', 'leadId', 'turnIds'] as const) { const m = fieldErrors[k]?.[0]; if (m) out[k] = m }
  return out
}
