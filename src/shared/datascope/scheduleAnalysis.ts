import { createContext, type ReactNode } from 'react'
import type { DataScopeSaved } from '../api/types'

/** The dialog that schedules a saved analysis. Reports owns schedules, so the app layer supplies it and DataScope does not import that feature. */
export const ScheduleAnalysisContext = createContext<((saved: DataScopeSaved, onClose: () => void) => ReactNode) | null>(null)
