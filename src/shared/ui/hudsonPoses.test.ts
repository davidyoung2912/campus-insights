import { readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { COMPANION_POSES, HUDSON_FOR, OWL_FOR } from './companionPoses'
import { HUDSON_NON_POSES, HUDSON_POSES } from './hudsonPoses'
import { MASCOT_POSES } from './mascotPoses'

describe('Hudson poses', () => {
  it('lists exactly the pose WebP files in the assets folder', () => {
    const files = readdirSync(new URL('../../assets/hudson', import.meta.url)).filter((f) => f.endsWith('.webp')).map((f) => f.replace('.webp', '')).filter((f) => !HUDSON_NON_POSES.includes(f)).sort()
    expect(files).toEqual(Object.keys(HUDSON_POSES).sort())
  })
})

describe('companion poses', () => {
  it('maps every semantic pose to a Hudson pose and an owl pose that exist', () => {
    for (const pose of COMPANION_POSES) {
      expect(HUDSON_POSES, pose).toHaveProperty(HUDSON_FOR[pose])
      expect(MASCOT_POSES, pose).toHaveProperty(OWL_FOR[pose])
    }
  })
  it('lists each semantic pose once', () => {
    expect(new Set(COMPANION_POSES).size).toBe(COMPANION_POSES.length)
    expect(Object.keys(HUDSON_FOR).sort()).toEqual([...COMPANION_POSES].sort())
  })
})
