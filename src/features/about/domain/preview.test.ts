import { describe, expect, it } from 'vitest'
import { decide, EXCHANGES, STORY_STEPS } from './preview'

describe('About previews', () => {
  it('never lets the person who asked decide', () => {
    for (const choice of ['APPROVED', 'REJECTED'] as const) {
      expect(decide('asker', choice).decided).toBeNull()
      expect(decide('other', choice).decided).toBe(choice)
    }
  })

  it('labels every Winston line and never offers to approve', () => {
    for (const e of EXCHANGES) expect(e.answers.length, e.question).toBeGreaterThan(0)
    expect(EXCHANGES.find((e) => e.question.startsWith('Approve'))?.prepare).toBeUndefined()
  })

  it('tells the story in unique steps with something on screen', () => {
    expect(new Set(STORY_STEPS.map((s) => s.id)).size).toBe(STORY_STEPS.length)
    for (const s of STORY_STEPS) expect(s.screen.length, s.id).toBeGreaterThan(1)
  })
})
