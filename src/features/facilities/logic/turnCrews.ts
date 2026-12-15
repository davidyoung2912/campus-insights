import type { CrewBatchData, CrewBatchUnitData, CrewBatchesPropertyData } from '../../../shared/api/types'

/**
 * The property team's words for crew batches (CRW5). Readiness and state are the server's (CrewBatchRules.cs, read from the turn board); this only says them plainly. No worker is named.
 */

export type Tone = 'good' | 'warn' | 'bad' | 'neutral'

export const stateTone = (s: CrewBatchData['state']): Tone => (s === 'COMPLETE' ? 'good' : s === 'REWORK' || s === 'LATE' ? 'bad' : s === 'TODAY' ? 'warn' : 'neutral')
export const readinessTone = (r: CrewBatchUnitData['readiness']): Tone => (r === 'READY' ? 'good' : r === 'WAITING' ? 'warn' : 'neutral')

export const batchTitle = (b: Pick<CrewBatchData, 'phaseTitle' | 'propertyName' | 'buildingCode' | 'floorNumber'>): string =>
  `${b.phaseTitle}: ${b.propertyName}, building ${b.buildingCode}, floor ${b.floorNumber}`

export const progressText = (b: Pick<CrewBatchData, 'doneCount' | 'unitCount' | 'progressPercent'>): string => `${b.doneCount} of ${b.unitCount} done (${b.progressPercent}%)`

/** One sentence for the top of the section. */
export function crewsSummary(d: Pick<CrewBatchesPropertyData, 'batches' | 'openUnits' | 'reworkUnits'>): string {
  if (d.batches.length === 0) return 'No crew batches are planned at your properties.'
  const open = `${d.openUnits} ${d.openUnits === 1 ? 'unit' : 'units'} still to do`
  return d.reworkUnits > 0 ? `${open}, ${d.reworkUnits} sent back for rework.` : `${open}.`
}

/** Units in a batch that are not ready for the batch's phase yet: the turn is still at an earlier stage. */
export const notReadyCount = (b: Pick<CrewBatchData, 'units'>): number => b.units.filter((u) => u.state !== 'DONE' && u.readiness === 'WAITING').length
