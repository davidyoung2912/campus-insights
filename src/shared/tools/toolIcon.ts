import { createElement } from 'react'
import { AlarmClock, ArrowLeftRight, BadgeCheck, Building2, Coins, Radar, DoorOpen, HardHat, ListChecks, MapPin, Truck, Wrench, Calculator, CalendarDays, ClipboardCheck, Copy, FileText, FlaskConical, Gauge, Landmark, Layers, PencilRuler, PiggyBank, ShieldCheck, Sigma, StickyNote, TrendingUp, Users, Scale, CalendarClock, CalendarCheck, ArchiveRestore, Handshake, Lightbulb, ChartColumn, RefreshCw, UserPlus, Inbox, CalendarRange, Siren, type LucideIcon } from '../ui/icons'

const TOOL_ICONS: Readonly<Record<string, LucideIcon>> = { calc: Calculator, dates: CalendarDays, working: Sigma, quote: BadgeCheck, brief: Copy, notes: StickyNote,
  'row-brief': FileText, 'row-history': ArchiveRestore, 'list-summary': Sigma, 'ticked-rows': ListChecks, 'chase-list': AlarmClock, 'sort-day': CalendarCheck, 'draft-message': StickyNote, 'changed-since': RefreshCw, 'question-owner': Inbox, 'one-pager': Layers, 'open-items': ListChecks, 'who-to-ask': Users, 'record-clock': AlarmClock, 'record-brief': FileText,
  'pace-target': Gauge, 'net-rent': PiggyBank, 'funnel-back': Users, whatif: FlaskConical, compare: Layers,
  'noi-sense': TrendingUp, dscr: ShieldCheck, value: Building2, 'variance-note': FileText, 'close-check': ClipboardCheck, collect: Landmark,
  backlog: Wrench, turns: DoorOpen, 'vendor-sheet': Truck, headroom: HardHat, 'gate-check': ListChecks, visit: MapPin, 'channel-shift': ArrowLeftRight,
  deadlines: AlarmClock, capital: Coins, blast: Radar,
  'rate-check': Scale, 'payment-plan': CalendarClock, 'move-in': CalendarCheck, 'repair-replace': ArchiveRestore, 'renewal-price': Handshake,
  'utility-saving': Lightbulb, 'demand-check': ChartColumn, refinance: RefreshCw, 'overtime-hire': UserPlus,
  'lead-plan': Inbox, 'renewal-offer': Handshake, 'billing-fix': Coins, 'screening-queue': BadgeCheck, 'relet-value': ArrowLeftRight, 'bed-fill': DoorOpen,
  'deposit-clock': AlarmClock, 'cash-outlook': Landmark, 'addon-price': Truck, 'summer-block': CalendarRange, 'move-staffing': CalendarClock,
  'appeal-value': Scale, 'cash-stress': PiggyBank, 'deal-price': Landmark, 'fee-at-risk': Coins, 'storm-loss': ShieldCheck, 'energy-penalty': Lightbulb, 'licence-runway': CalendarCheck, 'replace-budget': ArchiveRestore, 'opening-slip': AlarmClock, 'hold-sell': Scale, 'penalty-exposure': Siren, 'reorder-point': ArchiveRestore, 'monthly-cost': Coins,
  'where-first': MapPin, 'review-queue': Inbox, 'reply-cover': AlarmClock, 'lost-reasons': ChartColumn, 'signed-per-100': Users, 'offer-breakeven': Scale, 'offer-ladder': CalendarClock,
  'acceptance-needed': Gauge, 'stay-quote': FileText, 'stay-overlap': CalendarRange, 'slowest-check': AlarmClock, 'document-request': StickyNote, 'rule-beds': Building2, 'event-cover': ClipboardCheck, 'deposit-lag': PiggyBank, 'fee-disclosure': FileText, 'retire-fee': Coins, 'arrival-cover': AlarmClock, 'clear-down': ListChecks, 'topic-usual': ChartColumn, 'attendee-cost': Coins, 'gap-months': CalendarDays, 'turnout-renewal': Users, 'spare-slots': CalendarCheck, 'slots-needed': CalendarClock, 'empty-week': Coins, 'no-show-window': CalendarCheck, 'waiver-cost': Coins, 'rent-gap': Scale, 'supply-deliveries': HardHat, 'supply-share': Users, 'campaign-cost': Coins, 'event-leads': Users, 'moveout-rent': DoorOpen, 'stars-needed': Gauge, 'reply-workload': Inbox, 'response-skeleton': StickyNote }

/** The picture beside a tool's name. Decorative: the name says what it is. */
export const ToolIcon = ({ code }: { code: string }) => createElement(TOOL_ICONS[code] ?? PencilRuler, { 'aria-hidden': true })
