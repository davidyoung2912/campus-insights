import { createContext, useContext } from 'react'

/** A page that can narrow itself to a category takes the taps on its charts (a bar, a cell, a slice or a point). Absent everywhere else, where a tap does what it did before. */
export const ChartPickContext = createContext<((label: string) => void) | null>(null)
export const useChartPick = () => useContext(ChartPickContext)
