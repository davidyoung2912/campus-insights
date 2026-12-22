import { describe, expect, it } from 'vitest'
import { EXPANDED_GROUPS_KEY, loadExpandedGroups, saveExpandedGroups } from './expandedGroups'

const store = (start?: string) => {
  const data = new Map<string, string>(start === undefined ? [] : [[EXPANDED_GROUPS_KEY, start]])
  return { getItem: (k: string) => data.get(k) ?? null, setItem: (k: string, v: string) => void data.set(k, v) }
}

describe('expanded sign-in groups', () => {
  it('starts with every group closed', () => {
    expect(loadExpandedGroups('insights', store())).toEqual([])
    expect(loadExpandedGroups('insights', null)).toEqual([])
  })
  it('keeps each page’s open groups apart', () => {
    const s = store()
    saveExpandedGroups('insights', ['Finance'], s)
    saveExpandedGroups('living', ['residents'], s)
    expect(loadExpandedGroups('insights', s)).toEqual(['Finance'])
    expect(loadExpandedGroups('living', s)).toEqual(['residents'])
    saveExpandedGroups('insights', [], s)
    expect(loadExpandedGroups('insights', s)).toEqual([])
  })
  it('ignores a value that is not what it wrote', () => {
    for (const bad of ['nonsense', '[]', 'null', '{"insights":"Finance"}', '{"insights":[1]}']) expect(loadExpandedGroups('insights', store(bad)), bad).toEqual([])
  })
})
