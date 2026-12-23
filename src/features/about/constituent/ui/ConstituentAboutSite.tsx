import { Route, Routes } from 'react-router'
import { useProduct } from '../../../../shared/product/useProduct'
import { PRODUCTS, type AppId } from '../../../../shared/product/product'
import { NotFound } from '../../../../shared/ui/NotFound'
import { Compass, Gauge, LayoutGrid, House, Layers, Lightbulb, ShieldCheck, BadgeCheck, BookOpen, CalendarDays, ClipboardCheck, Handshake, HardHat, KeyRound, MapPin, Search, Users, Wallet, Wrench, FileText, MessageSquare, Truck, DoorOpen, Sparkles, Star, type LucideIcon } from '../../../../shared/ui/icons'
import { SiteLayout } from '../../ui/SiteLayout'
import { AppIntelligencePage } from '../../ui/AgentViews'
import { AppCollaborationPage } from '../../ui/CollaborationViews'
import { constituentSite } from '../domain/content'
import { PRODUCT_PAGES } from '../domain/pages'
import { Architecture, Overview, Security, Status, Trust } from './ConstituentPages'
import { NextPlanPage } from './NextPlanPage'
import { ProductPage, Try } from './ProductPages'
import { SuiteRolePage } from '../../suite/ui/SuiteRolePage'
import { VisionAppPage } from '../../suite/ui/VisionPages'
import { isVisionApp } from '../../suite/domain/vision'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  '': House, 'north-star': Star, intelligence: Sparkles, collaboration: Handshake, 'campus-one': LayoutGrid, architecture: Layers, trust: BadgeCheck, security: ShieldCheck, status: Gauge, next: Lightbulb, try: Compass,
  relationships: Users, tasks: ClipboardCheck, money: Wallet, movein: KeyRound,
  queue: Truck, field: Wrench, unit: ClipboardCheck, group: Users, team: Gauge, review: HardHat, scorecards: Gauge,
  browse: Search, tours: MapPin, ask: MessageSquare, apply: FileText,
  access: KeyRound, reporting: BookOpen, activity: Wallet, oversight: ShieldCheck, governance: ClipboardCheck, controls: CalendarDays, handover: HardHat, lifecycle: MapPin,
  onboarding: Users, learning: BookOpen, workforce: CalendarDays, privacy: ShieldCheck, catalog: Search, orders: Truck, providers: Handshake, support: MessageSquare,
  prepare: ClipboardCheck, report: MessageSquare, respond: Users, prevent: Lightbulb,
  agreements: Handshake, measures: BookOpen, obligations: CalendarDays, room: DoorOpen,
}

/** The About site of Campus Family, Crew, Leasing, Connect and the five proposed apps, mounted at /<app>/about/* inside each app's routes. The app comes from the address. It holds no API data. */
export default function ConstituentAboutSite() {
  const id = useProduct().id as AppId
  const site = constituentSite(id)
  const home = site.pages[0]!
  const page = (path: string) => site.pages.find((x) => x.path === path) ?? home
  const wrap = (path: string, body: React.ReactNode) => <SiteLayout page={page(path)} site={site} icons={ICONS}>{body}</SiteLayout>
  return (
    <Routes>
      <Route index element={wrap('', <Overview id={id} page={home} />)} />
      <Route path="intelligence" element={wrap('intelligence', <AppIntelligencePage id={id} page={page('intelligence')} />)} />
      <Route path="collaboration" element={wrap('collaboration', <AppCollaborationPage id={id} page={page('collaboration')} />)} />
      <Route path="campus-one" element={wrap('campus-one', <SuiteRolePage id={id} page={page('campus-one')} />)} />
      {PRODUCT_PAGES[id].map((p) => <Route key={p.path} path={p.path} element={wrap(p.path, <ProductPage id={id} page={page(p.path)} />)} />)}
      <Route path="next" element={wrap('next', <NextPlanPage id={id} page={page('next')} statusPath={`${PRODUCTS[id].aboutPath}/status`} />)} />
      <Route path="try" element={wrap('try', <Try id={id} page={page('try')} />)} />
      {isVisionApp(id) && <Route path="north-star" element={wrap('north-star', <VisionAppPage id={id} page={page('north-star')} />)} />}
      <Route path="architecture" element={wrap('architecture', <Architecture id={id} page={page('architecture')} />)} />
      <Route path="trust" element={wrap('trust', <Trust id={id} page={page('trust')} />)} />
      <Route path="security" element={wrap('security', <Security id={id} page={page('security')} />)} />
      <Route path="status" element={wrap('status', <Status id={id} page={page('status')} />)} />
      <Route path="*" element={<SiteLayout page={home} site={site} icons={ICONS}><NotFound /></SiteLayout>} />
    </Routes>
  )
}
