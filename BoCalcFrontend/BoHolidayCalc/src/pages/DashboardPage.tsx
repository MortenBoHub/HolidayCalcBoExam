import { useCallback, useEffect, useState } from 'react'
import { HolidayAccount } from '../api/api'
import { holidayCalcApi } from '../api/client'
import { AppHeader } from '../components/AppHeader'
import { BalanceCard } from '../components/BalanceCard'
import { ProjectionWidget } from '../components/ProjectionWidget'
import { RequestForm } from '../components/RequestForm'
import { RequestList } from '../components/RequestList'
import { TransferForm } from '../components/TransferForm'
import { TransferList } from '../components/TransferList'
import type { BalanceDto, HolidayRequestDto, TransferRequestDto } from '../types'

function sumHours(
  balance: BalanceDto | null,
  account: HolidayAccount,
): number {
  if (!balance) {
    return 0
  }

  return balance.lots
    .filter((lot) => lot.account === account)
    .reduce((total, lot) => total + lot.remainingHours, 0)
}

export function DashboardPage({ manager }: { manager: boolean }) {
  const [balance, setBalance] = useState<BalanceDto | null>(null)
  const [requests, setRequests] = useState<HolidayRequestDto[]>([])
  const [transfers, setTransfers] = useState<TransferRequestDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)

  const load = useCallback(async () => {
    try {
      const [currentBalance, currentRequests, currentTransfers] = await Promise.all([
        holidayCalcApi.balance(),
        holidayCalcApi.requests(),
        holidayCalcApi.transfers(),
      ])
      setBalance(currentBalance)
      setRequests(currentRequests)
      setTransfers(currentTransfers)
      setError('')
    } catch (loadError: unknown) {
      setError(
        loadError instanceof Error
          ? loadError.message
          : 'Oversigten kunne ikke indlæses.',
      )
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void load()
    }, 0)
    return () => window.clearTimeout(timer)
  }, [load])

  async function handleDecide(id: string, approve: boolean) {
    setBusyId(id)
    setError('')

    try {
      const note = approve
        ? 'Godkendt i BoHolidayCalc'
        : 'Afvist i BoHolidayCalc'
      if (approve) {
        await holidayCalcApi.approve(id, { note })
      } else {
        await holidayCalcApi.reject(id, { note })
      }
      await load()
    } catch (decisionError: unknown) {
      setError(
        decisionError instanceof Error
          ? decisionError.message
          : 'Beslutningen kunne ikke gemmes.',
      )
    } finally {
      setBusyId(null)
    }
  }

  async function handleCancelRequest(id: string, reason: string) {
    setBusyId(id)
    setError('')

    try {
      await holidayCalcApi.cancel(id, { reason })
      await load()
    } catch (cancelError: unknown) {
      setError(
        cancelError instanceof Error
          ? cancelError.message
          : 'Anmodningen om annullering kunne ikke sendes.',
      )
    } finally {
      setBusyId(null)
    }
  }

  async function handleCancellationDecision(id: string, approve: boolean) {
    setBusyId(id)
    setError('')

    try {
      const note = approve
        ? 'Annullering godkendt i BoHolidayCalc'
        : 'Annullering afvist i BoHolidayCalc'
      if (approve) {
        await holidayCalcApi.approveCancellation(id, { note })
      } else {
        await holidayCalcApi.rejectCancellation(id, { note })
      }
      await load()
    } catch (decisionError: unknown) {
      setError(
        decisionError instanceof Error
          ? decisionError.message
          : 'Beslutningen om annullering kunne ikke gemmes.',
      )
    } finally {
      setBusyId(null)
    }
  }

  if (loading) {
    return <div className="besked">Indlæser oversigt…</div>
  }

  const weeksHours = sumHours(balance, HolidayAccount.Weeks1To5)
  const week6Hours = sumHours(balance, HolidayAccount.Week6)

  return (
    <div className="app-skall">
      <AppHeader />

      <main className="indhold">
        <div className="sidehoved">
          <div>
            <p className="overline">Business Esbjerg</p>
            <h1>{manager ? 'Ferieoverblik' : 'Min ferie'}</h1>
            <p className="undertekst">
              {manager
                ? 'Se din saldo, send ansøgninger og følg dine egne sager. Brug indbakken til at behandle andres ansøgninger.'
                : 'Se din saldo, send ansøgninger og følg deres status.'}
            </p>
          </div>
        </div>

        {error && <p className="fejl">{error}</p>}

        <section className="saldo-sektion">
          <div className="sektion-header">
            <h2>Feriesaldo</h2>
            <p>Aktuelle timer fordelt på de to feriekonti.</p>
          </div>
          <div className="saldo-kort">
            <BalanceCard
              title="Uger 1–5"
              hours={weeksHours}
              subtitle="Optjenes 1. september – 31. august"
              tone="blue"
            />
            <BalanceCard
              title="6. ferieuge"
              hours={week6Hours}
              subtitle="Optjenes i kalenderåret"
              tone="green"
            />
          </div>
        </section>

        <ProjectionWidget initialDate={new Date().toISOString().slice(0, 10)} />

        <div className="dashboard-grid">
          <RequestForm onSubmitted={() => void load()} />

          <section className="panel ansogninger">
            <div className="panel-header">
              <div>
                <h2>Ferieansøgninger</h2>
                <p className="panel-beskrivelse">
                  {manager
                    ? 'Dine egne ansøgninger. Afventende ansøgninger fra andre håndteres i indbakken.'
                    : 'Dine indsendte ansøgninger og deres status.'}
                </p>
              </div>
            </div>
            <RequestList
              requests={requests}
              manager={manager}
              onDecide={(id, approve) => void handleDecide(id, approve)}
              onCancelRequest={(id, reason) => void handleCancelRequest(id, reason)}
              onDecideCancellation={(id, approve) =>
                void handleCancellationDecision(id, approve)
              }
              busyId={busyId}
            />
            {busyId && <p className="spinner-tekst">Gemmer ændring…</p>}
          </section>
        </div>

        <div className="dashboard-grid">
          <TransferForm onSubmitted={() => void load()} />
          <section className="panel ansogninger">
            <div className="panel-header">
              <div>
                <h2>Overførselsanmodninger</h2>
                <p className="panel-beskrivelse">Dine anmodninger om overførsel af ferie.</p>
              </div>
            </div>
            <TransferList transfers={transfers} />
          </section>
        </div>
      </main>
    </div>
  )
}
