import { describe, expect, it } from 'vitest'
import type { CrewJobData } from '../../../shared/api/types'
import { checklistText, evidenceText, fieldTone, lineSchema, lineServerErrors, workButtonLabel } from './crewField'

const job = (o: Partial<CrewJobData>) => ({ state: 'ACCEPTED', canWork: true, fieldState: 'NOT_STARTED', ...o }) as CrewJobData

describe('crew field execution words', () => {
  it('colours each state of the visit', () => {
    expect((['NOT_STARTED', 'ARRIVED', 'BLOCKED', 'COMPLETED'] as const).map(fieldTone)).toEqual(['neutral', 'warn', 'bad', 'good'])
  })

  it('counts the checklist and the pictures', () => {
    expect(checklistText([{ done: true }, { done: false }, { done: false }])).toBe('1 of 3 done')
    expect(checklistText([{ done: true }, { done: true }])).toBe('All done')
    expect(evidenceText([{ added: false }, { added: false }])).toBe('None added yet')
    expect(evidenceText([{ added: true }, { added: false }])).toBe('1 of 2 added')
  })

  it('offers work only on an accepted job that is the person\'s to work', () => {
    expect(workButtonLabel(job({}))).toBe('Start work')
    expect(workButtonLabel(job({ fieldState: 'ARRIVED' }))).toBe('Open work')
    expect(workButtonLabel(job({ fieldState: 'BLOCKED' }))).toBe('Open work')
    expect(workButtonLabel(job({ fieldState: 'COMPLETED' }))).toBe('See what you sent')
    expect(workButtonLabel(job({ canWork: false }))).toBeNull()
    expect(workButtonLabel(job({ state: 'OFFERED' }))).toBeNull()
  })

  it('checks a line like the server does', () => {
    const ok = (v: { kind: string; itemCode: string; quantity: string }) => lineSchema.safeParse(v).success
    expect(ok({ kind: 'MATERIAL', itemCode: 'FILTER', quantity: '2' })).toBe(true)
    expect(ok({ kind: 'MATERIAL', itemCode: '', quantity: '2' })).toBe(false)
    expect(ok({ kind: 'MATERIAL', itemCode: 'FILTER', quantity: '1.5' })).toBe(false)
    expect(ok({ kind: 'MATERIAL', itemCode: 'FILTER', quantity: '100' })).toBe(false)
    expect(ok({ kind: 'LABOUR', itemCode: '', quantity: '1.25' })).toBe(true)
    expect(ok({ kind: 'LABOUR', itemCode: '', quantity: '0.1' })).toBe(false)
    expect(ok({ kind: 'LABOUR', itemCode: '', quantity: '12.25' })).toBe(false)
    expect(ok({ kind: 'LABOUR', itemCode: '', quantity: '' })).toBe(false)
  })

  it('reads the server\'s field errors', () => {
    expect(lineServerErrors({ quantity: ['Enter hours.'], other: ['x'] })).toEqual({ quantity: 'Enter hours.' })
    expect(lineServerErrors(undefined)).toEqual({})
  })
})
