import { screen } from './screen'

/** Every routed screen, loaded on demand. */
export const Home = screen(() => import('../features/home/ui/HomeScreen'))
export const Performance = screen(() => import('../features/performance/ui/PerformanceScreen'))
export const Work = screen(() => import('../features/performance/ui/WorkScreen'))
export const Analysis = screen(() => import('../features/performance/ui/AnalysisScreen'))
export const Me = screen(() => import('../features/me/ui/MeScreen'))
export const MeSettings = screen(() => import('../features/me/ui/SettingsScreen'))
