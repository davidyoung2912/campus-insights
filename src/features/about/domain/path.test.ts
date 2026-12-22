import { describe, expect, it } from 'vitest'
import { SITE_PAGES } from './content'
import { nextPage, tabAfter, TRACK_OF, TRACKS } from './path'
import { MORE_TOUR } from './sections'

describe('About reading path', () => {
  it('wraps tab keys and ignores others', () => {
    expect(tabAfter(2, 'ArrowRight', 3)).toBe(0)
    expect(tabAfter(0, 'ArrowLeft', 3)).toBe(2)
    expect(tabAfter(1, 'Home', 3)).toBe(0)
    expect(tabAfter(1, 'End', 3)).toBe(2)
    expect(tabAfter(1, 'a', 3)).toBeNull()
  })

  it('leads every page but the demo somewhere, and the technical pages back to it', () => {
    for (const p of SITE_PAGES) expect(nextPage(p.path) === null, p.path).toBe(p.path === 'demo')
    expect(nextPage('')?.path).toBe('intelligence')
    expect(nextPage('status')?.path).toBe('demo')
  })

  it('puts every further tour stop in a track, leaving no track empty', () => {
    for (const s of MORE_TOUR) expect(TRACK_OF[s.username], s.username).toBeTruthy()
    for (const t of TRACKS) expect(MORE_TOUR.some((s) => TRACK_OF[s.username] === t), t).toBe(true)
  })
})
