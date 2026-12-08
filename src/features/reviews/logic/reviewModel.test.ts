import { describe, expect, it } from 'vitest'
import type { ReviewAction } from '../../../shared/api/types'
import { actionRequest, incomplete, startValues } from './reviewModel'

const action: ReviewAction = {
  actionCode: 'request-purchase',
  label: 'Request a purchase',
  fields: [
    { key: 'propertyId', label: 'Property', type: 'CHOICE', required: true, options: [{ value: 'a', label: 'A' }] },
    { key: 'title', label: 'What', type: 'TEXT', required: true },
    { key: 'note', label: 'Note', type: 'TEXT', required: false },
  ],
}

describe('review forms', () => {
  it('fills in a choice with only one answer', () => {
    expect(startValues(action)).toEqual({ propertyId: 'a', title: '', note: '' })
  })

  it('waits for required fields only', () => {
    expect(incomplete(action, { propertyId: 'a', title: ' ' })).toBe(true)
    expect(incomplete(action, { propertyId: 'a', title: 'Readers' })).toBe(false)
  })

  it('sends only what was filled in', () => {
    expect(actionRequest(undefined, 'CON-1', { title: ' Readers ', note: '' })).toEqual({ propertyId: undefined, rowRef: 'CON-1', values: { title: 'Readers' } })
  })
})
