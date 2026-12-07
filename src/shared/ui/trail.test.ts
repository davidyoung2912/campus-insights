import { describe, expect, it } from 'vitest'
import { canGoBack } from './trail'

describe('canGoBack', () => {
  it('is true only after a navigation inside the app', () => {
    expect(canGoBack({ idx: 2 })).toBe(true)
    expect(canGoBack({ idx: 0 })).toBe(false)
    expect(canGoBack(null)).toBe(false)
    expect(canGoBack({ idx: '1' })).toBe(false)
    expect(canGoBack('x')).toBe(false)
  })
})
