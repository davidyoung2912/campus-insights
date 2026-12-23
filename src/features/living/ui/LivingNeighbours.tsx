import { useId, useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import type { AnnouncementsData, BoardData, BoardPostData, ClubsData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Check, Pin, Play, Search, Send, TriangleAlert, Users, X } from '../../../shared/ui/icons'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { boardTilesPicture, clubBarsPicture, clubRingPicture, clubRowId, newsRowId, newsTimelinePicture, postRowId } from '../domain/residentLaterPictures'
import { BOARD_FILTERS, filterPosts, membersText, POST_BODY_MAX, POST_STATE_TONES, POST_TITLE_MAX, postProblem, type BoardFilter } from '../domain/communityLife'
import { longDate } from '../domain/livingNav'
import { useAddPost, useAnnouncements, useBoard, useClubs, useDemoApprovePost, useJoinClub, useLeaveClub, useReportPost, useResolvePost } from '../hooks/useCommunityLife'
import { LivePage, type LiveProps } from './LivePage'

const SUBTEXT: Readonly<Record<string, string>> = {
  announcements: 'News from your building team',
  board: 'Lost and found, swaps and questions',
  clubs: 'Find people who like what you like',
}

const problemOf = (e: unknown) => (e ? (isApiError(e) ? e.message : 'That did not go through. Nothing was changed.') : '')

function Announcements({ d }: { d: AnnouncementsData }) {
  const ask = useHelpAboutPictures()
  const now = d.items.filter((a) => !a.earlier)
  const earlier = d.items.filter((a) => a.earlier)
  const list = (items: typeof d.items) => (
    <ul className="living-checks">
      {items.map((a) => (
        <li key={a.id} id={newsRowId(a.id)} className="living-check">
          <div className="living-check__head">
            {a.pinned && <Pin aria-hidden="true" focusable="false" className="btn__icon" />}
            <strong>{a.title}</strong>
            <span className="badge badge--neutral">{a.categoryLabel}</span>
          </div>
          <p>{a.body}</p>
          <p className="muted">{a.pinned ? 'Pinned. ' : ''}Posted {longDate(a.posted)}</p>
        </li>
      ))}
    </ul>
  )
  return (
    <>
      <Picture id="living-news" data={newsTimelinePicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-an-h"><h2 id="lv-an-h">Latest</h2>{now.length === 0 ? <p>No new announcements.</p> : list(now)}</Card>
      {earlier.length > 0 && <Card labelledBy="lv-an-e"><h2 id="lv-an-e">Earlier</h2>{list(earlier)}</Card>}
    </>
  )
}

function ReportForm({ d, busy, onReport, onClose }: { d: BoardData; busy: boolean; onReport: (reason: string) => void; onClose: () => void }) {
  const id = useId()
  const [reason, setReason] = useState('')
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); if (reason) onReport(reason) }}>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-r`}>Why are you reporting this?</label></div>
        <select id={`${id}-r`} className="field__input" value={reason} onChange={(e) => setReason(e.target.value)}>
          <option value="">Choose a reason</option>
          {d.reportReasons.map((r) => <option key={r.code} value={r.code}>{r.label}</option>)}
        </select>
      </div>
      <div className="row">
        <Button icon={Send} type="submit" disabled={busy || !reason}>Send report</Button>
        <Button icon={X} variant="tertiary" onClick={onClose}>Never mind</Button>
      </div>
    </form>
  )
}

function Post({ p, d, busy, onResolve, onReport, onApprove }: { p: BoardPostData; d: BoardData; busy: boolean; onResolve: (id: string) => void; onReport: (id: string, reason: string) => void; onApprove: (id: string) => void }) {
  const [reporting, setReporting] = useState(false)
  return (
    <li id={postRowId(p.id)} className="living-check">
      <div className="living-check__head">
        <strong>{p.title}</strong>
        <span className="badge badge--neutral">{p.categoryLabel}</span>
        {p.state !== 'PUBLISHED' && <span className={`badge badge--${POST_STATE_TONES[p.state] ?? 'neutral'}`}>{p.stateLabel}</span>}
        {p.mine && <span className="badge badge--info">Yours</span>}
      </div>
      <p>{p.body}</p>
      <p className="muted">Posted {longDate(p.posted)}{p.mine ? '' : ' by a neighbour'}{p.reported ? '. You reported this.' : ''}</p>
      <div className="row">
        {p.canResolve && <Button icon={Check} variant="secondary" disabled={busy} onClick={() => onResolve(p.id)}>Close this post</Button>}
        {p.canDemoApprove && <Button icon={Play} variant="tertiary" disabled={busy} onClick={() => onApprove(p.id)}>Demonstration: property team approves</Button>}
        {p.canReport && !reporting && <Button icon={TriangleAlert} variant="tertiary" disabled={busy} onClick={() => setReporting(true)}>Report</Button>}
      </div>
      {reporting && <ReportForm d={d} busy={busy} onClose={() => setReporting(false)} onReport={(reason) => { onReport(p.id, reason); setReporting(false) }} />}
    </li>
  )
}

function NewPost({ d, busy, onAdd }: { d: BoardData; busy: boolean; onAdd: (x: { category: string; title: string; body: string }) => void }) {
  const id = useId()
  const [category, setCategory] = useState(d.categories[0]?.code ?? 'ASK')
  const [title, setTitle] = useState('')
  const [body, setBody] = useState('')
  const [touched, setTouched] = useState(false)
  const problem = postProblem(title, body)
  const full = d.openMine >= d.maxOpen
  return (
    <form className="stack" noValidate onSubmit={(e) => { e.preventDefault(); setTouched(true); if (!problem && !full) { onAdd({ category, title: title.trim(), body: body.trim() }); setTitle(''); setBody(''); setTouched(false) } }}>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-c`}>Kind of post</label></div>
        <select id={`${id}-c`} className="field__input" value={category} onChange={(e) => setCategory(e.target.value)}>{d.categories.map((c) => <option key={c.code} value={c.code}>{c.label}</option>)}</select>
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-t`}>Title</label></div>
        <input id={`${id}-t`} className="field__input" type="text" autoComplete="off" maxLength={POST_TITLE_MAX} value={title} aria-invalid={touched && problem?.field === 'title' ? true : undefined} onChange={(e) => setTitle(e.target.value)} />
      </div>
      <div className="field">
        <div className="field__top"><label htmlFor={`${id}-b`}>What you want to say</label></div>
        <textarea id={`${id}-b`} className="field__input" rows={3} maxLength={POST_BODY_MAX + 40} value={body} aria-invalid={touched && problem?.field === 'body' ? true : undefined} aria-describedby={`${id}-e`} onChange={(e) => setBody(e.target.value)} />
        <p id={`${id}-e`} className="field__error" role={touched && problem ? 'alert' : undefined}>{touched && problem ? problem.message : `${body.trim().length} of ${POST_BODY_MAX} characters`}</p>
      </div>
      {full && <p className="muted">You have {d.maxOpen} open posts. Close one to add another.</p>}
      <div className="row"><Button icon={Send} type="submit" disabled={busy || full}>Post to the board</Button></div>
    </form>
  )
}

function Board({ d, busy, onAdd, onResolve, onReport, onApprove }: { d: BoardData; busy: boolean; onAdd: (x: { category: string; title: string; body: string }) => void; onResolve: (id: string) => void; onReport: (id: string, reason: string) => void; onApprove: (id: string) => void }) {
  const [filter, setFilter] = useState<BoardFilter>('ALL')
  const shown = filterPosts(d.items, filter)
  const ask = useHelpAboutPictures()
  return (
    <>
      <Banner kind="info" title="Checked before it appears"><p>{d.note}</p></Banner>
      <Picture id="living-board" data={boardTilesPicture(shown)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-bd-h">
        <h2 id="lv-bd-h">Posts</h2>
        <div className="row" role="group" aria-label="Show posts">
          {BOARD_FILTERS.map((f) => <Button key={f.code} icon={Search} variant={f.code === filter ? 'primary' : 'secondary'} aria-pressed={f.code === filter} onClick={() => setFilter(f.code)}>{f.label}</Button>)}
        </div>
        {shown.length === 0 ? <p>Nothing here yet.</p> : <ul className="living-checks">{shown.map((p) => <Post key={p.id} p={p} d={d} busy={busy} onResolve={onResolve} onReport={onReport} onApprove={onApprove} />)}</ul>}
      </Card>
      <Card labelledBy="lv-bdn-h"><h2 id="lv-bdn-h">Add a post</h2><NewPost d={d} busy={busy} onAdd={onAdd} /></Card>
    </>
  )
}

function Clubs({ d, busy, onJoin, onLeave }: { d: ClubsData; busy: boolean; onJoin: (id: string) => void; onLeave: (id: string) => void }) {
  const ask = useHelpAboutPictures()
  return (
    <>
      <Banner kind="info" title="Join as many as you like, up to a few"><p>You are in {d.joined} of {d.maxClubs} clubs. Members are counted, never listed.</p></Banner>
      <Picture id="living-clubs-joined" data={clubRingPicture(d)} points={[]} onAsk={ask} />
      <Picture id="living-clubs-members" data={clubBarsPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="lv-cl-h">
        <h2 id="lv-cl-h">Clubs at your building</h2>
        {d.items.length === 0 ? <p>No clubs yet.</p> : (
          <ul className="living-checks">
            {d.items.map((c) => (
              <li key={c.id} id={clubRowId(c.id)} className="living-check">
                <div className="living-check__head"><strong>{c.name}</strong>{c.mine && <span className="badge badge--good">Joined</span>}<span className="muted">{membersText(c.members)}</span></div>
                <p>{c.blurb}</p>
                <p className="muted">{c.meets}</p>
                <div className="row">
                  {c.mine ? <Button icon={X} variant="tertiary" disabled={busy} onClick={() => onLeave(c.id)}>Leave</Button> : <Button icon={Users} disabled={busy || d.joined >= d.maxClubs} onClick={() => onJoin(c.id)}>Join</Button>}
                </div>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </>
  )
}

/** Announcements, the resident board (with lost and found) and clubs: three pages in the Neighbours tab. The server decides what is visible and every limit. */
export default function LivingNeighbours({ tab, page }: LiveProps) {
  const subtext = SUBTEXT[page.key] ?? ''
  const an = useAnnouncements()
  const bd = useBoard(), add = useAddPost(), resolve = useResolvePost(), report = useReportPost(), approve = useDemoApprovePost()
  const cl = useClubs(), join = useJoinClub(), leave = useLeaveClub()
  const q = page.key === 'announcements' ? an : page.key === 'board' ? bd : cl
  if (q.status === 'pending') return <LivePage tab={tab} page={page} subtext={subtext}><PageLoading label="Loading" /></LivePage>
  if (q.status === 'error' || !q.data) return <LivePage tab={tab} page={page} subtext={subtext}><Banner kind="warning" title="This page could not load"><p>Nothing was changed. Try again in a moment.</p></Banner></LivePage>
  const problem = problemOf(page.key === 'board' ? (add.error ?? resolve.error ?? report.error ?? approve.error) : page.key === 'clubs' ? (join.error ?? leave.error) : null)
  const boardBusy = add.isPending || resolve.isPending || report.isPending || approve.isPending
  return (
    <LivePage tab={tab} page={page} subtext={subtext}>
      {problem && <div role="alert"><Banner kind="warning" title="Not saved"><p>{problem}</p></Banner></div>}
      {page.key === 'announcements' && <Announcements d={an.data!} />}
      {page.key === 'board' && <Board d={bd.data!} busy={boardBusy} onAdd={(x) => add.mutate(x)} onResolve={(id) => resolve.mutate(id)} onReport={(id, reason) => report.mutate({ id, body: { reason } })} onApprove={(id) => approve.mutate(id)} />}
      {page.key === 'clubs' && <Clubs d={cl.data!} busy={join.isPending || leave.isPending} onJoin={(id) => join.mutate(id)} onLeave={(id) => leave.mutate(id)} />}
    </LivePage>
  )
}

