import type { DemoResetStatusData, MycroftResetResult } from '../api/types'

/** The words a person types to confirm each reset. The server checks them again (DemoResetRules.cs); they are here so the button can stay off until they are right. */
export const FULL_RESET_PHRASE = 'RESET DEMONSTRATION'
export const MYCROFT_RESET_PHRASE = 'RESET MYCROFT'

/** A finished reset is worth saying on the sign-in page for this long, then the page is quiet again. */
export const DONE_NOTE_MINUTES = 10

export type ResetTone = 'info' | 'success' | 'warning' | 'danger'

export interface ResetView {
  tone: ResetTone
  title: string
  text: string
  /** Whole-number progress while it runs, otherwise null. */
  percent: number | null
  busy: boolean
}

/** A script path as a person reads it: "seed/01-synthetic-seed.sql" becomes "01-synthetic-seed.sql". */
export const stepLabel = (file: string | null | undefined): string => (file ? file.split('/').pop() ?? file : '')

/** What to show for a reset's status. Null when there is nothing to say (nothing has run, or it finished long ago). */
export function resetView(s: DemoResetStatusData | undefined, now: Date = new Date()): ResetView | null {
  if (!s) return null
  if (s.state === 'RUNNING') {
    const step = Math.min(s.stepsDone + 1, Math.max(s.stepsTotal, 1))
    const percent = s.stepsTotal > 0 ? Math.round((s.stepsDone / s.stepsTotal) * 100) : 0
    return {
      tone: 'warning',
      title: 'The demonstration data is being rebuilt',
      text: `Step ${step} of ${s.stepsTotal}${s.currentStep ? ': ' + stepLabel(s.currentStep) : ''}. Sign-in and every page are unavailable until it ends, which can take a few minutes.`,
      percent,
      busy: true,
    }
  }
  if (s.state === 'FAILED') {
    return { tone: 'danger', title: 'The demonstration reset failed', text: s.failureText ?? 'Run db/reset-db.ps1 to recover.', percent: null, busy: false }
  }
  if (s.state === 'DONE') {
    const ended = s.completedAtUtc ? new Date(s.completedAtUtc).getTime() : NaN
    if (Number.isNaN(ended) || now.getTime() - ended > DONE_NOTE_MINUTES * 60_000) return null
    return { tone: 'success', title: 'The demonstration data was rebuilt', text: 'Every session ended with it. Sign in again with a demonstration account.', percent: null, busy: false }
  }
  return null
}

/** How often to ask again: quickly while it runs, slowly on a page that only wants to notice one starting, never when nobody is looking. */
export function statusPollMs(state: string | undefined, watching: boolean): number | false {
  if (state === 'RUNNING') return 1500
  return watching ? 20_000 : false
}

/** One sentence for what the Mycroft-only reset did. */
export function mycroftResetSentence(r: MycroftResetResult): string {
  const plural = (n: number, one: string, many: string) => `${n.toLocaleString('en-US')} ${n === 1 ? one : many}`
  const parts = [
    plural(r.runsRecovered, 'simulator run was undone', 'simulator runs were undone'),
    plural(r.findingsCleared, 'finding was cleared', 'findings were cleared'),
    plural(r.eventsCleared, 'captured event was cleared', 'captured events were cleared'),
  ]
  const tail = r.runsNotRecovered > 0 ? ` ${plural(r.runsNotRecovered, 'run could not be undone and was left as it is', 'runs could not be undone and were left as they are')}.` : ''
  return `${parts.join(', ')}. ${plural(r.rulesQueued, 'rule', 'rules')} will take a fresh baseline on the next scan.${tail}`
}

/** True when the typed text confirms (the server trims; so does this). */
export const phraseMatches = (typed: string, phrase: string): boolean => typed.trim() === phrase
