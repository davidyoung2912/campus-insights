import type { ApplicantWorkspace, ConnectAgreementsData, CrewJobData, FamilyTaskData, HouseholdWorkspace, PartyWorkspace, ProspectData } from '../../../shared/api/types'
import { formatDay } from './day'

/**
 * The Updates list of a constituent app (MYW-10): where the person's own things have got to, in plain words. Every line is made from a record the app already loads for
 * this person, so it shows nothing they could not already open, and it names no member of staff.
 */
export interface Update { key: string; title: string; status: string; route: string | null }

export const MAX_UPDATES = 8

export function familyUpdates(tasks: readonly FamilyTaskData[]): Update[] {
  return tasks.slice(0, MAX_UPDATES).map((t) => ({
    key: t.id, title: t.title, route: '/family/documents/tasks',
    status: t.completedAtUtc ? `Done on ${formatDay(t.completedAtUtc.slice(0, 10))}` : t.state === 'OVERDUE' ? `Past due since ${formatDay(t.dueDate)}` : `To do by ${formatDay(t.dueDate)}`,
  }))
}

export function crewUpdates(jobs: readonly CrewJobData[]): Update[] {
  return jobs.slice(0, MAX_UPDATES).map((j) => ({
    key: j.id, title: `${j.categoryTitle} at ${j.propertyName}`, route: '/crew/jobs',
    status: `${j.stateLabel}. ${formatDay(j.windowDate)}, ${j.windowLabel}`,
  }))
}

export function householdUpdates(w: HouseholdWorkspace): Update[] {
  return w.tasks.filter((t) => t.mine && !t.done).slice(0, MAX_UPDATES).map((t) => ({
    key: t.id, title: t.title, route: '/living/household/household', status: t.due ? `Yours, to do by ${formatDay(t.due)}` : 'Yours to do',
  }))
}

/** The applicant's own timeline, newest first. */
export function applicantUpdates(w: ApplicantWorkspace): Update[] {
  return [...w.timeline].sort((a, b) => b.observedAtUtc.localeCompare(a.observedAtUtc)).slice(0, MAX_UPDATES).map((e) => ({
    key: `${e.status}:${e.observedAtUtc}`, title: e.label, route: '/leasing/application', status: `${w.propertyName ?? 'Your application'}, ${formatDay(e.observedAtUtc.slice(0, 10))}`,
  }))
}

export function partyUpdates(w: PartyWorkspace): Update[] {
  if (!w.hasPart || !w.stageLabel) return []
  return [{ key: 'party', title: w.propertyName ?? 'The application you were invited to', status: w.stageLabel, route: '/leasing/application' }]
}

export function prospectUpdates(p: ProspectData): Update[] {
  const h = p.handoff
  if (!h) return []
  return [{ key: h.id, title: `Your application for ${h.propertyName}`, status: `${h.statusLabel}, ${formatDay(h.updatedAtUtc.slice(0, 10))}`, route: '/leasing/apply/apply' }]
}

export function connectUpdates(d: ConnectAgreementsData): Update[] {
  return d.agreements.slice(0, MAX_UPDATES).map((a) => ({
    key: a.id, title: `${a.universityName} at ${a.propertyName}`, route: null, status: `${a.stateLabel}. Next review ${formatDay(a.nextReviewDate)}`,
  }))
}
