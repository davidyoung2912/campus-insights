import { describe, expect, it } from 'vitest'
import type { LeasingAnswerData } from '../../../shared/api/types'
import { ASK_LIVE_PAGES, answerCount, EMPTY_QUESTION, filterAnswers, nextPageRoute, questionSchema, serverQuestionErrors } from './leasingAsk'
import { isLivePage } from './familyTasks'

const a = (code: string, topic: string, question: string, answer: string): LeasingAnswerData => ({ code, topic, topicLabel: topic, question, answer, nextPage: null })
const list = [a('A', 'RENT', 'How is rent shown?', 'Per bed per month.'), a('B', 'TOURS', 'Can I visit?', 'Ask a person about visiting.'), a('C', 'RENT', 'What will I pay in total?', 'A person can tell you.')]
const valid = { ...EMPTY_QUESTION, topic: 'RENT', givenName: 'Dana', email: 'dana@example.com', consent: true }

describe('filterAnswers', () => {
  it('keeps a topic and needs every typed word', () => {
    expect(filterAnswers(list, { topic: 'RENT', text: '' }).map((x) => x.code)).toEqual(['A', 'C'])
    expect(filterAnswers(list, { topic: '', text: 'per month' }).map((x) => x.code)).toEqual(['A'])
    expect(filterAnswers(list, { topic: 'TOURS', text: 'rent' })).toEqual([])
  })
  it('says what to do when nothing matches', () => {
    expect(answerCount(0)).toContain('Ask a person')
    expect(answerCount(1)).toBe('1 answer')
  })
})

describe('nextPageRoute', () => {
  it('turns a page name into a route and ignores anything else', () => {
    expect(nextPageRoute('tour')).toBe('/leasing/tour')
    expect(nextPageRoute('https://elsewhere.example')).toBeNull()
    expect(nextPageRoute(null)).toBeNull()
  })
})

describe('questionSchema', () => {
  it('accepts a complete question and needs a topic, a name, an email and consent', () => {
    expect(questionSchema.safeParse(valid).success).toBe(true)
    expect(questionSchema.safeParse({ ...valid, topic: '' }).success).toBe(false)
    expect(questionSchema.safeParse({ ...valid, consent: false }).success).toBe(false)
    expect(questionSchema.safeParse({ ...valid, email: 'nope' }).success).toBe(false)
  })
  it('keeps the note short and free of an email address', () => {
    expect(questionSchema.safeParse({ ...valid, note: 'x'.repeat(301) }).success).toBe(false)
    expect(questionSchema.safeParse({ ...valid, note: 'write to me at dana@example.com' }).success).toBe(false)
    expect(questionSchema.safeParse({ ...valid, note: 'Is there a quiet floor?' }).success).toBe(true)
  })
  it('needs a number when a call is chosen', () => {
    expect(questionSchema.safeParse({ ...valid, followUp: 'PHONE' }).success).toBe(false)
    expect(questionSchema.safeParse({ ...valid, followUp: 'PHONE', phone: '+1 (555) 010-2030' }).success).toBe(true)
  })
})

describe('server messages and live pages', () => {
  it('takes the first message per known field', () => {
    expect(serverQuestionErrors({ topic: ['Choose'], other: ['x'] })).toEqual({ topic: 'Choose' })
  })
  it('lists the Ask pages as live', () => {
    for (const id of ASK_LIVE_PAGES) { const [app, tab, page] = id.split('/'); expect(isLivePage(app!, tab!, page!)).toBe(true) }
  })
})
