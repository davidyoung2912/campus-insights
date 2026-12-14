import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { Link, type LinkProps } from 'react-router'
import type { LucideIcon } from 'lucide-react'
import { titleCase } from './titleCase'

export type ButtonVariant = 'primary' | 'secondary' | 'tertiary' | 'danger'

interface Common {
  variant?: ButtonVariant
  /** Fill the width of the container; the main action on a phone. */
  block?: boolean
  /** An icon to the left of the words. Decorative: the words are the name. */
  icon: LucideIcon
  children: ReactNode
}

type ButtonProps = Common & Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'children'>
type LinkButtonProps = Common & Omit<LinkProps, 'children'>

/** Words in a button read in title case wherever they came from. Plain text is converted; anything else (elements, data) is left as it is. */
const words = (children: ReactNode): ReactNode =>
  typeof children === 'string' ? titleCase(children) : Array.isArray(children) ? children.map((c) => (typeof c === 'string' ? titleCase(c) : c)) : children

const classes = (variant: ButtonVariant, block: boolean | undefined, extra?: string) => ['btn', `btn--${variant}`, block ? 'btn--block' : '', extra ?? ''].filter(Boolean).join(' ')

/** A rounded action. Never leave one disabled without saying why next to it. */
export function Button({ variant = 'primary', block, className, type = 'button', icon: Icon, children, ...rest }: ButtonProps) {
  return (
    <button type={type} className={classes(variant, block, className)} {...rest}>
      <Icon aria-hidden="true" focusable="false" className="btn__icon" />
      {words(children)}
    </button>
  )
}

/** A link that looks like a button, for moving to another screen. */
export function LinkButton({ variant = 'primary', block, className, icon: Icon, children, ...rest }: LinkButtonProps) {
  return (
    <Link className={classes(variant, block, className)} {...rest}>
      <Icon aria-hidden="true" focusable="false" className="btn__icon" />
      {words(children)}
    </Link>
  )
}
