import { Archive, ArrowLeftRight, Banknote, BookOpen, Building2, CalendarClock, ChartLine, CircleCheck, ClipboardCheck, Coins, Database, FileText, FlaskConical, Funnel, Gauge, Layers, ListChecks, Lock, Megaphone, Receipt, Scale, ShieldCheck, ShoppingCart, StickyNote, Target, TrendingUp, Users, Wallet, Workflow, Wrench, type LucideIcon } from '../ui/icons'
import type { SectionIconName } from './sectionModel'

/** One picture per section kind. A new kind needs an entry here and a name in `SectionIconName`. */
export const SECTION_ICONS: Readonly<Record<SectionIconName, LucideIcon>> = {
  overview: Gauge, pace: TrendingUp, funnel: Funnel, occupancy: Building2, compare: ArrowLeftRight, renewals: Users, scenarios: FlaskConical, variance: Scale, properties: Building2,
  receivables: Receipt, forecast: Target, watchlist: ListChecks, investment: Banknote, backlog: Wrench, channels: Megaphone, vendors: ShoppingCart, expenses: Wallet, more: Layers,
  datasets: Database, quality: ShieldCheck, rules: ListChecks, demo: FlaskConical, notices: Megaphone, ownership: Users, definitions: BookOpen, integrations: Workflow, scorecard: Gauge,
  access: Lock, requests: ClipboardCheck, views: Layers, reports: FileText, approvals: CircleCheck, lifecycle: CalendarClock, parties: Users, targets: Target, records: Archive,
  baseline: ChartLine, versions: Archive, accuracy: Gauge, meaning: BookOpen, queue: ClipboardCheck, balances: Coins, movement: TrendingUp, equipment: Wrench, rates: Coins, work: StickyNote, notes: StickyNote,
}
