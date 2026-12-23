import { describe, expect, it } from 'vitest'
import { PAGE_TOOLS, calcTools, filterTools, groupTools, missingNeed, offeredTools, toolsFor, type Tool } from './toolModel'

const tool = (code: string, over: Partial<Tool> = {}): Tool => ({ code, title: code, summary: '', kind: 'CALC', permissions: [], personas: ['FINANCE'], pages: [], needs: [], ...over })

describe('offeredTools', () => {
  it('never offers a tool outside the permissions held', () => {
    const tools = [tool('a', { permissions: ['FINANCE.READ'] }), tool('b', { permissions: ['FINANCE.READ', 'OPERATIONS.READ'] }), tool('c')]
    expect(offeredTools(tools, ['FINANCE.READ']).map((t) => t.code)).toEqual(['a', 'c'])
    expect(offeredTools(tools, []).map((t) => t.code)).toEqual(['c'])
  })
  it('offers every everyday page instrument that needs no permission', () => {
    expect(offeredTools(PAGE_TOOLS, []).map((t) => t.code)).toContain('calc')
  })
})

describe('groupTools', () => {
  const tools = [tool('here', { pages: ['finance'] }), tool('pin'), tool('mine'), tool('any', { personas: 'any' }), tool('theirs', { personas: ['LEGAL'] })]
  it('lists each tool once, page first, and drops empty groups', () => {
    const groups = groupTools(tools, { pageKey: 'finance', persona: 'FINANCE', pinned: ['pin', 'here'] })
    expect(groups.map((g) => [g.key, g.tools.map((t) => t.code)])).toEqual([['page', ['here']], ['pinned', ['pin']], ['role', ['mine']], ['everyday', ['any']], ['other', ['theirs']]])
    expect(groupTools([tool('any', { personas: 'any' })], { persona: null }).map((g) => g.title)).toEqual(['Everyday'])
  })
})

describe('tools that follow the selection', () => {
  const none = { rows: false, row: false, ticking: false, history: false }
  const codes = (has: typeof none) => toolsFor(PAGE_TOOLS, has).filter((t) => t.follows).map((t) => t.code)
  it('are offered only where the page has what they work on', () => {
    expect(codes(none)).toEqual([])
    expect(codes({ ...none, rows: true })).toEqual(['row-brief', 'list-summary', 'chase-list', 'sort-day', 'draft-message', 'changed-since', 'question-owner'])
    expect(codes({ ...none, ticking: true, history: true })).toEqual(['row-history', 'ticked-rows'])
  })
  it('come with the row once one is selected', () => {
    const groups = groupTools(toolsFor(PAGE_TOOLS, { ...none, rows: true }), { persona: null, rowSelected: true })
    expect(groups.find((g) => g.key === 'subject')!.tools.map((t) => t.code)).toEqual(['row-brief', 'draft-message', 'question-owner'])
    expect(groups.find((g) => g.key === 'page')!.tools.map((t) => t.code)).toEqual(['list-summary', 'chase-list', 'sort-day', 'changed-since'])
  })
})

describe('a selected row', () => {
  const tools = [tool('here', { pages: ['finance'] }), tool('loan', { choices: ['loan'] }), tool('row', { subjects: ['loan'] }), tool('again')]
  it('brings the tools for it to the top, and lists recent ones once', () => {
    const groups = groupTools(tools, { pageKey: 'finance', persona: 'FINANCE', subject: 'loan', recent: ['again', 'here'] })
    expect(groups.map((g) => [g.title, g.tools.map((t) => t.code)])).toEqual([['For this row', ['loan', 'row']], ['On this page', ['here']], ['Recent', ['again']]])
  })
  it('finds a tool by what it does', () => {
    expect(filterTools([tool('deadlines'), tool('x')], 'due').map((t) => t.code)).toEqual(['deadlines'])
  })
})

describe('filterTools and needs', () => {
  it('matches every word against title and summary', () => {
    const tools = [tool('x', { title: 'Beds to target', summary: 'weeks left' })]
    expect(filterTools(tools, 'weeks beds')).toHaveLength(1)
    expect(filterTools(tools, 'beds rent')).toHaveLength(0)
    expect(filterTools(tools, '  ')).toHaveLength(1)
  })
  it('asks for what is missing', () => {
    expect(missingNeed(tool('x', { needs: ['property'] }), {})).toMatch(/property/)
    expect(missingNeed(tool('x', { needs: ['property'] }), { property: 'id' })).toBeNull()
  })
})

describe('calcTools', () => {
  it('takes a server tool as it is, still subject to the permissions held', () => {
    const [t] = calcTools([{ code: 'compare', title: 'Compare', summary: '', permissions: ['LEASING.READ'], personas: ['COO'], pages: ['performance'], inputs: [], minProperties: 2, maxProperties: 4 }])
    expect(t).toMatchObject({ kind: 'CALC', needs: [], minProperties: 2 })
    expect(offeredTools([t!], [])).toEqual([])
  })
})

describe('one tab of a page', () => {
  it('lists its tool under "On this page" only on that tab', () => {
    const t = { code: 'x', title: 'X', summary: '', kind: 'CALC', permissions: [], personas: [], pages: ['work:actions'], needs: [] } as const
    expect(groupTools([t], { pageKey: 'work', pageTab: 'actions', persona: null })[0]?.key).toBe('page')
    expect(groupTools([t], { pageKey: 'work', pageTab: 'cases', persona: null })[0]?.key).toBe('other')
  })
})
