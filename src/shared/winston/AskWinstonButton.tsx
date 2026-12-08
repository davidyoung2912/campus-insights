import { use } from 'react'
import { AskWinstonContext } from './askContext'
import { Compass } from '../ui/icons'

/** A small "Ask Winston" button where a question arises. `about` names the subject for screen readers, so several on one page are told apart. */
export function AskWinstonButton({ question, about, propertyId, label = 'Ask Winston' }: { question: string | null; about: string; propertyId?: string; label?: string }) {
  const ask = use(AskWinstonContext)
  if (!ask || !question) return null
  return (
    <button type="button" className="chip ask-winston no-print" onClick={() => ask({ question, ...(propertyId ? { propertyId } : {}) })}><Compass aria-hidden="true" focusable="false" className="btn__icon" />
      {label}<span className="visually-hidden"> about {about}</span>
    </button>
  )
}
