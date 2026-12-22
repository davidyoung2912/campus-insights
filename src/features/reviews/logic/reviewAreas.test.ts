import { describe, expect, it } from 'vitest'
import { reviewGroups } from './reviewAreas'

const item = (reviewCode: string, title: string) => ({ reviewCode, title, subtitle: '' })
const all = [item('risk', 'Risk and insurance'), item('leads', 'Lead desk'), item('new-one', 'Something new')]

describe('review areas', () => {
  it('groups by area and keeps an unplaced review', () => {
    expect(reviewGroups(all, '').map((g) => [g.title, g.reviews.map((r) => r.reviewCode)])).toEqual([
      ['Leasing and market', ['leads']], ['People and risk', ['risk']], ['Other', ['new-one']],
    ])
  })
  it('keeps only what matches every word, and drops empty areas', () => {
    expect(reviewGroups(all, ' insur RISK ').map((g) => g.title)).toEqual(['People and risk'])
    expect(reviewGroups(all, 'nothing')).toEqual([])
  })
})
