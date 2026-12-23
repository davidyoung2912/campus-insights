import { createContext, type ReactNode } from 'react'

/** The team screens of DataScope (DS10). The app layer supplies them, so Campus Leasing and Campus Living can show them without importing the DataScope feature. */
export const TeamExploreContext = createContext<{ leasing: ReactNode; living: ReactNode }>({ leasing: null, living: null })
