import { useState } from 'react'
import { useLocation } from 'react-router'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, ArrowRight, Calculator, Copy, LogIn, RotateCcw, Workflow } from '../../../shared/ui/icons'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import type { SitePage } from '../domain/content'
import { STORY_CHART, STORY_STEPS } from '../domain/preview'
import { FIELDS, figuresFromHash, figuresToHash, formatMoney, startingInputs, VALUE_LEVERS, valueLines } from '../domain/value'
import { Band, Hero } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { SampleWorkspace } from './SampleWorkspace'

export function Story({ page }: { page: SitePage }) {
  const [at, setAt] = useState(0)
  const step = STORY_STEPS[at]!
  return (
    <>
      <Hero page={page} pose="searching" kicker="One story" logo={HERO_LOGOS.story} />
      <Band id="story" title="From a warning to a result" lead="Seven steps, three people, one property. The property and every figure are made up.">
        <ol className="mk-story__steps">
          {STORY_STEPS.map((s, i) => (
            <li key={s.id}><button type="button" className="chip" aria-current={i === at ? 'step' : undefined} aria-pressed={i === at} onClick={() => setAt(i)}><span className="mk-story__n btn__icon" aria-hidden="true">{i + 1}</span>{s.title}</button></li>
          ))}
        </ol>
        <section className="mk-story" aria-live="polite" aria-labelledby="story-step">
          <div>
            <p className="mk-tag">Step {at + 1} of {STORY_STEPS.length} · {step.who} · {step.where}</p>
            <h3 id="story-step">{step.title}</h3>
            <p>{step.text}</p>
            <p className="mk-story__value">{step.value}</p>
          </div>
          <div className="mk-story__screen">
            <ul>{step.screen.map((l) => <li key={l}>{l}</li>)}</ul>
            {step.chart && <SampleWorkspace><ChartWidget chart={{ widgetType: 'LINE', title: 'Leased occupancy, this term and last', series: STORY_CHART }} /></SampleWorkspace>}
          </div>
        </section>
        <div className="row mk-story__nav">
          <Button icon={ArrowLeft} variant="secondary" disabled={at === 0} onClick={() => setAt(at - 1)}>Back</Button>
          {at < STORY_STEPS.length - 1
            ? <Button icon={ArrowRight} onClick={() => setAt(at + 1)}>Next step</Button>
            : <LinkButton icon={LogIn} to="/sign-in">Try it in the demo</LinkButton>}
        </div>
      </Band>
      <Band id="more-stories" title="More stories" lead="Six more, through the newer parts of the work, each with the account to sign in as.">
        <div className="row"><LinkButton icon={Workflow} to="/about/walkthroughs">Walkthroughs</LinkButton></div>
      </Band>
      <Band id="worth" tone="warm" title="What is a gap like that worth?" lead="Put your own beds and rent into the calculator.">
        <div className="row"><LinkButton icon={Calculator} to="/about/value">Work it out</LinkButton></div>
      </Band>
    </>
  )
}

export function Value({ page }: { page: SitePage }) {
  const { hash } = useLocation()
  const [inputs, setInputs] = useState(() => figuresFromHash(hash))
  const [shared, setShared] = useState<{ link: string; copied: boolean } | null>(null)
  const share = async () => {
    const link = `${window.location.origin}/about/value${figuresToHash(inputs)}`
    // Copying needs a secure address; without one the link is shown to copy by hand.
    const copied = await (navigator.clipboard?.writeText(link).then(() => true, () => false) ?? Promise.resolve(false))
    setShared({ link, copied })
  }
  return (
    <>
      <Hero page={page} pose="calculating" kicker="Value" logo={HERO_LOGOS.value} />
      <Band id="yours" title="Your figures" lead="Change anything. The starting values are made up, and nothing you type is saved or sent unless you copy a link and send it.">
        <form className="mk-calc" onSubmit={(e) => e.preventDefault()}>
          {FIELDS.map((f) => (
            <label key={f.key} htmlFor={`calc-${f.key}`}>
              <span>{f.label}</span>
              <input id={`calc-${f.key}`} type="number" inputMode="decimal" min={f.min} max={f.max} step={f.step} value={inputs[f.key]} onChange={(e) => { setInputs({ ...inputs, [f.key]: e.target.value }); setShared(null) }} />
            </label>
          ))}
        </form>
        <div className="row mk-story__nav">
          <Button icon={Copy} onClick={() => void share()}>Copy a link to these figures</Button>
          <Button icon={RotateCcw} variant="secondary" onClick={() => { setInputs(startingInputs()); setShared(null) }}>Reset the figures</Button>
        </div>
        <div role="status">
          {shared && (
            <>
              <p>{shared.copied ? 'Link copied.' : 'Copy this link:'} Your figures are in the link, so anyone who has it can see them.</p>
              {!shared.copied && <p className="mk-link">{shared.link}</p>}
            </>
          )}
        </div>
      </Band>
      <Band id="lines" tone="warm" title="What those changes would be worth" lead="Arithmetic on your assumptions, not a promise. The four are different kinds of money, so they are not added together.">
        <ul className="mk-grid">
          {valueLines(inputs).map((l) => (
            <li key={l.key} className="mk-tile">
              <h3>{l.title}</h3>
              <p className="mk-calc__value">{formatMoney(l.value)}</p>
              <p>{l.working}</p>
              <p className="muted">{l.caution}</p>
              <p className="mk-tile__lead">Where the product helps</p>
              <ul className="mk-checks">{VALUE_LEVERS[l.key]!.map((x) => <li key={x}>{x}</li>)}</ul>
            </li>
          ))}
        </ul>
      </Band>
    </>
  )
}
