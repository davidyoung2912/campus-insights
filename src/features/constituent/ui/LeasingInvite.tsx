import { useEffect, useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { inviteSpanPicture, inviteTilesPicture } from '../domain/leasingSupporterPictures'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { acceptPartyInvitation, getPartyInvitation } from '../../../shared/api/leasingApplicationEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field } from '../../../shared/ui/Field'
import { ArrowLeft, LogIn, UserPlus } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { acceptPartySchema, type AcceptPartyValues } from '../domain/leasingApplication'
import { invitationNotice } from '../domain/familyInvite'

/**
 * A co-applicant's or guarantor's invitation (LSG11). Open to anyone holding the link: the token opens one invitation. The invitee reviews what they will and will not see, then makes their OWN
 * account. Accepting does not sign anyone in; the next step is the Campus Leasing sign-in.
 */
export default function LeasingInvite() {
  const { token = '' } = useParams()
  const product = PRODUCTS.leasing
  useEffect(() => { document.title = `Invitation · ${product.name}`; window.scrollTo(0, 0) }, [product.name])
  const preview = useQuery({ queryKey: ['leasing-invitation', token], queryFn: ({ signal }) => getPartyInvitation(token, signal), retry: false })
  const [done, setDone] = useState<{ identifier: string; kind: string; property: string } | null>(null)
  const { register, handleSubmit, setError, formState: { errors } } = useForm<AcceptPartyValues>({
    resolver: zodResolver(acceptPartySchema), defaultValues: { displayName: '', password: '', confirmPassword: '', confirmed: false },
  })
  const accept = useMutation({
    mutationFn: (v: AcceptPartyValues) => acceptPartyInvitation(token, { displayName: v.displayName, password: v.password, confirmed: v.confirmed }),
    onSuccess: (r) => setDone({ identifier: r.data.signInIdentifier, kind: r.data.kindLabel, property: r.data.propertyName }),
    onError: (e) => {
      const fields = isApiError(e) ? e.fieldErrors : undefined
      for (const key of ['displayName', 'password', 'confirmed'] as const) {
        const message = fields?.[key]?.[0]
        if (message) setError(key, { message })
      }
    },
  })

  const header = (
    <>
      <Logo className="signin__logo" decorative product="leasing" />
      <h1 className="visually-hidden">Campus Leasing invitation</h1>
    </>
  )
  if (preview.isPending) return <main className="page signin" id="main" tabIndex={-1}>{header}<Skeleton height="8rem" /></main>
  if (preview.isError || !preview.data) {
    const missing = isApiError(preview.error) && preview.error.code === 'notFound'
    return (
      <main className="page signin" id="main" tabIndex={-1}>
        {header}
        <Banner kind="warning" title={missing ? 'We could not find this invitation' : 'The invitation could not be loaded'}>
          <p>{missing ? 'Check the link, or ask the person who invited you for a new one. Nothing was changed.' : 'The server could not be reached. Try again in a moment.'}</p>
        </Banner>
        <p className="signin__learn row"><LinkButton icon={ArrowLeft} to={product.signInPath} variant="secondary">Campus Leasing sign-in</LinkButton></p>
      </main>
    )
  }
  const inv = preview.data.data
  const notice = invitationNotice(inv.status as 'PENDING' | 'ACCEPTED' | 'EXPIRED' | 'REVOKED')
  if (done) {
    return (
      <main className="page signin" id="main" tabIndex={-1}>
        {header}
        <Banner kind="success" title="Your account is ready">
          <p>You joined as {done.kind.toLowerCase()} on an application for {done.property}. Sign in with <strong>{done.identifier}</strong> and the password you just chose.</p>
        </Banner>
        <p className="signin__learn row"><LinkButton icon={LogIn} to={product.signInPath}>Go to sign-in</LinkButton></p>
      </main>
    )
  }
  const problems = [errors.displayName?.message, errors.password?.message, errors.confirmPassword?.message, errors.confirmed?.message].filter((x): x is string => !!x)
  const serverProblem = accept.isError ? (isApiError(accept.error) ? (accept.error.code === 'invalid' ? '' : accept.error.message) : 'That did not work and nothing was changed. Try again.') : ''
  return (
    <main className="page signin family-invite" id="main" tabIndex={-1}>
      {header}
      <p className="signin__tagline">{product.tagline}<span className="signin__slogan">{product.slogan}</span></p>
      <Card>
        <h2>{inv.kindLabel} · {inv.propertyName}</h2>
        <p className="muted">{inv.applicantName} invited {inv.inviteeEmailMasked}.</p>
        <Banner kind={notice.open ? 'info' : 'warning'} title={notice.title}><p>{notice.body}</p></Banner>
        <Picture id="leasing-invite-ends" data={inviteSpanPicture(inv)} points={[]} />
        <Picture id="leasing-invite-sees" data={inviteTilesPicture(inv)} points={[]} />
        <section aria-labelledby="li-see-h">
          <h3 id="li-see-h">What you will see</h3>
          <ul>{inv.willSee.map((s) => <li key={s}>{s}</li>)}</ul>
          <h3 id="li-not-h">What stays private</h3>
          <ul aria-labelledby="li-not-h">{inv.willNotSee.map((s) => <li key={s}>{s}</li>)}</ul>
        </section>
      </Card>
      {notice.open ? (
        <Card>
          <Banner kind="info" title="Demonstration only"><p>{inv.simulationNote}</p></Banner>
          <ErrorSummary title="Please fix the following" errors={[...problems, ...(serverProblem ? [serverProblem] : [])]} />
          <form onSubmit={(e) => void handleSubmit((v) => accept.mutate(v))(e)} noValidate>
            <Field label="Your name" autoComplete="name" error={errors.displayName?.message} {...register('displayName')} />
            <Field label="Choose a password" reveal autoComplete="new-password" hint="At least 12 characters. This is your own account." error={errors.password?.message} {...register('password')} />
            <Field label="Repeat the password" reveal autoComplete="new-password" error={errors.confirmPassword?.message} {...register('confirmPassword')} />
            <label className="choice"><input type="checkbox" {...register('confirmed')} /><span>I have read what I will and will not see.</span></label>
            <Button icon={UserPlus} type="submit" block disabled={accept.isPending}>{accept.isPending ? 'Creating your account…' : 'Accept and create my account'}</Button>
          </form>
        </Card>
      ) : (
        <p className="signin__learn row"><LinkButton icon={LogIn} to={product.signInPath}>Campus Leasing sign-in</LinkButton></p>
      )}
    </main>
  )
}
