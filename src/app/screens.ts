import { screen } from './screen'

/** Every routed screen, loaded on demand. */
export const Home = screen(() => import('../features/home/ui/HomeScreen'))
export const Performance = screen(() => import('../features/performance/ui/PerformanceScreen'))
export const Property = screen(() => import('../features/performance/ui/PropertyScreen'))
export const Finance = screen(() => import('../features/finance/ui/FinanceScreen'))
export const FinanceProperty = screen(() => import('../features/finance/ui/FinancePropertyScreen'))
export const Facilities = screen(() => import('../features/facilities/ui/FacilitiesScreen'))
export const Partnerships = screen(() => import('../features/partnerships/ui/PartnershipsScreen'))
export const Investor = screen(() => import('../features/investor/ui/InvestorScreen'))
export const Legal = screen(() => import('../features/legal/ui/LegalScreen'))
export const Asset = screen(() => import('../features/asset/ui/AssetScreen'))
export const Development = screen(() => import('../features/development/ui/DevelopmentScreen'))
export const Procurement = screen(() => import('../features/facilities/ui/ProcurementScreen'))
export const Marketing = screen(() => import('../features/facilities/ui/MarketingScreen'))
export const Work = screen(() => import('../features/work/ui/WorkScreen'))
export const WorkAction = screen(() => import('../features/work/ui/ActionScreen'))
export const WorkException = screen(() => import('../features/work/ui/ExceptionScreen'))
export const Analysis = screen(() => import('../features/forecast/ui/ForecastScreen'))
export const Assistant = screen(() => import('../features/assistant/ui/AssistantScreen'))
export const DataHealth = screen(() => import('../features/dataops/ui/DataHealthScreen'))
export const About = screen(() => import('../features/about/ui/AboutScreen'))
/** The widget gallery exists only in development; in a production build this is null and its chunk is not emitted. */
export const WidgetGallery = import.meta.env.DEV ? screen(() => import('../features/gallery/ui/GalleryScreen')) : null
export const Me = screen(() => import('../features/me/ui/MeScreen'))
export const MeSettings = screen(() => import('../features/me/ui/SettingsScreen'))
export const Reports = screen(() => import('../features/reports/ui/ReportsScreen'))
