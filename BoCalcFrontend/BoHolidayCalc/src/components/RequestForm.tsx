import { useEffect, useState, type FormEvent } from 'react'
import { HolidayAccount } from '../api/api'
import { holidayCalcApi } from '../api/client'
import type { HolidayRequestDto, RequestPreviewDto } from '../types'
import { formatDate, formatDecimal } from '../utils/format'

function toIsoDate(date: Date): string {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function initialDates() {
  const from = new Date()
  from.setDate(from.getDate() + 1)
  const to = new Date(from)
  to.setDate(to.getDate() + 3)
  return { from: toIsoDate(from), to: toIsoDate(to) }
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback
}

interface PreviewState {
  key: string
  data: RequestPreviewDto
}

export function RequestForm({
  onSubmitted,
}: {
  onSubmitted: (request: HolidayRequestDto) => void
}) {
  const initial = initialDates()
  const [account, setAccount] = useState<HolidayAccount>(HolidayAccount.Weeks1To5)
  const [from, setFrom] = useState(initial.from)
  const [to, setTo] = useState(initial.to)
  const [note, setNote] = useState('')
  const [previewState, setPreviewState] = useState<PreviewState | null>(null)
  const [previewing, setPreviewing] = useState(false)
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  const key = `${account}|${from}|${to}`
  const preview = previewState?.key === key ? previewState.data : null
  const canSubmit =
    preview !== null && preview.violations.length === 0 && !submitting

  useEffect(() => {
    if (!from || !to || from > to) {
      return
    }

    let cancelled = false
    const timer = window.setTimeout(() => {
      void (async () => {
        setPreviewing(true)
        try {
          const result = await holidayCalcApi.preview({ account, from, to })
          if (!cancelled) {
            setPreviewState({ key, data: result })
            setError('')
          }
        } catch (previewError: unknown) {
          if (!cancelled) {
            setPreviewState(null)
            setError(
              errorMessage(previewError, 'Forhåndsvisning kunne ikke beregnes.'),
            )
          }
        } finally {
          if (!cancelled) {
            setPreviewing(false)
          }
        }
      })()
    }, 250)

    return () => {
      cancelled = true
      window.clearTimeout(timer)
    }
  }, [account, from, to, key])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!canSubmit) {
      return
    }

    setSubmitting(true)
    setError('')
    setSuccess('')

    try {
      const created = await holidayCalcApi.submit({
        account,
        from,
        to,
        note: note.trim() || null,
      })
      onSubmitted(created)
      setSuccess('Din ferieansøgning er sendt til godkendelse.')
      setNote('')
    } catch (submitError: unknown) {
      setError(errorMessage(submitError, 'Ansøgningen kunne ikke sendes.'))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <section className="panel ansogning">
      <div className="panel-header">
        <div>
          <h2>Ny ferieansøgning</h2>
          <p className="panel-beskrivelse">
            Se pris og eventuelle advarsler, før du sender ansøgningen.
          </p>
        </div>
        {previewing && <span className="spinner-tekst">Beregner…</span>}
      </div>

      <form className="formular" onSubmit={handleSubmit}>
        <div className="formular-række">
          <label>
            <span>Feriekonto</span>
            <select
              value={account}
              onChange={(event) =>
                setAccount(event.target.value as HolidayAccount)
              }
            >
              <option value={HolidayAccount.Weeks1To5}>Uger 1–5</option>
              <option value={HolidayAccount.Week6}>6. ferieuge</option>
            </select>
          </label>
          <label>
            <span>Fra</span>
            <input
              type="date"
              value={from}
              onChange={(event) => setFrom(event.target.value)}
              required
            />
          </label>
          <label>
            <span>Til</span>
            <input
              type="date"
              value={to}
              onChange={(event) => setTo(event.target.value)}
              required
            />
          </label>
        </div>

        <label>
          <span>Note (valgfrit)</span>
          <input
            type="text"
            value={note}
            onChange={(event) => setNote(event.target.value)}
            placeholder="F.eks. sommerferie"
            maxLength={200}
          />
        </label>

        {preview && (
          <div className="forhaandsvisning">
            <div className="forhaandsvisning-tal">
              <div>
                <span>Pris</span>
                <strong>{formatDecimal(preview.costHours)} timer</strong>
              </div>
              <div>
                <span>Arbejdsdage</span>
                <strong>{preview.workingDays}</strong>
              </div>
              <div>
                <span>Saldo før</span>
                <strong>{formatDecimal(preview.balanceBefore)}</strong>
              </div>
              <div>
                <span>Saldo efter</span>
                <strong>{formatDecimal(preview.balanceAfter)}</strong>
              </div>
              <div>
                <span>Prognose 31. aug.</span>
                <strong>{formatDecimal(preview.projectedAtAug31)}</strong>
              </div>
            </div>

            {preview.workingDates.length > 0 && (
              <p className="forhaandsvisning-datoer">
                Feriedage: {preview.workingDates.map(formatDate).join(', ')}
              </p>
            )}

            {preview.violations.length > 0 && (
              <ul className="advarsler">
                {preview.violations.map((violation) => (
                  <li key={violation}>{violation}</li>
                ))}
              </ul>
            )}
          </div>
        )}

        {error && <p className="fejl">{error}</p>}
        {success && <p className="succes">{success}</p>}

        <button type="submit" className="knap knap-primaer" disabled={!canSubmit}>
          {submitting ? 'Sender…' : 'Send ansøgning'}
        </button>
      </form>
    </section>
  )
}
