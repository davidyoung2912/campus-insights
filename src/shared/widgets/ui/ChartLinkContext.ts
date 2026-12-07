import { createContext, useContext } from 'react'
import { NO_LINK, type ChartLink } from '../logic/chartLink'

export interface ChartLinkApi { link: ChartLink; hover: (label: string | null) => void; pin: (label: string) => void; clear: () => void }
const NONE: ChartLinkApi = { link: NO_LINK, hover: () => undefined, pin: () => undefined, clear: () => undefined }
export const ChartLinkContext = createContext<ChartLinkApi>(NONE)

/** The page's shared highlight. Outside a provider (a chart on its own) it does nothing, so a chart never needs to know whether it is linked. */
export const useChartLink = (): ChartLinkApi => useContext(ChartLinkContext)
