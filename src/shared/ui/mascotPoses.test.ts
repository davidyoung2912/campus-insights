import { readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MASCOT_POSES } from './mascotPoses'

describe('mascot poses', () => {
  it('lists exactly the WebP files in the assets folder', () => {
    const files = readdirSync(new URL('../../assets/mascot', import.meta.url)).filter((f) => f.endsWith('.webp')).map((f) => f.replace('.webp', '')).sort()
    expect(files).toEqual(Object.keys(MASCOT_POSES).sort())
  })
})
