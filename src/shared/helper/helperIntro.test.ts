import { describe, expect, it } from 'vitest'
import { helperIntro, toolsIntro } from './helperIntro'

describe('the helper and Tools cards of the introductions', () => {
  it('names the app and what the drawer offers', () => {
    expect(helperIntro('Campus Crew', 'Hudson').join(' ')).toContain('Campus Crew')
    expect(helperIntro('Campus Crew', 'Hudson').join(' ')).not.toContain('Winston')
    expect(helperIntro('Campus Talent', 'Winston').join(' ')).not.toContain('Hudson')
    expect(toolsIntro[0]).toContain('the calculator, the term clock and tools that work on a list')
  })
})
