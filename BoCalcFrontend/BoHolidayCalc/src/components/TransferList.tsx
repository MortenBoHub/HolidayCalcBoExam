import { accountLabel, formatDate, formatHours, statusLabel } from '../utils/format'
import type { TransferRequestDto } from '../types'

type Props = {
  transfers: TransferRequestDto[]
  manager?: boolean
  busyId?: string | null
  onDecide?: (id: string, approve: boolean) => void
}

export function TransferList({ transfers, manager = false, busyId = null, onDecide }: Props) {
  if (transfers.length === 0) {
    return <p className="tom-tilstand">Ingen overf�rselsanmodninger.</p>
  }

  return (
    <div className="anmodningsliste">
      {transfers.map((t) => (
        <article key={t.id} className="anmodningskort">
          <div className="anmodnings-top">
            <div>
              <p className="anmodnings-konto">{accountLabel(t.account)}</p>
              <h3>{formatHours(t.hours)}</h3>
            </div>
            <span className={`status-badge status-${t.status.toLowerCase()}`}>{statusLabel(t.status)}</span>
          </div>

          <dl className="anmodnings-detaljer">
            <div><dt>Frist</dt><dd>{formatDate(t.deadlineDate)}</dd></div>
            <div><dt>Nyt forbrugsstart</dt><dd>{formatDate(t.targetUsageStart)}</dd></div>
            <div><dt>Udl�b</dt><dd>{formatDate(t.targetExpiryDate)}</dd></div>
          </dl>

          <p className="anmodnings-note"><strong>Skriftlig aftale:</strong> {t.writtenAgreement ? 'Ja' : 'Nej'}</p>
          {t.note && <p className="anmodnings-note"><strong>Note:</strong> {t.note}</p>}
          {t.decisionNote && <p className="anmodnings-note"><strong>Beslutning:</strong> {t.decisionNote}</p>}

          {manager && t.status === 'Pending' && onDecide && (
            <div className="knap-raekke">
              <button className="knap knap-primaer" disabled={busyId === t.id} onClick={() => onDecide(t.id, true)}>Godkend</button>
              <button className="knap knap-sekundaer" disabled={busyId === t.id} onClick={() => onDecide(t.id, false)}>Afvis</button>
            </div>
          )}
        </article>
      ))}
    </div>
  )
}
