import { useEffect, useState } from 'react'
import { holidayCalcApi } from '../api/client'
import type { ProjectionDto } from '../types'
import { formatDecimal } from '../utils/format'

interface ProjectionWidgetProps {
  initialDate: string
}

const accountLabel = (account: string) =>
  account === 'Weeks1To5' ? 'Uger 1–5' : '6. ferieuge'

export function ProjectionWidget({ initialDate }: ProjectionWidgetProps) {
  const [asOfDate, setAsOfDate] = useState(initialDate)
  const [projection, setProjection] = useState<ProjectionDto | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    let cancelled = false

    async function load() {
      if (!asOfDate) return
      setLoading(true)
      setError('')
      try {
        const result = await holidayCalcApi.projection(asOfDate)
        if (!cancelled) {
          setProjection(result)
        }
      } catch (e) {
        if (!cancelled) {
          setError(e instanceof Error ? e.message : 'Kunne ikke hente prognose.')
        }
      } finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    void load()
    return () => {
      cancelled = true
    }
  }, [asOfDate])

  return (
    <article className="panel">
      <div className="panel-header">
        <div>
          <p className="eyebrow">Fremtidig saldo</p>
          <h2 className="panel-title">Se din saldo på en fremtidig dato</h2>
        </div>
      </div>

      <label className="field">
        <span>Vælg dato</span>
        <input
          type="date"
          value={asOfDate}
          onChange={(e) => setAsOfDate(e.target.value)}
        />
      </label>

      {loading && <p className="muted">Henter prognose...</p>}
      {error && <p className="error-banner">{error}</p>}

      {projection && (
        <div className="balance-grid" style={{ marginTop: '1rem' }}>
          {projection.accounts.map((account) => (
            <div key={account.account} className="balance-card">
              <p className="eyebrow">{accountLabel(account.account)}</p>
              <h3 className="balance-value">{formatDecimal(account.projectedHours)} timer</h3>
              <p className="balance-subtitle">
                {formatDecimal(account.dayEquivalent)} dage · maks. {account.maxConsecutiveWorkingDays} arbejdsdage fra datoen
              </p>
              <p className="muted" style={{ marginTop: '0.5rem' }}>
                Nuværende saldo: {formatDecimal(account.currentHours)} timer
              </p>
            </div>
          ))}
        </div>
      )}
    </article>
  )
}
