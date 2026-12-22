import { createContext, useContext } from 'react'
import type { Mark } from '../logic/chartInsight'

/** The points of the chart being drawn that have something said on them. */
export const ChartNotedContext = createContext<readonly Mark[]>([])
export const useChartNoted = () => useContext(ChartNotedContext)
