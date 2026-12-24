import { useState } from 'react'
import { ListChecks, Share2 } from '../../../shared/ui/icons'
import { CardLink } from './CardLink'

interface NotesProps {
  /** Held by the rail card, so it outlasts a change of card but not a reload. */
  note: string
  onNote: (note: string) => void
  onOpen: (drawer: 'work' | 'collaborate') => void
}

/** The Quick Notes mock: one private note. Making a task of it and sharing it only say what would happen. */
export default function QuickNotes({ note, onNote, onOpen }: NotesProps) {
  const [done, setDone] = useState<'task' | 'share' | null>(null)
  const empty = note.trim() === ''
  return (
    <div className="rail-card__group">
      <p className="rail-card__note"><span className="rail-card__tag">Sample</span> <strong>Private note</strong></p>
      <textarea className="rail-card__input" aria-label="Private note" rows={4} value={note} onChange={(e) => { onNote(e.target.value); setDone(null) }} />
      <p className="rail-card__note">Saved · just now. A sample: it is gone on reload.</p>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={empty} onClick={() => setDone('task')}>
        <ListChecks aria-hidden="true" className="btn__icon" />
        <span>Convert to task</span>
      </button>
      <button type="button" className="rail-card__link rail-card__link--button" disabled={empty} onClick={() => setDone('share')}>
        <Share2 aria-hidden="true" className="btn__icon" />
        <span>Share</span>
      </button>
      <p className="rail-card__note" role="status">{done === 'task' ? 'Task made (pretend).' : done === 'share' ? 'Shared with the team (pretend).' : ''}</p>
      <CardLink label="Open in Work" onClick={() => onOpen('work')} />
      <CardLink label="Open in Collaborate" onClick={() => onOpen('collaborate')} />
    </div>
  )
}
