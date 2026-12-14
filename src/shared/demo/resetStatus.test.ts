import { describe, expect, it } from 'vitest'
import type { DemoResetStatusData } from '../api/types'
import { DONE_NOTE_MINUTES, FULL_RESET_PHRASE, MYCROFT_RESET_PHRASE, mycroftResetSentence, phraseMatches, resetView, statusPollMs, stepLabel } from './resetStatus'

const base: DemoResetStatusData = { state: 'IDLE', enabled: true, maintenance: false, stepsDone: 0, stepsTotal: 0 }
const now = new Date('2026-12-14T12:00:00Z')

describe('resetView', () => {
  it('says nothing when nothing has run or the status is not known yet', () => {
    expect(resetView(undefined, now)).toBeNull()
    expect(resetView(base, now)).toBeNull()
  })

  it('shows the step, the file without its folder and a percentage while it runs', () => {
    const v = resetView({ ...base, state: 'RUNNING', maintenance: true, stepsDone: 2, stepsTotal: 4, currentStep: 'seed/01-synthetic-seed.sql' }, now)
    expect(v?.tone).toBe('warning')
    expect(v?.busy).toBe(true)
    expect(v?.percent).toBe(50)
    expect(v?.text).toContain('Step 3 of 4: 01-synthetic-seed.sql')
  })

  it('never reports a step past the last one', () => {
    expect(resetView({ ...base, state: 'RUNNING', stepsDone: 4, stepsTotal: 4 }, now)?.text).toContain('Step 4 of 4')
  })

  it('shows the failure the server wrote, as a danger message', () => {
    const v = resetView({ ...base, state: 'FAILED', failureText: 'The reset failed at 01-schema.sql. Run db/reset-db.ps1 to recover.' }, now)
    expect(v?.tone).toBe('danger')
    expect(v?.text).toContain('01-schema.sql')
    expect(v?.busy).toBe(false)
  })

  it('says it finished for a while, then goes quiet', () => {
    const done = (minutesAgo: number): DemoResetStatusData => ({ ...base, state: 'DONE', completedAtUtc: new Date(now.getTime() - minutesAgo * 60_000).toISOString() })
    expect(resetView(done(1), now)?.tone).toBe('success')
    expect(resetView(done(DONE_NOTE_MINUTES + 1), now)).toBeNull()
  })
})

describe('polling and phrases', () => {
  it('polls quickly while it runs and slowly or never otherwise', () => {
    expect(statusPollMs('RUNNING', false)).toBe(1500)
    expect(statusPollMs('IDLE', true)).toBe(20_000)
    expect(statusPollMs(undefined, true)).toBe(20_000)
    expect(statusPollMs('IDLE', false)).toBe(false)
  })

  it('matches the phrases the server wants, ignoring only surrounding spaces and not the case', () => {
    expect(phraseMatches(' RESET DEMONSTRATION ', FULL_RESET_PHRASE)).toBe(true)
    expect(phraseMatches('reset demonstration', FULL_RESET_PHRASE)).toBe(false)
    expect(phraseMatches('RESET DEMONSTRATION', MYCROFT_RESET_PHRASE)).toBe(false)
    expect(phraseMatches('', MYCROFT_RESET_PHRASE)).toBe(false)
  })

  it('names a step without its folder', () => {
    expect(stepLabel('seed/13-mycroft.sql')).toBe('13-mycroft.sql')
    expect(stepLabel('01-schema.sql')).toBe('01-schema.sql')
    expect(stepLabel(null)).toBe('')
  })

  it('describes what the Mycroft reset did, singular and plural, and what it could not do', () => {
    expect(mycroftResetSentence({ runsRecovered: 1, runsNotRecovered: 0, findingsCleared: 1, eventsCleared: 1, rulesQueued: 1 })).toBe(
      '1 simulator run was undone, 1 finding was cleared, 1 captured event was cleared. 1 rule will take a fresh baseline on the next scan.')
    const s = mycroftResetSentence({ runsRecovered: 0, runsNotRecovered: 2, findingsCleared: 3, eventsCleared: 1200, rulesQueued: 6 })
    expect(s).toContain('1,200 captured events were cleared')
    expect(s).toContain('2 runs could not be undone')
  })
})
