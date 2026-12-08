import { useId, useState, type ComponentPropsWithRef, type SelectHTMLAttributes } from 'react'
import { CircleAlert, Eye, EyeOff } from './icons'

interface FieldProps extends Omit<ComponentPropsWithRef<'input'>, 'id'> {
  label: string
  hint?: string
  /** An error message; shows with an icon and is announced with the field. */
  error?: string
  /** For a password: a button inside the box shows the characters while it is on. Off to start with. */
  reveal?: boolean
  /** Keep the label for assistive technology only, where the control's own value says what it is. */
  bare?: boolean
}

/** A text field with a visible label above it, optional hint, and an inline error. Never uses the placeholder as the label. */
export function Field({ label, hint, error, reveal, bare, ...rest }: FieldProps) {
  const id = useId()
  const [shown, setShown] = useState(false)
  const hintId = `${id}-hint`
  const errorId = `${id}-error`
  const describedBy = [hint ? hintId : '', error ? errorId : ''].filter(Boolean).join(' ') || undefined
  const input = <input id={id} className="field__input" aria-invalid={error ? true : undefined} aria-describedby={describedBy} {...rest} {...(reveal ? { type: shown ? 'text' : 'password', autoCapitalize: 'none', spellCheck: false } : {})} />
  return (
    <div className={bare ? 'field field--bare' : 'field'}>
      <div className="field__top"><label htmlFor={id}>{label}</label></div>
      {hint && <p id={hintId} className="field__hint">{hint}</p>}
      {reveal ? (
        <div className="field__control">
          {input}
          <button type="button" className="field__reveal" aria-pressed={shown} aria-label={shown ? 'Hide password' : 'Show password'} title={shown ? 'Hide password' : 'Show password'} onClick={() => setShown((v) => !v)}>
            {shown ? <EyeOff aria-hidden="true" /> : <Eye aria-hidden="true" />}
          </button>
        </div>
      ) : input}
      {error && (
        <p id={errorId} className="field__error">
          <CircleAlert aria-hidden="true" />
          <span>{error}</span>
        </p>
      )}
    </div>
  )
}

interface SelectFieldProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'id' | 'onChange' | 'value'> {
  label: string
  value: string
  options: readonly { value: string; label: string }[]
  /** The first option, with an empty value, for "no choice" (for example "All regions"). */
  emptyLabel?: string
  onChange: (value: string) => void
  /** Keep the label for assistive technology only, where the chosen option says what it is. */
  bare?: boolean
}

/** A labelled native select. Native controls keep keyboard, screen-reader and mobile behaviour for free. */
export function SelectField({ label, value, options, emptyLabel, onChange, bare, ...rest }: SelectFieldProps) {
  const id = useId()
  return (
    <div className={bare ? 'field field--bare' : 'field'}>
      <div className="field__top"><label htmlFor={id}>{label}</label></div>
      <select id={id} className="field__input" value={value} onChange={(e) => onChange(e.target.value)} {...rest}>
        {emptyLabel !== undefined && <option value="">{emptyLabel}</option>}
        {options.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
      </select>
    </div>
  )
}

/** The list of problems at the top of a form after a failed submit; announced as an alert. */
export function ErrorSummary({ title, errors }: { title: string; errors: readonly string[] }) {
  if (errors.length === 0) return null
  return (
    <div className="error-summary" role="alert">
      <h2>{title}</h2>
      <ul>{errors.map((e) => <li key={e}>{e}</li>)}</ul>
    </div>
  )
}
