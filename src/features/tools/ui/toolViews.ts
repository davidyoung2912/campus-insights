import { createElement, lazy, type ComponentType, type LazyExoticComponent } from 'react'
import { AlarmClock, ArrowLeftRight, BadgeCheck, Building2, Coins, Radar, DoorOpen, HardHat, ListChecks, MapPin, Truck, Wrench, Calculator, CalendarDays, ClipboardCheck, Copy, FileText, FlaskConical, Gauge, Landmark, Layers, PencilRuler, PiggyBank, ShieldCheck, Sigma, StickyNote, TrendingUp, Users, type LucideIcon } from '../../../shared/ui/icons'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import type { Tool } from '../../../shared/tools/toolModel'

export interface ToolViewProps {
  context: ToolContext
  memory: ToolMemory
  tool: Tool
  /** Move to another tool in the drawer. */
  onOpenTool: (code: string) => void
}

/** One chunk per tool, loaded when it is first opened. */
export const TOOL_VIEWS: Readonly<Record<string, LazyExoticComponent<ComponentType<ToolViewProps>>>> = {
  calc: lazy(() => import('./CalculatorTool')),
  dates: lazy(() => import('./DatesTool')),
  working: lazy(() => import('./WorkingTool')),
  quote: lazy(() => import('./QuoteTool')),
  brief: lazy(() => import('./BriefTool')),
  notes: lazy(() => import('./NotesTool')),
}

/** Every calculating tool is drawn by this one, unless it is given a view of its own above. */
export const CALC_VIEW: LazyExoticComponent<ComponentType<ToolViewProps>> = lazy(() => import('./CalcTool'))

const TOOL_ICONS: Readonly<Record<string, LucideIcon>> = { calc: Calculator, dates: CalendarDays, working: Sigma, quote: BadgeCheck, brief: Copy, notes: StickyNote,
  'pace-target': Gauge, 'net-rent': PiggyBank, 'funnel-back': Users, whatif: FlaskConical, compare: Layers,
  'noi-sense': TrendingUp, dscr: ShieldCheck, value: Building2, 'variance-note': FileText, 'close-check': ClipboardCheck, collect: Landmark,
  backlog: Wrench, turns: DoorOpen, 'vendor-sheet': Truck, headroom: HardHat, 'gate-check': ListChecks, visit: MapPin, 'channel-shift': ArrowLeftRight,
  deadlines: AlarmClock, capital: Coins, blast: Radar }

/** The picture beside a tool's name. Decorative: the name says what it is. */
export const ToolIcon = ({ code }: { code: string }) => createElement(TOOL_ICONS[code] ?? PencilRuler, { 'aria-hidden': true })
