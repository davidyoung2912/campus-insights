import { describe, expect, it } from 'vitest'
import { activityLine } from './collaborationModel'

describe('activity line', () => {
  it('says who did what, with the detail when there is one', () => {
    expect(activityLine({ atUtc: '', byName: 'Sam', activityCode: 'CHECKLIST_DONE', detail: 'Call the vendor' })).toBe('Sam ticked a step: Call the vendor')
    expect(activityLine({ atUtc: '', byName: 'Sam', activityCode: 'SOMETHING_NEW' })).toBe('Sam something new')
  })
})
