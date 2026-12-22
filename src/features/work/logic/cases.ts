/** Words and small rules for cases and blockers, framework-free. The server decides what is allowed. */
export const STAGES = [
  { code: 'SPOTTED', label: 'Spotted' },
  { code: 'DIAGNOSING', label: 'Diagnosing' },
  { code: 'DECIDING', label: 'Deciding' },
  { code: 'DOING', label: 'Doing' },
  { code: 'CHECKING', label: 'Checking' },
  { code: 'CLOSED', label: 'Closed' },
] as const

export const OUTCOMES = [
  { value: 'FIXED', label: 'Fixed' },
  { value: 'IMPROVED', label: 'Improved' },
  { value: 'NO_CHANGE', label: 'No change' },
  { value: 'NOT_A_PROBLEM', label: 'Not a problem' },
] as const

export const BLOCKER_KINDS = [
  { value: 'ACTION', label: 'Another action' },
  { value: 'APPROVAL', label: 'An approval' },
  { value: 'ANSWER', label: 'Someone’s answer' },
  { value: 'VENDOR_JOB', label: 'A vendor job' },
  { value: 'DATA_FEED', label: 'A data feed' },
  { value: 'OTHER', label: 'Something else' },
] as const

export const stageLabel = (code: string) => STAGES.find((s) => s.code === code)?.label ?? code
export const outcomeLabel = (code: string) => OUTCOMES.find((o) => o.value === code)?.label ?? code
export const blockerKindLabel = (code: string) => BLOCKER_KINDS.find((k) => k.value === code)?.label ?? code

/** From deciding on the case needs a cause or "unknown"; closing also needs an outcome. */
export const needsCause = (stage: string) => ['DECIDING', 'DOING', 'CHECKING', 'CLOSED'].includes(stage)

/** The timeline's kinds, as words, for its filter. */
const KINDS: Record<string, string> = { OPENED: 'Case', STAGE: 'Stage', LEAD: 'Lead', LINK: 'Records', PEOPLE: 'People', STANDS: 'Where it stands', BLOCKER: 'Blockers', ACTION: 'Actions', EXCEPTION: 'Exceptions' }
export const kindLabel = (code: string) => KINDS[code] ?? code

export function timelineKinds(entries: readonly { kind: string }[]): { value: string; label: string }[] {
  return [...new Set(entries.map((e) => e.kind))].map((value) => ({ value, label: kindLabel(value) }))
}

/** What a blocker waits on, in one line. */
export function waitingOn(b: { kind: string; onTitle?: string | null; onName?: string | null; note?: string | null }): string {
  const what = b.onTitle ?? blockerKindLabel(b.kind)
  return [what, b.onName ? `with ${b.onName}` : null, b.note].filter(Boolean).join(' · ')
}
