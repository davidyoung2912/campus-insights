import { useEffect, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { acceptFamilyInvitation, getFamilyInvitation } from '../../../shared/api/familyInvitationEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { PRODUCTS } from '../../../shared/product/product'
import { Picture } from '../../../shared/visual/ui/Picture'
import { invitationTilesPicture } from '../domain/familySharedPictures'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field } from '../../../shared/ui/Field'
import { ArrowLeft, Check, CircleCheck, LogIn, UserPlus } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { acceptSchema, daysLeft, invitationNotice, serverFieldErrors, type AcceptValues } from '../domain/familyInvite'

/**
 * Campus Family invitation and activation (FAM1). Open to anyone holding the link: the token opens one invitation and names no person. The invitee reviews exactly what the
 * relationship allows and leaves out, then makes their OWN account (never the student's). The verification is simulated: the message that would be sent is shown, nothing is sent.
 * Accepting does not sign anyone in; the next step is the Campus Family sign-in.
 */
export default function FamilyInvite() {
  const { token = '' } = useParams()
  const product = PRODUCTS.family
  useEffect(() => { document.title = `Invitation · ${product.name}`; window.scrollTo(0, 0) }, [product.name])
  const preview = useQuery({ queryKey: ['family-invitation', token], queryFn: ({ signal }) => getFamilyInvitation(token, signal), retry: false })
  const [openedAt] = useState(() => new Date())
  const [done, setDone] = useState<{ identifier: string; relationship: string; property: string | null } | null>(null)
  const { register, handleSubmit, setError, formState: { errors } } = useForm<AcceptValues>({
    resolver: zodResolver(acceptSchema), defaultValues: { displayName: '', password: '', confirmPassword: '', verificationCode: '', confirmed: false },
  })
  const accept = useMutation({
    mutationFn: (v: AcceptValues) => acceptFamilyInvitation(token, { displayName: v.displayName, password: v.password, verificationCode: v.verificationCode, confirmed: v.confirmed }),
    onSuccess: (r) => setDone({ identifier: r.data.signInIdentifier, relationship: r.data.relationshipName, property: r.data.propertyName ?? null }),
    onError: (e) => {
      for (const [field, message] of Object.entries(serverFieldErrors(isApiError(e) ? e.fieldErrors : undefined))) setError(field as keyof AcceptValues, { message })
    },
  })

  const header = (
    <>
      <Logo className="signin__logo" decorative product="family" />
      <h1 className="visually-hidden">Campus Family invitation</h1>
    </>
  )
  if (preview.isPending) return <main className="page signin" id="main" tabIndex={-1}>{header}<Skeleton height="8rem" /></main>
  if (preview.isError || !preview.data) {
    const missing = isApiError(preview.error) && preview.error.code === 'notFound'
    return (
      <main className="page signin" id="main" tabIndex={-1}>
        {header}
        <Banner kind="warning" title={missing ? 'We could not find this invitation' : 'The invitation could not be loaded'}>
          <p>{missing ? 'Check the link you were sent, or ask the property team for a new one. Nothing was changed.' : 'The server could not be reached. Try again in a moment.'}</p>
        </Banner>
        <p className="signin__learn row">
          {!missing && <Button icon={LogIn} variant="secondary" onClick={() => void preview.refetch()}>Try again</Button>}
          <LinkButton icon={ArrowLeft} to={product.signInPath} variant="secondary">Campus Family sign-in</LinkButton>
        </p>
      </main>
    )
  }
  const inv = preview.data.data
  const notice = invitationNotice(inv.status)
  if (done) {
    return (
      <main className="page signin" id="main" tabIndex={-1}>
        {header}
        <Banner kind="success" title="Your account is ready">
          <p>You are now {done.relationship.toLowerCase()}{done.property ? ` for a resident at ${done.property}` : ''}. Sign in with <strong>{done.identifier}</strong> and the password you just chose.</p>
        </Banner>
        <p className="signin__learn row"><LinkButton icon={LogIn} to={product.signInPath}>Go to sign-in</LinkButton></p>
      </main>
    )
  }
  const problems = [errors.displayName?.message, errors.password?.message, errors.confirmPassword?.message, errors.verificationCode?.message, errors.confirmed?.message].filter((x): x is string => !!x)
  const serverProblem = accept.isError && !isApiError(accept.error) ? 'That did not work and nothing was changed. Try again.'
    : accept.isError && isApiError(accept.error) && accept.error.code !== 'invalid' ? accept.error.message : ''
  return (
    <main className="page signin family-invite" id="main" tabIndex={-1}>
      {header}
      <p className="signin__tagline">{product.tagline}<span className="signin__slogan">{product.slogan}</span></p>
      <Picture id="family-invite-scope" data={invitationTilesPicture(inv)} points={[]} />
      <Card>
        <h2>{inv.relationshipName}{inv.propertyName ? ` · ${inv.propertyName}` : ''}</h2>
        <p className="muted">Offered to {inv.inviteeEmailMasked}{inv.status === 'PENDING' ? `. Open for ${daysLeft(inv.expiresAtUtc, openedAt)} more days.` : '.'}</p>
        <Banner kind={notice.open ? 'info' : 'warning'} title={notice.title}><p>{notice.body}</p></Banner>
        <section aria-labelledby="fi-see-h">
          <h3 id="fi-see-h">What you will see</h3>
          <ul>{inv.willSee.map((s) => <li key={s}>{s}</li>)}</ul>
          <h3 id="fi-not-h">What stays private</h3>
          <ul aria-labelledby="fi-not-h">{inv.willNotSee.map((s) => <li key={s}>{s}</li>)}</ul>
        </section>
      </Card>
      {notice.open ? (
        <Card>
          <Banner kind="info" title="Demonstration only"><p>{inv.simulatedMessage}</p></Banner>
          <ErrorSummary title="Please fix the following" errors={[...problems, ...(serverProblem ? [serverProblem] : [])]} />
          <form onSubmit={(e) => void handleSubmit((v) => accept.mutate(v))(e)} noValidate>
            <Field label="Your name" autoComplete="name" error={errors.displayName?.message} {...register('displayName')} />
            <Field label="Verification code" inputMode="numeric" autoComplete="one-time-code" error={errors.verificationCode?.message} {...register('verificationCode')} />
            <Field label="Choose a password" reveal autoComplete="new-password" hint="At least 12 characters. This is your own account, separate from any resident's." error={errors.password?.message} {...register('password')} />
            <Field label="Repeat the password" reveal autoComplete="new-password" error={errors.confirmPassword?.message} {...register('confirmPassword')} />
            <label className="choice"><input type="checkbox" {...register('confirmed')} /><span>I have read what this relationship allows and what stays private.</span></label>
            <Button icon={UserPlus} type="submit" block disabled={accept.isPending}>{accept.isPending ? 'Creating your account…' : 'Accept and create my account'}</Button>
          </form>
        </Card>
      ) : (
        <p className="signin__learn row">
          <LinkButton icon={inv.status === 'ACCEPTED' ? CircleCheck : Check} to={product.signInPath}>Campus Family sign-in</LinkButton>
        </p>
      )}
    </main>
  )
}
