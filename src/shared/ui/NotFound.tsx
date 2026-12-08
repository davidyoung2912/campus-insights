import { LinkButton } from './Button'
import { PageHeader } from './PageHeader'
import { House } from './icons'

/** Shown for an address that matches no screen. Also what an out-of-scope item looks like, so it never confirms that something exists. */
export function NotFound() {
  return (
    <>
      <PageHeader title="Page not found" subtext="That page does not exist, or you do not have access to it." back />
      <div className="page">
        <LinkButton icon={House} to="/">Go to Home</LinkButton>
      </div>
    </>
  )
}
