import { describe, expect, it } from 'vitest'
import { findQuestions, QUESTIONS } from './questions'

const pages = [{ key: 'report', route: '/living/daily/fix/report' }]

describe('guided question finder', () => {
  it('links a page the stage has and names a person when it does not', () => {
    const [broken, track] = findQuestions('', pages)
    expect(broken?.route).toBe('/living/daily/fix/report')
    expect(track?.route).toBeUndefined()
    expect(track?.text).toContain('Ask the front desk.')
  })
  it('finds by the words typed', () => {
    expect(findQuestions('parcel damaged', pages).map((q) => q.id)).toContain('q-parcel')
  })
  it('has one answer per id', () => {
    expect(new Set(QUESTIONS.map((q) => q.id)).size).toBe(QUESTIONS.length)
  })
})
