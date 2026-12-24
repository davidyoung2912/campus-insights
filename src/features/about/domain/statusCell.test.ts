import { describe, expect, it } from 'vitest'
import { statusCell } from './statusCell'

describe('status cells', () => {
  it('labels a status word in a status column', () => {
    expect(statusCell('Status', 'Not planned')).toEqual({ word: 'Not planned', rest: '' })
    expect(statusCell('Does it reach the model?', 'Yes, for that request')).toEqual({ word: 'Yes, for that request', rest: '' })
  })
  it('keeps the explanation after the colon', () => {
    expect(statusCell('Today', 'Partly built: snapshots exist')).toEqual({ word: 'Partly built', rest: 'Snapshots exist' })
  })
  it('leaves other columns and ordinary words alone', () => {
    expect(statusCell('Who', 'Yes')).toBeNull()
    expect(statusCell('Today', 'A documented dictionary')).toBeNull()
  })
})
