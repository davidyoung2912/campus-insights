import { use, useState } from 'react'
import type { DashboardData } from '../../../shared/api/types'
import { LayoutGrid } from '../../../shared/ui/icons'
import { askQuestion } from '../../../shared/visual/logic/ask'
import { Picture } from '../../../shared/visual/ui/Picture'
import { toRankingItems } from '../../../shared/widgets/logic/adapt'
import { propertyIdFromRoute } from '../../../shared/widgets/logic/chart'
import { picturePoints } from '../../../shared/widgets/logic/pictureForms'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { AskWinstonContext } from '../../../shared/winston/askContext'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { skylinePicture } from '../logic/skyline'

/** The first ranking of properties on Home as a skyline, with a choice of region. The ranked list stays on the board below. */
export function HomeSkyline({ data, asOfUtc }: { data: DashboardData; asOfUtc?: string }) {
  const { filters } = useWorkspace()
  const ask = use(AskWinstonContext)
  const [region, setRegion] = useState('')
  const propertyOf = (route?: string) => {
    const id = route ? propertyIdFromRoute(route) : null
    const p = id ? filters?.properties.find((x) => x.propertyId.toLowerCase() === id) : undefined
    return p && { propertyId: p.propertyId, propertyCode: p.propertyCode, regionName: filters?.regions.find((r) => r.regionId === p.regionId)?.regionName }
  }
  const picture = data.widgets.flatMap((w) => {
    if (w.widgetType !== 'RANKING') return []
    const items = toRankingItems((w.items ?? []) as Record<string, unknown>[]).map((i) => ({ ...i, route: safeRoute(i.route) ?? undefined }))
    const built = skylinePicture(w.title, items, (i) => propertyOf(i.route), asOfUtc)
    return built ? [{ built, units: items.map((i) => i.unit) }] : []
  })[0]
  if (!picture) return null
  const regions = [...new Set(picture.built.marks.map((m) => m.group!))]
  const chosen = regions.includes(region) ? region : ''
  const shown = chosen ? { ...picture.built, marks: picture.built.marks.filter((m) => m.group === chosen) } : picture.built
  return (
    <>
      {regions.length > 1 && (
        <div className="work-actions" role="group" aria-label="Region shown in the skyline">
          {['', ...regions].map((r) => (
            <button key={r} type="button" className="chip" aria-pressed={chosen === r} onClick={() => setRegion(r)}><LayoutGrid aria-hidden="true" focusable="false" className="btn__icon" />{r || 'All regions'}</button>
          ))}
        </div>
      )}
      <Picture id="home-skyline" data={shown} points={picturePoints(shown, picture.units)} headline
        onAsk={ask ? (mark) => ask({ question: askQuestion(shown.title, mark) }) : undefined} />
    </>
  )
}
