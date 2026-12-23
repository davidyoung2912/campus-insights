import type { KpiDetailData } from '../../../shared/api/types'
import { Picture } from '../../../shared/visual/ui/Picture'
import { picturePoints } from '../../../shared/widgets/logic/pictureForms'
import { skylinePicture } from '../../../shared/widgets/logic/skyline'
import { safeRoute } from '../../../shared/widgets/logic/widgetModel'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** The properties on this one measure as towers by region; the table below stays. */
export function KpiSkyline({ data, asOfUtc }: { data: KpiDetailData; asOfUtc?: string }) {
  const { filters } = useWorkspace()
  const title = `${data.definition.name} by property`
  const onAsk = useAskAboutMark(title)
  const items = data.properties.map((p) => ({ label: p.propertyName, value: p.value ?? null, unit: data.definition.unit, route: safeRoute(p.route) ?? undefined, note: p.yardstick.text }))
  const picture = skylinePicture(title, items, (item) => {
    const row = data.properties.find((p) => p.propertyName === item.label)
    const p = row && filters?.properties.find((x) => x.propertyId === row.propertyId)
    return p && { propertyId: p.propertyId, propertyCode: p.propertyCode, rentableBeds: p.rentableBeds, regionName: filters?.regions.find((r) => r.regionId === p.regionId)?.regionName }
  }, asOfUtc)
  if (!picture) return null
  return <Picture id="kpi-skyline" data={picture} points={picturePoints(picture, items.map((i) => i.unit))} headline onAsk={onAsk} />
}
