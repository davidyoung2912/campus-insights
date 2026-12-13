import logo from '../../assets/campus-insights-signin.webp'
import logoSmall from '../../assets/campus-insights-small.webp'

/**
 * The Campus Insights mark. The one place the images are used, so they can be swapped in one edit. `small` is the 192 px version for corner slots
 * (the app's top bar and left rail, and the About site's header); the default is the 512 px mark for the sign-in page, made from the same artwork (campus-insights-small.png).
 */
export function Logo({ className, size = 512, decorative, small }: { className?: string; size?: number; decorative?: boolean; small?: boolean }) {
  return <img className={className} src={small ? logoSmall : logo} alt={decorative ? '' : 'Campus Insights'} width={size} height={size} />
}
