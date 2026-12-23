import { Compass, House, LayoutGrid, Layers, Users, BadgeCheck, ShieldCheck, Gauge, Play, Calculator, ChartColumn, MessageSquare, Workflow, PiggyBank, Rocket, Radar, Sparkles, ArrowLeftRight, Star, Layers as Stack, type LucideIcon } from '../../../shared/ui/icons'
import { TOPIC_ICONS } from './topicArt'

export const SITE_ICONS: Record<string, LucideIcon> = { ...TOPIC_ICONS, '': House, 'campus-one': LayoutGrid, product: Layers, story: Workflow, value: PiggyBank, tools: Calculator, mycroft: Radar, charts: ChartColumn, together: MessageSquare, roles: Users, ecosystem: Layers, next: Rocket, architecture: Stack, intelligence: Sparkles, entrata: ArrowLeftRight, trust: BadgeCheck, assistant: Compass, security: ShieldCheck, status: Gauge, demo: Play, 'north-star': Star }
