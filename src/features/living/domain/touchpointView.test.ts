import { describe, expect, it } from 'vitest'
import { bellLabel, countBadge, duePhrase, hourLabel, isOverdue, kindOf, KIND_LABELS, KINDS, minutesToTime, reasonProblem, STATUS_LABELS, statusTone, timeToMinutes, viewOf, waitingLine } from './touchpointView'

describe('due phrases', () => {
  it('speaks of days to go and days overdue', () => {
    expect(duePhrase(null)).toBeNull()
    expect(duePhrase(undefined)).toBeNull()
    expect(duePhrase(0)).toBe('Due today')
    expect(duePhrase(1)).toBe('Due tomorrow')
    expect(duePhrase(5)).toBe('Due in 5 days')
    expect(duePhrase(-1)).toBe('1 day overdue')
    expect(duePhrase(-3)).toBe('3 days overdue')
  })
  it('calls only an unanswered, past-due item overdue', () => {
    expect(isOverdue({ needsYou: true, daysToDue: -1 })).toBe(true)
    expect(isOverdue({ needsYou: true, daysToDue: 0 })).toBe(false)
    expect(isOverdue({ needsYou: false, daysToDue: -4 })).toBe(false)
    expect(isOverdue({ needsYou: true, daysToDue: null })).toBe(false)
  })
})

describe('words', () => {
  it('names every kind and every status the server has', () => {
    expect(Object.keys(KIND_LABELS).sort()).toEqual(['ACKNOWLEDGEMENT', 'NOTICE', 'PULSE', 'REQUEST', 'STATUS_UPDATE'])
    expect(Object.keys(STATUS_LABELS)).toHaveLength(12)
  })
  it('never uses the words the other product uses', () => {
    const text = [...Object.values(KIND_LABELS), ...Object.values(STATUS_LABELS)].join(' ')
    expect(text).not.toMatch(/portfolio|KPI|NOI|Mycroft|Winston|exception/i)
  })
  it('gives each status a tone', () => {
    expect(statusTone('DELIVERED')).toBe('info')
    expect(statusTone('ACKNOWLEDGED')).toBe('good')
    expect(statusTone('DISPUTED')).toBe('watch')
    expect(statusTone('EXPIRED')).toBe('bad')
    expect(statusTone('CLOSED')).toBe('neutral')
    expect(statusTone('SOMETHING_NEW')).toBe('neutral')
  })
  it('reads a view or kind from an address and falls back to the default', () => {
    expect(viewOf('done')).toBe('done')
    expect(viewOf('nope')).toBe('needs-you')
    expect(viewOf(null)).toBe('needs-you')
    expect(kindOf('REQUEST')).toBe('REQUEST')
    expect(kindOf('nope')).toBe('')
    expect(KINDS.map((k) => k.value).filter(Boolean).sort()).toEqual(Object.keys(KIND_LABELS).sort())
  })
})

describe('the bell', () => {
  it('shows nothing at zero and caps at 9+', () => {
    expect(countBadge(0)).toBe('')
    expect(countBadge(4)).toBe('4')
    expect(countBadge(9)).toBe('9')
    expect(countBadge(10)).toBe('9+')
  })
  it('says what it holds', () => {
    expect(bellLabel(0, 0)).toBe('Updates')
    expect(bellLabel(4, 3)).toBe('Updates: 4 unopened, 3 need you')
    expect(bellLabel(0, 1)).toBe('Updates: 1 needs you')
  })
  it('says how many things wait', () => {
    expect(waitingLine(0)).toBe('Nothing needs you right now.')
    expect(waitingLine(1)).toBe('1 thing needs you.')
    expect(waitingLine(3)).toBe('3 things need you.')
  })
})

describe('reasons and times', () => {
  it('needs three to five hundred characters, ignoring surrounding space', () => {
    expect(reasonProblem('  no ')).not.toBeNull()
    expect(reasonProblem('The stain was there.')).toBeNull()
    expect(reasonProblem('x'.repeat(501))).not.toBeNull()
    expect(reasonProblem('x'.repeat(500))).toBeNull()
  })
  it('converts minutes after midnight and back', () => {
    expect(minutesToTime(0)).toBe('00:00')
    expect(minutesToTime(1320)).toBe('22:00')
    expect(minutesToTime(7 * 60 + 5)).toBe('07:05')
    expect(timeToMinutes('22:00')).toBe(1320)
    expect(timeToMinutes('7:05')).toBe(425)
    expect(timeToMinutes('24:00')).toBeNull()
    expect(timeToMinutes('nope')).toBeNull()
    expect(hourLabel(9)).toBe('09:00')
  })
})
