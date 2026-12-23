import { describe, expect, it } from 'vitest'
import { CHART_SVG_CLASSES, pictureSize } from './chartPicture'

const sources = Object.values(import.meta.glob<string>('../ui/*.tsx', { query: '?raw', import: 'default', eager: true })).join('\n')
/** SVGs that are one mark among many, so never the picture of a chart. */
const PARTS = ['kpi__spark', 'kpi__bullet', 'bullet__svg', 'spans__svg', 'multiples__svg']

describe('chart picture', () => {
  it('knows every drawing in the widgets as a whole chart or a part of one', () => {
    const drawn = [...sources.matchAll(/<svg\b[^>]*?className="([\w-]+)/g)].map((m) => m[1]!)
    expect(drawn.length).toBeGreaterThan(0)
    expect(drawn.filter((c) => !(CHART_SVG_CLASSES as readonly string[]).includes(c) && !PARTS.includes(c))).toEqual([])
  })

  it('enlarges a narrow drawing and leaves a wide one as it is', () => {
    expect(pictureSize(244, 244)).toEqual({ width: 640, height: 640 })
    expect(pictureSize(640, 280)).toEqual({ width: 640, height: 280 })
    expect(pictureSize(900, 300)).toEqual({ width: 900, height: 300 })
  })
})
