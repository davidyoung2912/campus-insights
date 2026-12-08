import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { PROOF, REVIEW_CARDS, EVERYDAY_TOOLS, TOOL_SHELVES } from '../features/about/domain/latest'
import { PAGE_TOOLS } from '../shared/tools/toolModel'
import { KIND_LABEL } from '../shared/widgets/logic/chartViews'

/**
 * The About site quotes counts and names parts of the product. This reads the code they describe, so adding a tool, review, rule or chart view fails here until the
 * words catch up.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const reviews = [...read('server/CampusInsights.Api/Domain/ReviewCatalog.cs').matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => m[1]!)
const toolCatalogue = read('server/CampusInsights.Api/Domain/ToolCatalog.cs')
const rules = [...read('server/CampusInsights.Api/Domain/ExceptionRules.cs').matchAll(/public const string \w+ = "[A-Z0-9_]+_(?:BELOW|ABOVE|AT_LEAST|ABOVE_\d+)";/g)]
const proposals = read('server/CampusInsights.Api/Domain/WinstonProposals.cs')
// The prepared steps are the kinds from ANNOTATE to RECORD_MEETING; the ones before them only open a page.
const steps = [...proposals.slice(proposals.indexOf('"ANNOTATE"') - 60, proposals.indexOf('"RECORD_MEETING"') + 20).matchAll(/public const string \w+ = "[A-Z_]+";/g)]
const proof = (label: string) => Number(PROOF.find((p) => p.label === label)?.value)
const shelved = TOOL_SHELVES.flatMap((s) => s.tools)

describe('About site claims match the code', () => {
  it('describes every review', () => {
    expect(REVIEW_CARDS.map((r) => r.code).sort()).toEqual([...reviews].sort())
    expect(proof('working reviews')).toBe(reviews.length)
  })

  it('names every tool and counts them', () => {
    for (const name of shelved) expect(toolCatalogue, name).toContain(`"${name}"`)
    expect(EVERYDAY_TOOLS).toEqual(expect.arrayContaining(PAGE_TOOLS.map((t) => t.title)))
    expect(proof('tools beside the page')).toBe(EVERYDAY_TOOLS.length + shelved.length)
    expect(new Set(shelved).size).toBe(shelved.length)
  })

  it('counts the rule kinds, prepared steps and chart views', () => {
    expect(proof('kinds of warning rule')).toBe(rules.length)
    expect(proof('steps Winston can prepare')).toBe(steps.length)
    expect(proof('chart views')).toBe(Object.keys(KIND_LABEL).length)
  })
})
