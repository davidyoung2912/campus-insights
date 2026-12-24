/** Saved analyses and stories: an analysis is kept as the screen's address, which holds codes and member keys and never a figure. */
import type { DataScopeSaved, DataScopeSaveRequest, DataScopeStoryStep } from '../../../shared/api/types'
import type { Step } from './trail'

/** The server's limits, which are untuned starting values. */
export const MAX_STORY_STEPS = 12
export const MAX_NAME = 120
export const MAX_CAPTION = 200
export const MAX_AGENDA_ITEMS = 12

export const VISIBILITY_LABELS: Readonly<Record<string, string>> = {
  PERSONAL: 'Only me', SHARED: 'Anyone with the link', STARTER: 'A starter for everyone',
}

export const visibilityChoices = (canPublish: boolean): { value: string; label: string }[] =>
  Object.entries(VISIBILITY_LABELS).filter(([v]) => canPublish || v !== 'STARTER').map(([value, label]) => ({ value, label }))

/** An address as it is kept: without the as-of date, which is looking rather than arranging. */
export function keptAddress(address: string): string {
  const p = new URLSearchParams(address)
  p.delete('asof')
  p.delete('saved')
  return p.toString()
}

/** Whether what is on screen can be kept over the analysis it was opened from: the person's own, not a story, and arranged differently. */
export const canUpdate = (saved: Pick<DataScopeSaved, 'mine' | 'kind' | 'address'>, address: string): boolean =>
  saved.mine && saved.kind === 'ANALYSIS' && keptAddress(address) !== keptAddress(saved.address ?? '')

/** The same name and sharing, with the arrangement on screen. */
export const updateRequest = (saved: Pick<DataScopeSaved, 'name' | 'visibility'>, address: string): DataScopeSaveRequest =>
  ({ name: saved.name, visibility: saved.visibility, kind: 'ANALYSIS', address: keptAddress(address) })

export const savedRoute = (id: string): string => `/datascope/a/${id}`

/** Where a saved link lands: the analysis, or a story's first step, naming what was opened. */
export function openAddress(saved: Pick<DataScopeSaved, 'analysisId' | 'address' | 'steps'>): string {
  const p = new URLSearchParams(saved.address ?? saved.steps[0]?.address ?? '')
  p.set('saved', saved.analysisId)
  return p.toString()
}

export interface Draft { id: number; chosen: boolean; caption: string }

/** A story in the making: every trail step, none chosen, captioned with its own label. */
export const drafts = (steps: readonly Step[]): Draft[] => steps.map((s) => ({ id: s.id, chosen: false, caption: s.label }))

export function storySteps(steps: readonly Step[], picked: readonly Draft[]): DataScopeStoryStep[] {
  return picked.flatMap((d) => {
    const step = steps.find((s) => s.id === d.id)
    return d.chosen && step && d.caption.trim() ? [{ address: keptAddress(step.address), caption: d.caption.trim() }] : []
  })
}

/** Why a story cannot be kept yet, or nothing. */
export function storyProblem(picked: readonly Draft[]): string {
  const chosen = picked.filter((d) => d.chosen)
  if (chosen.length === 0) return 'Choose at least one step.'
  if (chosen.length > MAX_STORY_STEPS) return `Choose at most ${MAX_STORY_STEPS} steps.`
  return chosen.some((d) => !d.caption.trim()) ? 'Give every chosen step a caption.' : ''
}
