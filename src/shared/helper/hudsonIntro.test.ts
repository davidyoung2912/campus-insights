import { describe, expect, it } from 'vitest'
import { appTools } from '../tools/toolModel'
import { hudsonIntro, toolsIntro } from './hudsonIntro'

describe('the Hudson and Tools cards of the introductions', () => {
  it('names the app and every tool the drawer offers', () => {
    expect(hudsonIntro('Campus Crew').join(' ')).toContain('Campus Crew')
    expect(toolsIntro(appTools().map((t) => t.title))[0]).toBe('Open Tools from the top bar (or press Alt+T) for the calculator and the term clock.')
  })
})
