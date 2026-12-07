import { afterEach, describe, expect, it, vi } from 'vitest'
import { applyUpdate, clearUpdate, markUpdateReady, subscribeUpdate, updateReady } from './update'

afterEach(clearUpdate)

describe('update readiness', () => {
  it('is not ready until the service worker marks it', () => {
    expect(updateReady()).toBe(false)
    markUpdateReady(() => {})
    expect(updateReady()).toBe(true)
  })

  it('applies only when asked, and tells subscribers', () => {
    const apply = vi.fn()
    const seen = vi.fn()
    const off = subscribeUpdate(seen)
    markUpdateReady(apply)
    expect(apply).not.toHaveBeenCalled()
    expect(seen).toHaveBeenCalledTimes(1)
    applyUpdate()
    expect(apply).toHaveBeenCalledTimes(1)
    off()
    clearUpdate()
    expect(seen).toHaveBeenCalledTimes(1)
  })
})
