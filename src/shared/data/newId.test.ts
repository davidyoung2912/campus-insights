import { afterEach, describe, expect, it, vi } from 'vitest'
import { newId } from './newId'

describe('newId', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('makes a different version 4 UUID each time', () => {
    const ids = Array.from({ length: 50 }, newId)
    for (const id of ids) expect(id).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/)
    expect(new Set(ids).size).toBe(ids.length)
  })

  it('works where crypto.randomUUID does not exist (plain http)', () => {
    const real = globalThis.crypto
    vi.stubGlobal('crypto', { getRandomValues: real.getRandomValues.bind(real) })
    expect(newId()).toHaveLength(36)
  })
})
