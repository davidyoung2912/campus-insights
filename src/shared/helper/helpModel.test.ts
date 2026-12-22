import { describe, expect, it } from 'vitest'
import { answerFor, questionProblem, words, type HelpTopic } from './helpModel'

const topics: HelpTopic[] = [
  { id: 'pay', title: 'Paying a charge', text: 'You can pay what you owe on the Pay page. Nothing is really paid.', route: '/x/pay' },
  { id: 'tour', title: 'Booking a tour', text: 'Pick a free time and keep your reference.', keywords: ['visit'] },
  { id: 'demo', title: 'About this demonstration', text: 'Every person and figure is fictional.' },
]

describe('helper help', () => {
  it('finds the topic whose words match, best first', () => {
    expect(answerFor('How do I pay?', topics).matches[0]?.id).toBe('pay')
    expect(answerFor('can I visit', topics).matches.map((t) => t.id)).toEqual(['tour'])
  })
  it('ignores filler and plural endings', () => {
    expect(words('What are the charges?')).toEqual(['charge'])
    expect(answerFor('charges', topics).matches[0]?.id).toBe('pay')
  })
  it('says nothing matches rather than guessing', () => {
    expect(answerFor('zebra migration', topics).matches).toEqual([])
    expect(answerFor('what is the', topics).matches).toEqual([])
  })
  it('limits the matches', () => {
    expect(answerFor('pay tour demonstration person page', topics, 2).matches.length).toBeLessThanOrEqual(2)
  })
  it('checks the question', () => {
    expect(questionProblem('  ')).not.toBeNull()
    expect(questionProblem('x'.repeat(201))).not.toBeNull()
    expect(questionProblem('Where is my parcel?')).toBeNull()
  })
})
