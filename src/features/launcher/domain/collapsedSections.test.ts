import { describe, expect, it } from 'vitest'
import { COLLAPSED_SECTIONS_KEY, loadCollapsedSections, saveCollapsedSections } from './collapsedSections'

function memory(initial?: string) {
  const data = new Map<string, string>(initial === undefined ? [] : [[COLLAPSED_SECTIONS_KEY, initial]])
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => void data.set(k, v) }
}

describe('collapsed launcher sections', () => {
  it('starts with every section open', () => {
    expect(loadCollapsedSections(memory()).size).toBe(0)
    expect(loadCollapsedSections(null).size).toBe(0)
  })

  it('remembers the closed sections', () => {
    const store = memory()
    saveCollapsedSections(new Set(['team']), store)
    expect([...loadCollapsedSections(store)]).toEqual(['team'])
  })

  it('ignores anything that is not a list of names', () => {
    for (const bad of ['{', '{"a":1}', '"team"', 'null']) expect(loadCollapsedSections(memory(bad)).size).toBe(0)
    expect([...loadCollapsedSections(memory('["team",1,null]'))]).toEqual(['team'])
  })
})
