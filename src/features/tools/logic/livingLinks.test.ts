import { describe, expect, it } from 'vitest'
import type { LivingTabData } from '../../../shared/api/types'
import { livingToolLink } from './livingLinks'

const tabs = [{ key: 'daily-pay', label: 'Pay', route: '/living/daily/pay', area: 'gold', pages: [{ key: 'balance', label: 'Balance and ledger', route: '/living/daily/pay', availability: 'LIVE' }] }] as LivingTabData[]

describe('where a resident tool leads', () => {
  it('links to a page in the current phase, by its tab name when it is the landing page', () => {
    expect(livingToolLink('living-due-by', tabs)).toEqual({ route: '/living/daily/pay', label: 'Pay' })
  })

  it('offers nothing for a page of another phase', () => {
    expect(livingToolLink('living-find-slot', tabs)).toBeNull()
  })
})
