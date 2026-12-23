import { useState } from 'react'
import { deviceStore } from '../../../shared/data/deviceStorage'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { BookOpen, ChevronDown, ChevronUp, Sparkles } from '../../../shared/ui/icons'
import { LinkList } from '../../../shared/ui/LinkList'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useQuickTasks } from '../hooks/useQuickTasks'
import { newForYou } from '../logic/newForYou'

const KEY = 'campus-insights:new-for-you-folded'

/** The role's new pages, on Home. It folds to its heading and stays that way on this device; the introduction is one tap from here. */
export function NewForYou() {
  const { activePersona } = useWorkspace()
  const quick = useQuickTasks()
  const [folded, setFolded] = useState(() => deviceStore()?.getItem(KEY) === 'yes')
  const items = newForYou(activePersona, quick.available)
  if (quick.loading || items.length === 0) return null
  const toggle = () => {
    setFolded(!folded)
    try { deviceStore()?.setItem(KEY, folded ? 'no' : 'yes') } catch { /* a blocked store only means the choice is not remembered */ }
  }
  return (
    <Card labelledBy="home-new-h">
      <h2 id="home-new-h">New for you</h2>
      {!folded && <LinkList listKey="home-new" label="New for you" items={items.map(({ task, text }) => ({ code: task.code, to: task.target.kind === 'route' ? task.target.to : '/', label: task.label, text, icon: Sparkles }))} />}
      <p className="row">
        {!folded && <LinkButton icon={BookOpen} variant="secondary" to="/welcome">Your role introduction</LinkButton>}
        <Button icon={folded ? ChevronDown : ChevronUp} variant="tertiary" aria-expanded={!folded} onClick={toggle}>{folded ? 'Show' : 'Fold away'}<span className="visually-hidden"> new pages</span></Button>
      </p>
    </Card>
  )
}
