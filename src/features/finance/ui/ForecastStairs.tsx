import type { CollectionsForecastData } from '../../../shared/api/types'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { forecastStairs } from '../logic/forecastPictures'

export function ForecastStairs({ data }: { data: CollectionsForecastData }) {
  const onAsk = useAskAboutMark('Cash collections forecast')
  return <Picture id="collections-forecast" data={forecastStairs(data)} onAsk={onAsk} />
}
