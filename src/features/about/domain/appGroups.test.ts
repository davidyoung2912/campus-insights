import { describe, expect, it } from 'vitest'
import { CHOOSE_ORDER, PRODUCT_IDS } from '../../../shared/product/product'
import { appByName, bySection, sectionSlug } from './appGroups'
import { APP_INTELLIGENCE } from './intelligence'
import { PLATFORM_APPS } from './architecture'
import { ECOSYSTEM } from './ecosystem'

describe('app lists on the About sites', () => {
  it('groups all eleven apps in the choose-your-app order', () => {
    expect(PRODUCT_IDS).toHaveLength(11)
    expect(bySection(PRODUCT_IDS, (id) => id).flatMap((g) => g.items)).toEqual(CHOOSE_ORDER)
  })
  it('lists every app in every full list', () => {
    const lists = [ECOSYSTEM.map((a) => a.id), APP_INTELLIGENCE.map((a) => appByName(a.app)), PLATFORM_APPS.rows.map((r) => appByName(r[0]!))]
    for (const ids of lists) expect(bySection(ids, (id) => id).flatMap((g) => g.items)).toEqual(CHOOSE_ORDER)
  })
  it('names a section the way the sub-page bar does', () => {
    expect(sectionSlug('Residents & Families')).toBe('residents-families')
  })
})
