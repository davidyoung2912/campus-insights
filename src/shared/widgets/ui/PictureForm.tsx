import { use } from 'react'
import { Picture } from '../../visual/ui/Picture'
import { askQuestion } from '../../visual/logic/ask'
import { AskWinstonContext } from '../../winston/askContext'
import type { ChartSeriesInput } from '../logic/chart'
import { useChartPick } from './ChartPickContext'
import { pictureFor, picturePoints, type PictureFormKind } from '../logic/pictureForms'

/** A depth picture inside a chart: the chart keeps its title, table, summary and full screen, and the picture adds exploring, Show me and Ask. */
export default function PictureForm({ kind, series, title, asOfUtc, id }: { kind: PictureFormKind; series: readonly ChartSeriesInput[]; title: string; asOfUtc?: string; id: string }) {
  const ask = use(AskWinstonContext)
  const pick = useChartPick()
  const data = pictureFor(kind, title, series, asOfUtc)
  return <Picture bare id={id} data={data} points={picturePoints(data, series.map((s) => s.unit))} onPick={pick ? (mark) => pick(mark.label) : undefined} onAsk={ask ? (mark) => ask({ question: askQuestion(title, mark) }) : undefined} />
}
