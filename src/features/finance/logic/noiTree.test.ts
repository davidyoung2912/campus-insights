import { describe, expect, it } from 'vitest'
import type { NoiTreeNode } from '../../../shared/api/types'
import { childrenShown, noiEffect } from './noiTree'

const node = (level: string, children: NoiTreeNode[] = []): NoiTreeNode => ({ level, label: level, actual: 0, budget: 0, impact: 0, favorability: 'NEUTRAL', children, related: [] })

describe('the NOI tree', () => {
  it('words the effect on NOI', () => {
    expect([noiEffect('FAVORABLE'), noiEffect('UNFAVORABLE'), noiEffect('NEUTRAL')]).toEqual(['raised NOI', 'lowered NOI', 'no change'])
  })

  it('stops at a property that has one account', () => {
    expect(childrenShown(node('PROPERTY', [node('ACCOUNT')]))).toEqual([])
    expect(childrenShown(node('PROPERTY', [node('ACCOUNT'), node('ACCOUNT')]))).toHaveLength(2)
    expect(childrenShown(node('CATEGORY', [node('PROPERTY')]))).toHaveLength(1)
  })
})
