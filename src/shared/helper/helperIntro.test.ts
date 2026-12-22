import { describe, expect, it } from 'vitest'
import { appTools } from '../tools/toolModel'
import { helperIntro, toolsIntro } from './helperIntro'

describe('the helper and Tools cards of the introductions', () => {
  it('names the app and every tool the drawer offers', () => {
    expect(helperIntro('Campus Crew', 'Hudson').join(' ')).toContain('Campus Crew')
    expect(helperIntro('Campus Crew', 'Hudson').join(' ')).not.toContain('Winston')
    expect(helperIntro('Campus Talent', 'Winston').join(' ')).not.toContain('Hudson')
    expect(toolsIntro(appTools().map((t) => t.title))[0]).toBe('Open Tools from the top bar (or press Alt+T) for the calculator and the term clock.')
  })
})
