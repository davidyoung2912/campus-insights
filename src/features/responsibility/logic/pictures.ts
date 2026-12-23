/** The pictures of Responsibilities (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import type { CommMeasure, ResponsibilityOverview } from '../../../shared/api/types'
import type { PictureData } from '../../../shared/visual/logic/model'
import { measureText } from './measures'

/** The most gap tiles drawn. A starting value, untuned. */
export const GAP_TILES = 48

export function gapTiles(o: Pick<ResponsibilityOverview, 'duties' | 'gaps'>): PictureData {
  const duty = (code: string) => o.duties.find((d) => d.dutyCode === code)?.label ?? code
  return {
    kind: 'tiles', title: `Duties with a gap by property, up to ${GAP_TILES}, those with nobody first`,
    marks: [...o.gaps].sort((a, b) => Number(b.noPrimary) - Number(a.noPrimary)).slice(0, GAP_TILES)
      .sort((a, b) => a.propertyName.localeCompare(b.propertyName))
      .map((g) => ({
        id: `${g.propertyId}-${g.dutyCode}`, label: duty(g.dutyCode), group: g.propertyName,
        state: g.noPrimary ? 'bad' : 'watch', stateText: g.noPrimary ? 'Nobody' : 'No backup',
      })),
  }
}

/** A gauge for each share measure: the count that met it of the count it is measured over. Times and plain counts have no line to be measured against and are not drawn. */
export function shareGauges(title: string, measures: readonly Pick<CommMeasure, 'code' | 'label' | 'unit' | 'value' | 'numerator' | 'denominator'>[]): PictureData {
  return {
    kind: 'gauge', title, limitWord: 'of',
    marks: measures.filter((m) => m.unit === 'RATIO' && m.denominator > 0).map((m) => ({
      id: m.code, label: m.label, value: m.numerator, valueText: measureText(m), target: m.denominator, targetText: String(m.denominator),
    })),
  }
}
