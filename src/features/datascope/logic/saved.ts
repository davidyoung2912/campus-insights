/** Saved analyses and stories: an analysis is kept as the screen's address, which holds codes and member keys and never a figure. */
import type { DataScopeSaved, DataScopeSaveRequest, DataScopeStoryStep } from '../../../shared/api/types'
import { roleLabel } from '../../../domain/teamRoles'
import type { Step } from './trail'
import type { Dataset, Measure } from './types'

/** The server's limits, which are untuned starting values. */
export const MAX_STORY_STEPS = 12
export const MAX_NAME = 120
export const MAX_CAPTION = 200
export const MAX_DESCRIPTION = 500
export const MAX_INTENDED_USE = 300
export const MAX_NOTES = 2000
export const MAX_AGENDA_ITEMS = 12

export const VISIBILITY_LABELS: Readonly<Record<string, string>> = {
  PERSONAL: 'Only me', TEAM: 'A team', SHARED: 'Anyone with the link', STARTER: 'A starter for everyone',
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

/** Why this cannot be scheduled, or nothing: only a saved table has a file. */
export function scheduleBlocker(saved: Pick<DataScopeSaved, 'kind' | 'address'>): string {
  if (saved.kind !== 'ANALYSIS') return 'A story has no file to schedule.'
  return new URLSearchParams(saved.address ?? '').has('x') ? 'A method view has no file to schedule.' : ''
}

type Kept = Pick<DataScopeSaved, 'name' | 'visibility' | 'kind' | 'address' | 'steps' | 'description' | 'intendedUse' | 'notes' | 'teamRoleCode'>

/** Everything kept about a saved item, to send back with only what is being changed. A change replaces the whole item, so nothing may be left out. */
export function requestOf(saved: Kept, content: Pick<DataScopeSaved, 'address' | 'steps'> = saved): DataScopeSaveRequest {
  const story = saved.kind === 'STORY'
  return {
    name: saved.name, visibility: saved.visibility, kind: saved.kind, address: story ? null : content.address, steps: story ? content.steps : undefined,
    description: saved.description, intendedUse: saved.intendedUse, notes: saved.notes, teamRoleCode: saved.teamRoleCode,
  }
}

/** The same name, sharing and words, with the arrangement on screen. */
export const updateRequest = (saved: Kept, address: string): DataScopeSaveRequest =>
  requestOf(saved, { address: keptAddress(address), steps: saved.steps })

/** Who can open it, naming the team where it is shared with one. */
export const visibilityText = (saved: Pick<DataScopeSaved, 'visibility' | 'teamRoleCode'>): string =>
  saved.visibility === 'TEAM' && saved.teamRoleCode ? `Shared with ${roleLabel(saved.teamRoleCode).toLowerCase()}` : VISIBILITY_LABELS[saved.visibility] ?? saved.visibility

/** What an arrangement asks for, in words: the dataset, its figures and how they are broken down. Unknown codes are left as they are. */
export function describeAddress(address: string, datasets: readonly Dataset[]): string {
  const p = new URLSearchParams(address)
  const d = datasets.find((x) => x.code === p.get('d'))
  const names = (key: string, list: readonly { code: string; label: string }[] = []) =>
    (p.get(key) ?? '').split(',').filter(Boolean).map((c) => list.find((x) => x.code === c)?.label ?? c).join(', ')
  const by = [names('r', d?.dimensions), names('c', d?.dimensions)].filter(Boolean).join(' and ')
  return `${d?.label ?? p.get('d') ?? 'Analysis'}: ${names('m', d?.measures)}${by ? ` by ${by}` : ''}`
}

const OWNERS: Readonly<Record<string, string>> = {
  EXECUTIVE: 'Executive team', COO: 'Operations leadership', FINANCE: 'Finance', ANALYST: 'Analysts', PROPERTY_MANAGER: 'Property managers',
  REGIONAL_MANAGER: 'Regional managers', LEASING_MANAGER: 'Leasing managers', MARKETING: 'Marketing', FACILITIES: 'Facilities',
  DEVELOPMENT: 'Development', LEGAL_RISK: 'Legal and risk', ASSET_MANAGER: 'Asset management',
}
const CERTIFICATIONS: Readonly<Record<string, string>> = { CERTIFIED: 'Certified on synthetic data', ILLUSTRATIVE: 'Illustrative', NOT_CERTIFIED: 'Not certified' }

/** Who answers for a figure, how far it is certified and since when, as one line. */
export function governanceLine(g: NonNullable<Measure['governance']>, date: (iso: string) => string): string {
  const owner = OWNERS[g.ownerRoleCode] ?? g.ownerRoleCode.toLowerCase().replaceAll('_', ' ')
  const version = g.definitionVersion ? `, version ${g.definitionVersion}` : ''
  return `${CERTIFICATIONS[g.certification] ?? g.certification}${version}. Owner: ${owner}. Effective ${date(g.effectiveFrom)}.`
}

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
