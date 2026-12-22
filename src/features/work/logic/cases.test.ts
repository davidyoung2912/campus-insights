import { describe, expect, it } from 'vitest'
import { needsCause, stageLabel, timelineKinds, waitingOn } from './cases'

describe('cases', () => {
  it('asks for a cause from deciding on', () => {
    expect([needsCause('DIAGNOSING'), needsCause('DECIDING'), needsCause('CLOSED')]).toEqual([false, true, true])
  })

  it('names stages and each timeline kind once', () => {
    expect(stageLabel('CHECKING')).toBe('Checking')
    expect(timelineKinds([{ kind: 'LINK' }, { kind: 'ACTION' }, { kind: 'LINK' }])).toEqual([{ value: 'LINK', label: 'Records' }, { value: 'ACTION', label: 'Actions' }])
  })

  it('says what a blocker waits on', () => {
    expect(waitingOn({ kind: 'ANSWER', onName: 'Sam', note: 'A delivery date' })).toBe('Someone’s answer · with Sam · A delivery date')
    expect(waitingOn({ kind: 'ACTION', onTitle: 'Order flooring' })).toBe('Order flooring')
  })
})
