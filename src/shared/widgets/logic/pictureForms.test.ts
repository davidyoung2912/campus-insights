import { createElement } from 'react'
import { renderToStaticMarkup } from 'react-dom/server'
import { MemoryRouter } from 'react-router'
import { describe, expect, it } from 'vitest'
import { SAMPLE_GROUPS } from '../../../features/about/domain/samples'
import PictureForm from '../ui/PictureForm'
import { toSeries } from './adapt'
import { compatibleKinds } from './chartViews'
import { formSummary, formTable, isForm, type FormKind } from './forms'
import { isPictureForm, pictureFor, picturePoints, PICTURE_FORM_KINDS, type PictureFormKind } from './pictureForms'

const samples = SAMPLE_GROUPS.flatMap((g) => g.samples).flatMap((s) => (isPictureForm(s.kind) ? [{ kind: s.kind, title: s.title, series: toSeries({ widgetType: 'LINE', title: s.title, series: s.series }) }] : []))

describe('the depth pictures as chart forms', () => {
  it('maps, tables and describes a sample of every one, and offers no other view of it', () => {
    expect(samples.map((s) => s.kind).sort()).toEqual([...PICTURE_FORM_KINDS].sort())
    for (const s of samples) {
      expect(isForm(s.kind)).toBe(true)
      const table = formTable(s.kind as FormKind, s.series)
      expect(table.rows.length, s.kind).toBeGreaterThan(0)
      for (const row of table.rows) expect(row.length, s.kind).toBe(table.head.length)
      expect(formSummary(s.kind as FormKind, s.title, s.series), s.kind).toContain(s.title)
      expect(formSummary(s.kind as FormKind, s.title, [])).toBe(`${s.title}. No values to show.`)
      expect(compatibleKinds(s.kind, s.series)).toEqual([s.kind])
    }
  })
  it('takes today only from the server’s as-of time', () => {
    const river = samples.find((s) => s.kind === 'RIVER')!
    expect(pictureFor('RIVER', 't', river.series).today).toBeUndefined()
    expect(pictureFor('RIVER', 't', river.series, '2026-12-22T08:00:00Z').today).toBe('2026-12-22')
  })
  it('joins links to the marks they name', () => {
    const data = pictureFor('FLOWMAP', 't', samples.find((s) => s.kind === 'FLOWMAP')!.series)
    for (const m of data.marks) for (const to of m.to ?? []) expect(data.marks.map((x) => x.id)).toContain(to)
    expect(data.marks[1]!.to).toHaveLength(2)
  })
  it('points at states first, else the highest and lowest of like values', () => {
    const sky = samples.find((s) => s.kind === 'SKYLINE')!
    expect(picturePoints(pictureFor('SKYLINE', 't', sky.series), ['PERCENT']).map((p) => p.text)).toEqual([expect.stringContaining('highest'), expect.stringContaining('lowest')])
    expect(picturePoints(pictureFor('SKYLINE', 't', sky.series), ['PERCENT', 'COUNT'])).toEqual([])
  })
  it('draws every sample without a broken number', () => {
    for (const s of samples) {
      const html = renderToStaticMarkup(createElement(MemoryRouter, null, createElement(PictureForm, { kind: s.kind as PictureFormKind, series: s.series, title: s.title, id: s.kind })))
      expect(html, s.kind).toContain('vis__body')
      expect(html, s.kind).not.toMatch(/NaN|undefined|Infinity/)
    }
  })
})
