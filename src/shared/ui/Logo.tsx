import logo from '../../assets/campus-insights.webp'

/** The Campus Insights mark (an owl in a navy and silver roundel). The one place the image is used, so it can be swapped in one edit. */
export function Logo({ className, size = 512, decorative }: { className?: string; size?: number; decorative?: boolean }) {
  return <img className={className} src={logo} alt={decorative ? '' : 'Campus Insights'} width={size} height={size} />
}
