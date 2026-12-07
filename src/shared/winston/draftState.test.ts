import { describe, expect, it } from 'vitest'
import { readDraftException } from './draftState'

const id = '11111111-2222-3333-4444-555555555555'

describe('readDraftException', () => {
  it('reads a valid hand-over', () => {
    expect(readDraftException({ draftException: { exceptionId: id, propertyId: id, title: '  Low pace  ' } })).toEqual({ exceptionId: id, propertyId: id, title: 'Low pace' })
  })
  it('drops an invalid property id but keeps the rest', () => {
    expect(readDraftException({ draftException: { exceptionId: id, propertyId: 'x', title: 't' } })).toEqual({ exceptionId: id, title: 't' })
  })
  it('refuses anything that is not a public id and a title', () => {
    expect(readDraftException(null)).toBeUndefined()
    expect(readDraftException({ draftException: { exceptionId: '12', title: 't' } })).toBeUndefined()
    expect(readDraftException({ draftException: { exceptionId: id, title: ' ' } })).toBeUndefined()
    expect(readDraftException({ draftException: 'x' })).toBeUndefined()
  })
})
