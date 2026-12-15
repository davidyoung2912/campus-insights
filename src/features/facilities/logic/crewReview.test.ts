import { describe, expect, it } from 'vitest'
import { checklistSummary, decisionLabel, decisionSchema, decisionServerErrors, decisionTone, hoursText, picturesText, placeText, queueSummary, reasonsFor, waitingText } from './crewReview'

const rework = [{ code: 'EVIDENCE', title: 'The pictures do not show the work' }]
const reject = [{ code: 'WRONG_WORK', title: 'This is not the work that was asked for' }]

describe('crew review words', () => {
  it('says how long a job has waited', () => {
    expect(waitingText(0)).toBe('Handed over today')
    expect(waitingText(1)).toBe('Waiting 1 day')
    expect(waitingText(4)).toBe('Waiting 4 days')
  })
  it('says what the vendor recorded', () => {
    expect(checklistSummary(5, 5)).toBe('All checklist items done')
    expect(checklistSummary(3, 5)).toBe('3 of 5 checklist items done')
    expect(hoursText(0)).toBe('No labour recorded')
    expect(hoursText(1)).toBe('1 hour')
    expect(hoursText(1.25)).toBe('1.25 hours')
    expect(picturesText([])).toBe('No pictures')
    expect(picturesText(['BEFORE_WIDE', 'AFTER_CLOSE'])).toBe('Before, wide view; After, close up')
  })
  it('names a decision and its tone', () => {
    expect(decisionLabel('REWORK')).toBe('Sent back for rework')
    expect(decisionLabel(null)).toBe('Not reviewed')
    expect(decisionTone('ACCEPTED')).toBe('good')
    expect(decisionTone('REJECTED')).toBe('bad')
    expect(decisionTone(undefined)).toBe('neutral')
  })
  it('names the place by property and unit code', () => {
    expect(placeText({ propertyName: 'Harborstone', unitCode: '2B' })).toBe('Harborstone, unit 2B')
    expect(placeText({ propertyName: 'Harborstone', unitCode: null })).toBe('Harborstone')
  })
  it('summarises the queue', () => {
    expect(queueSummary(0, 0, 0)).toBe('Nothing is waiting for your review.')
    expect(queueSummary(3, 1, 0)).toBe('3 waiting for review (1 late)')
    expect(queueSummary(2, 0, 1)).toBe('2 waiting for review · 1 sent back to the vendor')
  })
})

describe('decision form', () => {
  it('lists the reasons of the chosen decision only', () => {
    expect(reasonsFor('REWORK', rework, reject)).toBe(rework)
    expect(reasonsFor('REJECTED', rework, reject)).toBe(reject)
    expect(reasonsFor('ACCEPTED', rework, reject)).toEqual([])
  })
  it('needs a reason to send back or reject, never to accept', () => {
    expect(decisionSchema.safeParse({ decision: 'ACCEPTED', reasonCode: '' }).success).toBe(true)
    expect(decisionSchema.safeParse({ decision: 'REWORK', reasonCode: '' }).success).toBe(false)
    expect(decisionSchema.safeParse({ decision: 'REJECTED', reasonCode: 'WRONG_WORK' }).success).toBe(true)
    expect(decisionSchema.safeParse({ decision: 'MAYBE', reasonCode: '' }).success).toBe(false)
  })
  it('takes the first server message per field', () => {
    expect(decisionServerErrors({ reasonCode: ['Choose the reason.', 'x'], other: ['y'] })).toEqual({ reasonCode: 'Choose the reason.' })
    expect(decisionServerErrors(undefined)).toEqual({})
  })
})
