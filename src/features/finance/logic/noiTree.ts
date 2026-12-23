import type { NoiTreeNode } from '../../../shared/api/types'

/** The effect on NOI in words, so direction never depends on a sign or a colour. */
export const noiEffect = (favorability: string): string => (favorability === 'FAVORABLE' ? 'raised NOI' : favorability === 'UNFAVORABLE' ? 'lowered NOI' : 'no change')

/** A property with one account says nothing more one level down, so it is read as a leaf. */
export const childrenShown = (node: NoiTreeNode): NoiTreeNode[] => (node.level === 'PROPERTY' && node.children.length < 2 ? [] : node.children)
