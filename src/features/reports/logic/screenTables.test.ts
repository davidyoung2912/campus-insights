import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { SCREEN_TABLES } from './screenTables'

describe('report choices over screen tables', () => {
  const rules = readFileSync('server/CampusInsights.Api/Domain/ExportRules.cs', 'utf8')
  it('each one is a server export entry', () => {
    for (const t of SCREEN_TABLES) expect(rules).toContain(t.widget === 'exception-rules' ? 'ExceptionRules = "exception-rules"' : t.widget[0]!.toUpperCase() + t.widget.slice(1) + ' = "' + t.widget + '"')
  })
  it('never lists access or notice tables, and every one needs export', () => {
    for (const t of SCREEN_TABLES) { expect(t.id).not.toMatch(/access|notice/); expect(t.needs).toContain('REPORTS.EXPORT') }
  })
})
