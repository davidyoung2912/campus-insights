import { ArrowLeftRight, BookOpen, ClipboardCheck, Eye, FlaskConical, History, Inbox, MessageSquare, Radar, ShieldCheck, Target, Telescope, type LucideIcon } from '../../../shared/ui/icons'
import type { BenchDrawer } from '../domain/sample'

export const ICONS: Record<BenchDrawer, LucideIcon> = { work: Inbox, case: History, watch: Eye, outcomes: Target, whatif: FlaskConical, signals: Radar, context: BookOpen, explore: Telescope, brief: ClipboardCheck, collaborate: MessageSquare, compare: ArrowLeftRight, trust: ShieldCheck }
