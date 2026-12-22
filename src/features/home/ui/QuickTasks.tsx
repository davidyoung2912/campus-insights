import { createElement, useContext, useId, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { moduleRoute, selectionFromFilter } from '../../../shared/context/savedViewModel'
import { OpenToolContext } from '../../../shared/tools/openToolContext'
import { ToolIcon } from '../../../shared/tools/toolIcon'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Coins, AlarmClock, ArrowDown, ArrowUp, Building2, CircleCheck, ClipboardCheck, Compass, Database, FileText, HardHat, Handshake, Info, KeyRound, Landmark, Layers, ListChecks, MapPin, Megaphone, OctagonAlert, Pin, PiggyBank, Plus, Scale, ShieldCheck, ShoppingCart, SlidersHorizontal, TrendingUp, ChartColumn, Wrench, CalendarDays, type LucideIcon, PinOff, RotateCcw, Gauge, Users, ChevronDown, ChevronUp } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useQuickTasks } from '../hooks/useQuickTasks'
import { MAX_TASKS, movePin, setPinned, type QuickTask } from '../logic/quickTasks'

const ICONS: Readonly<Record<string, LucideIcon>> = {
  new: Plus, actions: ListChecks, overdue: AlarmClock, exceptions: OctagonAlert, performance: ChartColumn, forecasts: TrendingUp, finance: Landmark, asset: Building2,
  facilities: Wrench, marketing: Megaphone, procurement: ShoppingCart, development: HardHat, partnerships: Handshake, investor: PiggyBank, legal: Scale, reports: FileText,
  pricing: Coins, collections: Coins, turns: ClipboardCheck, reviews: ClipboardCheck, utilities: Gauge, people: Users,
  approvals: ClipboardCheck, meetings: CalendarDays, winston: Compass, data: Database, governance: ShieldCheck, access: KeyRound, glossary: Info, property: MapPin, view: Layers,
}

const TaskIcon = ({ task }: { task: QuickTask }) => task.target.kind === 'tool' ? <ToolIcon code={task.target.tool} /> : createElement(ICONS[task.icon] ?? CircleCheck, { 'aria-hidden': true })

/** One task: a link to its page, or a button that opens its tool or applies its saved view. */
function Task({ task }: { task: QuickTask }) {
  const openTool = useContext(OpenToolContext)
  const { selection, filters, setSelection } = useWorkspace()
  const navigate = useNavigate()
  const content = <><TaskIcon task={task} /><span>{task.label}</span></>
  const { target } = task
  if (target.kind === 'route') return <Link className="task" to={target.to} state={target.state}>{content}</Link>
  const run = target.kind === 'tool'
    ? () => openTool?.(target.tool)
    : () => {
        if (selection && filters) setSelection(selectionFromFilter(target.filter, selection, filters))
        void navigate(moduleRoute(target.moduleCode))
      }
  return <button type="button" className="task" aria-haspopup={target.kind === 'tool' ? 'dialog' : undefined} onClick={run}>{content}</button>
}

const PHONE_TASKS = 4

/** The person's own row of shortcuts on Home: the role's list until they pin and order their own. */
export function QuickTasks() {
  const quick = useQuickTasks()
  const [editing, setEditing] = useState(false)
  const heading = useId()
  const list = useId()
  const [all, setAll] = useState(false)
  // A phone shows the first few, in the person's own order, and folds the rest. A button that would hide only one is not worth having.
  const extra = quick.tasks.length > PHONE_TASKS + 1 ? quick.tasks.length - PHONE_TASKS : 0
  if (quick.loading) return null
  return (
    <section className="tasks" aria-labelledby={heading}>
      <div className="tasks__head">
        <h2 id={heading}>Quick tasks</h2>
        {quick.canEdit && <Button variant="tertiary" icon={SlidersHorizontal} aria-haspopup="dialog" onClick={() => setEditing(true)}>Edit<span className="visually-hidden"> quick tasks</span></Button>}
      </div>
      {quick.tasks.length === 0 ? <p className="muted">No quick tasks pinned.</p> : <ul id={list} className={all ? 'tasks__list tasks__list--all' : 'tasks__list'}>{quick.tasks.map((t, i) => <li key={t.code} className={extra > 0 && i >= PHONE_TASKS ? 'tasks__extra' : undefined}><Task task={t} /></li>)}</ul>}
      {extra > 0 && <Button variant="tertiary" className="tasks__more" icon={all ? ChevronUp : ChevronDown} aria-expanded={all} aria-controls={list} onClick={() => setAll(!all)}>{all ? 'Show fewer' : `${extra} more`}<span className="visually-hidden"> quick tasks</span></Button>}
      {editing && <EditTasks quick={quick} onClose={() => setEditing(false)} />}
    </section>
  )
}

/** Pin, unpin and reorder with buttons, so nothing depends on dragging. Each change is saved as it is made. */
function EditTasks({ quick, onClose }: { quick: ReturnType<typeof useQuickTasks>; onClose: () => void }) {
  const { pins, available, tasks, save } = quick
  const pinnedHeading = useRef<HTMLHeadingElement>(null)
  const full = tasks.length >= MAX_TASKS
  const others = available.filter((t) => !pins.includes(t.code))
  const change = (code: string, pinned: boolean) => {
    save.mutate(setPinned(pins, available, code, pinned))
    // The row that was pressed moves to the other list, so focus goes somewhere that stays.
    pinnedHeading.current?.focus()
  }
  const move = (code: string, delta: -1 | 1) => save.mutate(movePin(pins, available, code, delta))
  return (
    <Dialog title="Quick tasks" icon={Pin} subtext="Pin what you do most and put it in order. Only your own Home changes." onClose={onClose}>
      <div className="stack">
        <h3 ref={pinnedHeading} tabIndex={-1}>Pinned ({tasks.length} of {MAX_TASKS})</h3>
        {tasks.length === 0 && <p>Nothing pinned yet.</p>}
        <ul className="arrange-list">
          {tasks.map((t, i) => (
            <li key={t.code} className="arrange-list__row">
              <span className="arrange-list__label tool-name"><TaskIcon task={t} /> {t.label}</span>
              <div className="arrange-list__moves">
                <Button variant="secondary" className="btn--icon" icon={ArrowUp} aria-disabled={i === 0} onClick={() => move(t.code, -1)}><span className="visually-hidden">Move {t.label} earlier</span></Button>
                <Button variant="secondary" className="btn--icon" icon={ArrowDown} aria-disabled={i === tasks.length - 1} onClick={() => move(t.code, 1)}><span className="visually-hidden">Move {t.label} later</span></Button>
                <Button icon={PinOff} variant="secondary" className="btn--small" onClick={() => change(t.code, false)}>Unpin<span className="visually-hidden"> {t.label}</span></Button>
              </div>
            </li>
          ))}
        </ul>
        <h3>Add a task</h3>
        {full && <p role="status">You have {MAX_TASKS} pinned. Unpin one to add another.</p>}
        {!full && (
          <ul className="arrange-list">
            {others.map((t) => (
              <li key={t.code} className="arrange-list__row">
                <span className="arrange-list__label tool-name"><TaskIcon task={t} /> {t.label}</span>
                <Button icon={Pin} variant="secondary" className="btn--small" onClick={() => change(t.code, true)}>Pin<span className="visually-hidden"> {t.label}</span></Button>
              </li>
            ))}
          </ul>
        )}
        <Button icon={RotateCcw} variant="secondary" onClick={() => { save.mutate(null); pinnedHeading.current?.focus() }}>Reset to my role's tasks</Button>
        {save.isError && <p role="alert" className="field__error">That was not saved. Try again.</p>}
      </div>
    </Dialog>
  )
}
