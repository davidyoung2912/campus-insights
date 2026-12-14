import { readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MYCROFT_POSES } from './mycroftPoses'

describe('Mycroft pictures', () => {
  it('lists exactly the WebP files in the assets folder', () => {
    const files = readdirSync(new URL('../../assets/mycroft', import.meta.url)).filter((f) => f.endsWith('.webp')).map((f) => f.replace('.webp', '')).sort()
    expect(files).toEqual(Object.keys(MYCROFT_POSES).sort())
  })
  it('says when each one suits', () => {
    for (const [pose, use] of Object.entries(MYCROFT_POSES)) expect(use.length, pose).toBeGreaterThan(20)
  })
})
