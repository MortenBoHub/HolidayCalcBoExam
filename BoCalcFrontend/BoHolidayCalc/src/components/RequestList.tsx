import type { HolidayRequestDto } from '../types'
import {
  accountLabel,
  formatDecimal,
  formatPeriod,
  statusClass,
  statusLabel,
} from '../utils/format'

export function RequestList({
  requests,
  manager,
  onDecide,
}: {
  requests: HolidayRequestDto[]
  manager: boolean
  onDecide: (id: string, approve: boolean) => void
}) {
  if (requests.length === 0) {
    return <p className="tom-liste">Der er endnu ikke indsendt ferieansøgninger.</p>
  }

  return (
    <div className="an-soegninger">
      {requests.map((request) => (
        <article className="an-soegning" key={request.id}>
          <div className="an-soegning-hoved">
            <div>
              <p className="an-soegning-konto">{accountLabel(request.account)}</p>
              <p className="an-soegning-periode">
                {formatPeriod(request.from, request.to)}
              </p>
            </div>
            <div className="an-soegning-tal">
              <strong>{formatDecimal(request.costHours)}</strong>
              <span>timer</span>
            </div>
            <span className={statusClass(request.status)}>
              {statusLabel(request.status)}
            </span>
          </div>

          {request.decisionNote && (
            <p className="an-soegning-note">Note: {request.decisionNote}</p>
          )}

          {manager && request.status === 'Pending' && (
            <div className="an-soegning-handlinger">
              <button
                type="button"
                className="knap knap-godkend"
                onClick={() => onDecide(request.id, true)}
              >
                Godkend
              </button>
              <button
                type="button"
                className="knap knap-afvis"
                onClick={() => onDecide(request.id, false)}
              >
                Afvis
              </button>
            </div>
          )}
        </article>
      ))}
    </div>
  )
}
