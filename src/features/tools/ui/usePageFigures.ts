import { useSyncExternalStore } from 'react'
import { pageFigures, type PageFigures } from '../../../shared/tools/pageFigures'

export const usePageFigures = (): PageFigures => useSyncExternalStore(pageFigures.subscribe, pageFigures.get)

export const NO_FIGURES = 'This page shows no headline figures, so there is nothing to read here.'
