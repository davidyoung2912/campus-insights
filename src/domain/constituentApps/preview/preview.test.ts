import { describe, expect, it } from 'vitest'
import { previewApp } from './apps'
import { PREVIEW_PERSONAS, PREVIEW_PRODUCT_IDS, previewPersonas } from './personas'

describe('preview personas', () => {
  it('adds every persona of the catalogue that has no account', () => {
    expect(PREVIEW_PRODUCT_IDS.map((id) => previewPersonas(id).length)).toEqual([4, 2, 3, 6, 5])
    expect(new Set(PREVIEW_PERSONAS.map((p) => p.code)).size).toBe(PREVIEW_PERSONAS.length)
  })
  it('puts each persona\'s twelve features in its menu, once each', () => {
    for (const p of PREVIEW_PERSONAS) {
      const app = previewApp(p)
      const pages = app.tabs.slice(1, -1).flatMap((t) => t.pages)
      expect(new Set(pages.map((x) => x.source)).size, p.code).toBe(12)
      expect(app.tabs.length, p.code).toBeLessThanOrEqual(6)
      expect(new Set(app.tabs.map((t) => t.key)).size, p.code).toBe(app.tabs.length)
      for (const x of pages) expect(x.willDo.length, x.source).toBeGreaterThanOrEqual(2)
    }
  })
  it('names no real company or university', () => {
    expect(JSON.stringify(PREVIEW_PERSONAS.map(previewApp))).not.toMatch(/Entrata|Yardi|RealPage|Campus Apartments|University of|State University/i)
  })
})
