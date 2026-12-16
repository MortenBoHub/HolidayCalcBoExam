import { useState, type FormEvent } from 'react'
import { HolidayAccount } from '../api/api'
import { holidayCalcApi } from '../api/client'
import { accountLabel } from '../utils/format'

type Props = {
  onSubmitted: () => void
}

export function TransferForm({ onSubmitted }: Props) {
  const [account, setAccount] = useState<HolidayAccount>(HolidayAccount.Weeks1To5)
  const [hours, setHours] = useState('')
  const [writtenAgreement, setWrittenAgreement] = useState(false)
  const [note, setNote] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError('')
    setSuccess('')

    try {
      await holidayCalcApi.submitTransfer({
        account,
        hours: Number(hours),
        writtenAgreement,
        note: note.trim() || undefined,
      })
      setHours('')
      setWrittenAgreement(false)
      setNote('')
      setSuccess('Overf�rselsanmodningen blev sendt.')
      onSubmitted()
    } catch (submitError: unknown) {
      setError(submitError instanceof Error ? submitError.message : 'Overf�rslen kunne ikke sendes.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="panel">
      <div className="panel-header">
        <div>
          <h2>Overf�r ferie</h2>
          <p className="panel-beskrivelse">
            Anmod om overf�rsel af op til 5 dage. Kr�ver skriftlig aftale og godkendelse.
          </p>
        </div>
      </div>

      <form className="formular" onSubmit={handleSubmit}>
        <label className="felt">
          <span>Konto</span>
          <select value={account} onChange={(e) => setAccount(e.target.value as HolidayAccount)}>
            <option value={HolidayAccount.Weeks1To5}>{accountLabel(HolidayAccount.Weeks1To5)}</option>
            <option value={HolidayAccount.Week6}>{accountLabel(HolidayAccount.Week6)}</option>
          </select>
        </label>

        <label className="felt">
          <span>Timer</span>
          <input type="number" min="0" step="0.01" value={hours} onChange={(e) => setHours(e.target.value)} required />
        </label>

        <label className="felt felt-inline">
          <input type="checkbox" checked={writtenAgreement} onChange={(e) => setWrittenAgreement(e.target.checked)} />
          <span>Skriftlig aftale foreligger</span>
        </label>

        <label className="felt">
          <span>Note (valgfri)</span>
          <textarea value={note} onChange={(e) => setNote(e.target.value)} rows={2} />
        </label>

        {error && <p className="fejl">{error}</p>}
        {success && <p className="succes">{success}</p>}

        <button type="submit" className="knap knap-primaer" disabled={busy}>
          {busy ? 'Sender�' : 'Send overf�rselsanmodning'}
        </button>
      </form>
    </section>
  )
}
