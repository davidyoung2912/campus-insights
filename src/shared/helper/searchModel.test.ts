import { describe, expect, it } from 'vitest'
import { searchPages } from './searchModel'
import type { HelpTopic } from './helpModel'

const topics: HelpTopic[] = [
  { id: 'pay', title: 'Pay', text: 'Pay what you owe.', route: '/x/pay' },
  { id: 'tour', title: 'Book a tour', text: 'Pick a free time.', route: '/x/tour', keywords: ['visit'] },
  { id: 'demo', title: 'About this demonstration', text: 'Every figure is fictional.' },
]

describe('sub-app search', () => {
  it('lists every page when empty, and never a topic with no page', () => {
    expect(searchPages('', topics).map((t) => t.id)).toEqual(['pay', 'tour'])
  })
  it('finds a page by its words or keywords', () => {
    expect(searchPages('visit', topics).map((t) => t.id)).toEqual(['tour'])
    expect(searchPages('pay', topics)[0]?.id).toBe('pay')
  })
  it('finds nothing for words no page has, and for a question that is too long', () => {
    expect(searchPages('zebra', topics)).toEqual([])
    expect(searchPages('x'.repeat(201), topics)).toEqual([])
  })
  it('does not find a topic without a page', () => {
    expect(searchPages('fictional', topics)).toEqual([])
  })
})
