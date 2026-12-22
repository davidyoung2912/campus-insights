import { useEffect, useId, useState, type ComponentType } from 'react'
import { Link } from 'react-router'
import { Dialog } from '../ui/Dialog'
import { BookOpen, CircleCheck, CircleHelp, Info, Search, TriangleAlert } from '../ui/icons'
import { MAX_QUESTION_CHARS } from './helpModel'
import { helperName } from '../product/product'
import { useProduct } from '../product/useProduct'
import type { AppHelp } from './HelperSheet'
import { isSearchShortcut, searchPages } from './searchModel'

/** What an app may add under the page results: the person's own things that match what was typed. */
export type MoreResults = ComponentType<{ query: string; onClose: () => void }>

const LABELS = [
  { badge: 'good', icon: CircleCheck, name: 'Working', text: 'You can use it in the demonstration, on synthetic data.' },
  { badge: 'watch', icon: TriangleAlert, name: 'Preview', text: 'The page shows its shape but does not work yet.' },
  { badge: 'neutral', icon: Info, name: 'Planned', text: 'An idea for later. Nothing of it exists.' },
] as const

function SearchSheet({ help, onClose, More }: { help: AppHelp; onClose: () => void; More?: MoreResults }) {
  const id = useId()
  const [text, setText] = useState('')
  const found = searchPages(text, help.topics)
  return (
    <Dialog title="Search" subtext="Find a page and what it is for" icon={Search} onClose={onClose}>
      <div className="stack">
        <label htmlFor={id}>Search pages</label>
        <input id={id} className="field__input" type="search" autoComplete="off" maxLength={MAX_QUESTION_CHARS} value={text} onChange={(e) => setText(e.target.value)} />
        <div role="status" aria-live="polite">
          <p className="muted">{found.length === 0 ? 'No page matches. Try a shorter word, or open Help.' : text.trim() === '' ? 'Every page you can open:' : `${found.length} ${found.length === 1 ? 'page matches' : 'pages match'}`}</p>
        </div>
        <ul className="stack">
          {found.map((t) => (
            <li key={t.id}>
              <Link to={t.route ?? '/'} onClick={onClose}><strong>{t.title}</strong></Link>
              <p className="muted">{t.text.length > 140 ? `${t.text.slice(0, 137)}...` : t.text}</p>
            </li>
          ))}
        </ul>
        {More && <More query={text} onClose={onClose} />}
      </div>
    </Dialog>
  )
}

function HelpSheetFor({ appName, aboutPath, help, onClose }: { appName: string; aboutPath: string; help: AppHelp; onClose: () => void }) {
  const name = helperName(useProduct().id)
  const nav = help.topics.find((t) => t.id === 'navigation')
  return (
    <Dialog title="Help" subtext="What the labels mean and where to find your way around" icon={CircleHelp} onClose={onClose}>
      <div className="stack">
        <section className="card card--info" aria-labelledby="sah-demo-h">
          <h3 id="sah-demo-h">About this demonstration</h3>
          <p>{appName} is a standalone demonstration. Every person, company, property, university and figure is fictional, and every connection to another system is simulated.</p>
        </section>
        <section aria-labelledby="sah-labels-h">
          <h3 id="sah-labels-h">What the page labels mean</h3>
          <ul className="legend">
            {LABELS.map((l) => <li key={l.name}><span className={`badge badge--${l.badge}`}><l.icon aria-hidden="true" /> {l.name}</span> {l.text}</li>)}
          </ul>
        </section>
        {nav && (
          <section aria-labelledby="sah-nav-h">
            <h3 id="sah-nav-h">{nav.title}</h3>
            <p>{nav.text}</p>
          </section>
        )}
        <section aria-labelledby="sah-ask-h">
          <h3 id="sah-ask-h">Ask {name}</h3>
          <p>{name} answers questions about how {appName} works, from its own help text. Open {name} from the top bar.</p>
        </section>
        <p className="row"><Link to={aboutPath} onClick={onClose}><BookOpen aria-hidden="true" className="btn__icon" /> Read about {appName}</Link></p>
      </div>
    </Dialog>
  )
}

/** The Search and Help buttons of the top bar of the apps other than Campus Insights, with their dialogs. They need no network and read no account data. */
export function SearchAndHelp({ appName, aboutPath, help, More }: { appName: string; aboutPath: string; help: AppHelp; More?: MoreResults }) {
  const [open, setOpen] = useState<'search' | 'help' | null>(null)
  const close = () => setOpen(null)
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (!isSearchShortcut(e)) return
      e.preventDefault()
      setOpen('search')
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])
  return (
    <>
      <button type="button" className="topbar__btn" aria-label="Search" aria-haspopup="dialog" aria-keyshortcuts="Control+K Meta+K" onClick={() => setOpen('search')}><Search aria-hidden="true" /></button>
      <button type="button" className="topbar__btn topbar__btn--text topbar__btn--compact" aria-label="Help" aria-haspopup="dialog" onClick={() => setOpen('help')}><CircleHelp aria-hidden="true" /> <span>Help</span></button>
      {open === 'search' && <SearchSheet help={help} onClose={close} More={More} />}
      {open === 'help' && <HelpSheetFor appName={appName} aboutPath={aboutPath} help={help} onClose={close} />}
    </>
  )
}
