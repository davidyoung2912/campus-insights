import { describe, expect, it } from 'vitest'
import { nextPage } from '../../domain/path'
import { sitePath } from '../../domain/siteConfig'
import { LIVING_SITE, LIVING_SITE_PAGES, livingPageFor } from './content'
import { chosenLiving, chosenLivingState } from '../../../../shared/living/livingChosen'

describe('Campus Living About content', () => {
  it('starts with the overview and ends the menu on the tour page', () => {
    expect(LIVING_SITE_PAGES[0]?.path).toBe('')
    expect(livingPageFor('try')?.label).toBe('Try it')
    expect(LIVING_SITE.endPath).toBe('try')
  })
  it('walks the pages in order and ends on the tour', () => {
    expect(nextPage('', LIVING_SITE.pages, LIVING_SITE.endPath)?.path).toBe('intelligence')
    expect(nextPage('try', LIVING_SITE.pages, LIVING_SITE.endPath)).toBeNull()
    expect(nextPage('status', LIVING_SITE.pages, LIVING_SITE.endPath)?.path).toBe('try')
  })
  it('builds addresses under /living/about', () => {
    expect(sitePath(LIVING_SITE, '')).toBe('/living/about')
    expect(sitePath(LIVING_SITE, 'loop')).toBe('/living/about/loop')
  })
  it('accepts only a listed resident as the chosen one', () => {
    expect(chosenLiving(chosenLivingState('demo.living.daily'))?.name).toBe('Priya')
    expect(chosenLiving(chosenLivingState('demo.cfo'))).toBeNull()
    expect(chosenLiving(null)).toBeNull()
  })
})
