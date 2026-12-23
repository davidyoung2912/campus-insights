import { describe, expect, it } from 'vitest'
import { PICTURE_SAMPLES } from './pictureSamples'
import { PICTURE_KINDS, shouldDraw } from './model'

describe('About picture examples', () => {
  it('has a sample that draws for every flat picture', () => {
    for (const kind of PICTURE_KINDS) {
      const data = PICTURE_SAMPLES.find((d) => d.kind === kind)
      expect(data && shouldDraw(data), kind).toBe(true)
    }
  })
})
