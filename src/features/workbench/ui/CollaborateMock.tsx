import { Button } from '../../../shared/ui/Button'
import { ArrowLeftRight, Compass, Gavel, Link2, Send } from '../../../shared/ui/icons'
import { COLLABORATE, initials } from '../domain/sample'
import { Section } from './parts'

export function CollaborateMock() {
  const { anchor, thread } = COLLABORATE
  return (
    <>
      <article className="wb-card wb-card--risk">
        <p className="wb-pill"><Link2 aria-hidden="true" />About this figure</p>
        <h4>{anchor.title}</h4>
        <p className="wb-meta">{anchor.where}</p>
      </article>

      <Section title="Thread" count={thread.length}>
        <ol className="wb-thread">
          {thread.map((m) => (
            m.kind === 'comment' ? (
              <li key={m.when} className={m.mention ? 'wb-comment wb-comment--mention' : 'wb-comment'}>
                <span className="wb-avatar" aria-hidden="true">{initials(m.who)}</span>
                <div>
                  <p className="wb-meta"><strong>{m.who}</strong> · {m.when}</p>
                  {m.mention && <p className="wb-pill wb-pill--warning">Mentions you</p>}
                  <p>{m.text}</p>
                </div>
              </li>
            ) : (
              <li key={m.when} className={`wb-event wb-event--${m.kind}`}>
                {m.kind === 'decision' ? <Gavel aria-hidden="true" /> : <ArrowLeftRight aria-hidden="true" />}
                <div>
                  <p className="wb-meta">{m.kind === 'decision' ? 'Recorded decision' : 'Handoff'} · {m.who} · {m.when}</p>
                  <p><strong>{m.text}</strong></p>
                </div>
              </li>
            )
          ))}
        </ol>
      </Section>

      <div className="wb-composer">
        <label htmlFor="wb-reply">Reply</label>
        <textarea id="wb-reply" rows={2} readOnly placeholder="Write a reply, @ to mention someone" />
        <div className="wb-actions">
          <Button icon={Send} className="btn--small">Send</Button>
          <Button icon={Gavel} variant="secondary" className="btn--small">Record decision</Button>
        </div>
      </div>

      <Button icon={Compass} variant="secondary" block>Ask Winston to sum up the thread</Button>
    </>
  )
}
