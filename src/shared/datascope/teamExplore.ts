import { createContext, type ReactNode } from 'react'

/** The team screens of DataScope (DS10, DS11). The app layer supplies them, so the Campus apps can show them without importing the DataScope feature. */
export const TeamExploreContext = createContext<{ leasing: ReactNode; living: ReactNode; crew: ReactNode; connect: ReactNode }>({ leasing: null, living: null, crew: null, connect: null })
