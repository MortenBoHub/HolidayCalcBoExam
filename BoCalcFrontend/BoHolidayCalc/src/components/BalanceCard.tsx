import { formatDecimal } from '../utils/format'

export function BalanceCard({
  title,
  hours,
  subtitle,
  tone,
}: {
  title: string
  hours: number
  subtitle: string
  tone: 'blue' | 'green'
}) {
  const days = hours / 7.4

  return (
    <article className={`balance-card balance-card-${tone}`}>
      <p className="balance-card-title">{title}</p>
      <p className="balance-card-value">{formatDecimal(hours)}</p>
      <p className="balance-card-unit">timer</p>
      <p className="balance-card-days">
        {formatDecimal(days)} dage à 7,4 timer
      </p>
      <p className="balance-card-subtitle">{subtitle}</p>
    </article>
  )
}
