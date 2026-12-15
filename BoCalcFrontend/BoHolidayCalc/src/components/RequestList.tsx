import { useState } from 'react'
import type { HolidayRequestDto } from '../types'
import {
  accountLabel,
  formatDate,
  formatDecimal,
  formatPeriod,
  statusClass,
  statusLabel,
} from '../utils/format'

export function RequestList({
  requests,
  manager,
  onDecide,
  onCancelRequest,
  onDecideCancellation,
  busyId,
}: {
  requests: HolidayRequestDto[]
  manager: boolean
  onDecide: (id: string, approve: boolean) => void
  onCancelRequest?: (id: string, reason: string) => void
  onDecideCancellation?: (id: string, approve: boolean) => void
  busyId?: string | null
}) {
  const [openCancelId, setOpenCancelId] = useState<string | null>(null)
  const [reasons, setReasons] = useState<Record<string, string>>({})
  const today = new Date().toLocaleDateString('sv-SE')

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

          {request.cancellationReason && (
            <div className="an-soegning-annullering">
              <p>
                <strong>Begrundelse:</strong> {request.cancellationReason}
              </p>
              {request.cancellationRequestedAt && (
                <p>
                  Anmodet den{' '}
                  {formatDate(request.cancellationRequestedAt.slice(0, 10))}
                </p>
              )}
              {request.cancellationDecidedAt && (
                <p>
                  Beslutning den{' '}
                  {formatDate(request.cancellationDecidedAt.slice(0, 10))}
                  {request.cancellationDecisionNote
                    ? ` – ${request.cancellationDecisionNote}`
                    : ''}
                </p>
              )}
              {request.cancelledAt && (
                <p>Ferien blev annulleret den {formatDate(request.cancelledAt.slice(0, 10))}</p>
              )}
            </div>
          )}

          {request.decisionNote && !request.cancellationReason && (
            <p className="an-soegning-note">Note: {request.decisionNote}</p>
          )}

          {manager && request.status === 'Pending' && (
            <div className="an-soegning-handlinger">
              <button
                type="button"
                className="knap knap-godkend"
                disabled={busyId === request.id}
                onClick={() => onDecide(request.id, true)}
              >
                Godkend
              </button>
              <button
                type="button"
                className="knap knap-afvis"
                disabled={busyId === request.id}
                onClick={() => onDecide(request.id, false)}
              >
                Afvis
              </button>
            </div>
          )}

          {manager && request.status === 'CancellationPending' && onDecideCancellation && (
            <div className="an-soegning-handlinger">
              <button
                type="button"
                className="knap knap-godkend"
                disabled={busyId === request.id}
                onClick={() => onDecideCancellation(request.id, true)}
              >
                Godkend annullering
              </button>
              <button
                type="button"
                className="knap knap-afvis"
                disabled={busyId === request.id}
                onClick={() => onDecideCancellation(request.id, false)}
              >
                Afvis annullering
              </button>
            </div>
          )}

          {!manager &&
            request.status === 'Approved' &&
            request.from > today &&
            onCancelRequest && (
              <div className="an-soegning-handlinger">
                {openCancelId !== request.id && (
                  <button
                    type="button"
                    className="knap knap-secondary"
                    onClick={() => setOpenCancelId(request.id)}
                  >
                    Anmod om annullering
                  </button>
                )}
              </div>
            )}

          {!manager && openCancelId === request.id && (
            <div className="an-soegning-annullering-formular">
              <label>
                <span>Begrundelse for annullering</span>
                <textarea
                  rows={2}
                  value={reasons[request.id] ?? ''}
                  onChange={(event) =>
                    setReasons((current) => ({
                      ...current,
                      [request.id]: event.target.value,
                    }))
                  }
                />
              </label>
              <div className="an-soegning-handlinger">
                <button
                  type="button"
                  className="knap knap-primaer"
                  disabled={busyId === request.id}
                  onClick={() => {
                    const reason = (reasons[request.id] ?? '').trim()
                    if (!reason || !onCancelRequest) {
                      return
                    }
                    onCancelRequest(request.id, reason)
                    setOpenCancelId(null)
                  }}
                >
                  Send anmodning
                </button>
                <button
                  type="button"
                  className="knap knap-secondary"
                  onClick={() => setOpenCancelId(null)}
                >
                  Annuller
                </button>
              </div>
            </div>
          )}
        </article>
      ))}
    </div>
  )
}
