import { useId, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ArrowRight, MessageCircleQuestion, RefreshCw, Send, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import {
  answerCount, EMPTY_ANSWER_FILTER, EMPTY_QUESTION, filterAnswers, nextPageLabel, nextPageRoute, noteCounter, NOTE_MAX, questionSchema, serverQuestionErrors, type AnswerFilter, type QuestionValues,
} from '../domain/leasingAsk'
import { FOLLOW_UPS } from '../domain/leasingBrowse'
import { useLeadChallenge, useLeasingAnswers, useLeasingProperties, useSubmitQuestion } from '../hooks/useLeasingPublic'

function Failed({ retry, what }: { retry: () => void; what: string }) {
  return (
    <Banner kind="warning" title={`${what} could not load`} action={<Button icon={RefreshCw} variant="secondary" onClick={retry}>Try again</Button>}>
      <p>The server could not be reached. Nothing was changed.</p>
    </Banner>
  )
}

/** Ask a question (LSG3): approved answers only, fixed words filtered by topic and typed words. Nothing here is written on the spot, and a person is one step away. */
export function LeasingQuestionsPage() {
  const q = useLeasingAnswers()
  const [f, setF] = useState<AnswerFilter>(EMPTY_ANSWER_FILTER)
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data) return <Failed what="The answers" retry={() => void q.refetch()} />
  const d = q.data.data
  const shown = filterAnswers(d.answers, f)
  const filtered = f.topic !== '' || f.text.trim() !== ''
  return (
    <>
      <Card labelledBy="ls-ask-h">
        <h2 id="ls-ask-h">Approved answers</h2>
        <p className="muted">These are fixed answers a person approved. They do not promise a bed, a price, a discount or a lease term. {d.assistantNote}</p>
        <form role="search" onSubmit={(e) => e.preventDefault()}>
          <SelectField label="Topic" value={f.topic} emptyLabel="Any topic" options={d.topics.filter((t) => d.answers.some((a) => a.topic === t.code)).map((t) => ({ value: t.code, label: t.label }))} onChange={(v) => setF({ ...f, topic: v })} />
          <Field label="Words in your question" type="search" value={f.text} onChange={(e) => setF({ ...f, text: e.target.value })} />
          {filtered && <Button icon={X} variant="secondary" onClick={() => setF(EMPTY_ANSWER_FILTER)}>Clear</Button>}
        </form>
        <p role="status" aria-live="polite">{answerCount(shown.length)}</p>
      </Card>
      <ul className="leasing-results" aria-label="Approved answers">
        {shown.map((a) => {
          const route = nextPageRoute(a.nextPage)
          return (
            <li key={a.code}>
              <Card labelledBy={`ls-a-${a.code}`}>
                <h3 id={`ls-a-${a.code}`}>{a.question}</h3>
                <p>{a.answer}</p>
                <p className="muted">{a.topicLabel}{route ? <> · <Link to={route}>{nextPageLabel(a.nextPage)}</Link></> : null}</p>
              </Card>
            </li>
          )
        })}
      </ul>
      <Card labelledBy="ls-hand-h">
        <h2 id="ls-hand-h">Not here?</h2>
        <p>{d.handOffNote}</p>
        <p><LinkButton icon={ArrowRight} to={`/leasing/ask/person${f.topic ? `?topic=${encodeURIComponent(f.topic)}` : ''}`}>Ask a person</LinkButton></p>
      </Card>
    </>
  )
}

/** Talk to a person (LSG3): a fixed topic, a short plain note, how to reach you and consent. Nothing is sent; the receipt says so and promises no reply time. */
export function LeasingPersonPage() {
  const [params] = useSearchParams()
  const answers = useLeasingAnswers()
  const props = useLeasingProperties()
  const challenge = useLeadChallenge(true)
  const submit = useSubmitQuestion()
  const noteId = useId()
  const [receipt, setReceipt] = useState<string | null>(null)
  const [trap, setTrap] = useState('')
  const { register, handleSubmit, setError, setValue, control, formState: { errors } } = useForm<QuestionValues>({
    resolver: zodResolver(questionSchema), defaultValues: { ...EMPTY_QUESTION, topic: params.get('topic') ?? '', propertyId: params.get('property') ?? '' },
  })
  const topic = useWatch({ control, name: 'topic' })
  const propertyId = useWatch({ control, name: 'propertyId' })
  const followUp = useWatch({ control, name: 'followUp' })
  const note = useWatch({ control, name: 'note' })
  const c = challenge.data?.data
  if (answers.isPending) return <Skeleton height="10rem" />
  if (answers.isError || !answers.data) return <Failed what="The form" retry={() => void answers.refetch()} />
  const d = answers.data.data
  const send = (v: QuestionValues) => {
    if (!c) return
    submit.mutate({
      propertyId: v.propertyId === '' ? null : v.propertyId, topic: v.topic, note: v.note.trim() === '' ? null : v.note, givenName: v.givenName, email: v.email, phone: v.phone === '' ? null : v.phone,
      followUp: v.followUp, consent: v.consent, consentVersion: c.consentVersion, challenge: c.token, website: trap,
    }, {
      onSuccess: (r) => setReceipt(r.data.message),
      onError: (e) => {
        for (const [field, message] of Object.entries(serverQuestionErrors(isApiError(e) ? e.fieldErrors : undefined))) if (field !== 'challenge') setError(field as keyof QuestionValues, { message })
        void challenge.refetch()
      },
    })
  }
  if (receipt) return <Banner kind="success" title="Your question is saved"><p>{receipt}</p></Banner>
  const problems = [errors.topic?.message, errors.note?.message, errors.givenName?.message, errors.email?.message, errors.phone?.message, errors.followUp?.message, errors.consent?.message].filter((x): x is string => !!x)
  const sv = submit.isError ? (isApiError(submit.error) ? (serverQuestionErrors(submit.error.fieldErrors).challenge ?? (submit.error.code === 'invalid' ? '' : submit.error.message)) : 'That did not work and nothing was saved. Try again.') : ''
  return (
    <Card labelledBy="ls-person-h">
      <h2 id="ls-person-h"><MessageCircleQuestion className="btn__icon" aria-hidden="true" /> Ask a person</h2>
      <p className="muted">{d.handOffNote} Please do not put health, money or identity details in the note.</p>
      {challenge.isError && <Failed what="The form" retry={() => void challenge.refetch()} />}
      <ErrorSummary title="Please fix the following" errors={[...problems, ...(sv ? [sv] : [])]} />
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate>
        <SelectField label="What is it about?" value={topic} emptyLabel="Choose a topic" options={d.topics.map((t) => ({ value: t.code, label: t.label }))} onChange={(v) => setValue('topic', v)} />
        <SelectField label="Which property? (optional)" value={propertyId} emptyLabel="Not about one property" options={(props.data?.data.properties ?? []).map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => setValue('propertyId', v)} />
        <div className="field">
          <div className="field__top"><label htmlFor={noteId}>Your question in a few words (optional)</label></div>
          <p className="field__hint">{noteCounter(note)}. Plain words, no email address or phone number.</p>
          <textarea id={noteId} className="field__input" rows={3} maxLength={NOTE_MAX} aria-invalid={errors.note ? true : undefined} {...register('note')} />
        </div>
        <Field label="First name" autoComplete="given-name" error={errors.givenName?.message} {...register('givenName')} />
        <Field label="Email address" inputMode="email" autoComplete="email" autoCapitalize="none" spellCheck={false} error={errors.email?.message} {...register('email')} />
        <SelectField label="How should we follow up?" value={followUp} options={FOLLOW_UPS} onChange={(v) => setValue('followUp', v as QuestionValues['followUp'])} />
        {followUp === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" error={errors.phone?.message} {...register('phone')} />}
        <div aria-hidden="true" style={{ position: 'absolute', left: '-10000px', width: 1, height: 1, overflow: 'hidden' }}>
          <label>Leave this empty<input type="text" aria-label="Leave this empty" tabIndex={-1} autoComplete="off" value={trap} onChange={(e) => setTrap(e.target.value)} /></label>
        </div>
        <label className="choice"><input type="checkbox" {...register('consent')} /><span>{c?.consentText ?? 'Loading the wording…'}</span></label>
        {errors.consent?.message && <p role="alert" className="field__error">{errors.consent.message}</p>}
        <p className="muted">A simulated check keeps automated forms out. It stays quiet for a person who waits a few seconds before sending.</p>
        <Button icon={Send} type="submit" block disabled={submit.isPending || !c}>{submit.isPending ? 'Saving…' : 'Send my question'}</Button>
      </form>
    </Card>
  )
}
