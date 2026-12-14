import { useEffect } from 'react'
import { Companion } from '../../../shared/ui/Companion'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, LogIn } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { PRODUCTS } from '../../../shared/product/product'
import '../../../styles/living.css'

const living = PRODUCTS.living

/** A short stand-in for the Campus Living tour, which arrives in Phase CL6. It says only what exists today. */
export default function LivingAbout() {
  useEffect(() => {
    document.title = `About · ${living.name}`
  }, [])
  return (
    <main className="page signin living-about" id="main" tabIndex={-1}>
      <Logo className="signin__logo" decorative product="living" />
      <h1 className="living-about__title">{living.name}</h1>
      <p className="signin__tagline">{living.tagline}<span className="signin__slogan">{living.slogan}</span></p>
      <div className="living-signin__hello">
        <Companion pose="idea" size={96} product="living" />
        <p>Campus Living is the resident side of this demonstration: a place to pay, fix, book and stay in the loop, following where you are in your lease. The full tour is on its way. Everything here is fictional.</p>
      </div>
      <p className="row">
        <LinkButton icon={LogIn} to={living.signInPath}>Go to sign in</LinkButton>
        <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
      </p>
    </main>
  )
}
