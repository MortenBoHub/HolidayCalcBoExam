import { useState } from 'react'
import type { WorkScheduleInput } from '../types'

const weekdays = [
  { value: 1, label: 'Mandag' },
  { value: 2, label: 'Tirsdag' },
  { value: 3, label: 'Onsdag' },
  { value: 4, label: 'Torsdag' },
  { value: 5, label: 'Fredag' },
]

const options = ['08:00-16:00', '08:00-15:30', '08:00-15:00', '08:00-14:30', '08:00-14:00']

export function ScheduleChangeForm({
  busy,
  onSubmit,
}: {
  busy: boolean
  onSubmit: (input: WorkScheduleInput) => void
}) {
  const [effectiveFrom, setEffectiveFrom] = useState('2027-01-01')
  const [label, setLabel] = useState('Ny arbejdsplan')
  const [times, setTimes] = useState<Record<number, string>>(() =>
    Object.fromEntries(weekdays.map((day) => [day.value, '08:00-16:00'])),
  )

  return (
    <form
      className="formular-kort"
      onSubmit={(event) => {
        event.preventDefault()
        onSubmit({
          effectiveFrom,
          effectiveTo: null,
          label,
          days: weekdays.map((day) => {
            const [startTime, endTime] = (times[day.value] ?? '08:00-16:00').split('-')
            return { weekday: day.value, startTime, endTime }
          }),
        })
      }}
    >
      <div className="formular-raekke">
        <label>
          <span>Gyldig fra</span>
          <input
            type="date"
            value={effectiveFrom}
            onChange={(event) => setEffectiveFrom(event.target.value)}
            required
          />
        </label>
        <label>
          <span>Navn</span>
          <input value={label} onChange={(event) => setLabel(event.target.value)} required />
        </label>
      </div>
      <p className="panel-beskrivelse">
        Angiv arbejdstiden for hver ugedag. Timerne pr. dag bruges til at omregne saldoen,
        så antallet af feriedage bevares.
      </p>
      <div className="formular-raekke">
        {weekdays.map((day) => (
          <label key={day.value}>
            <span>{day.label}</span>
            <select
              value={times[day.value] ?? '08:00-16:00'}
              onChange={(event) =>
                setTimes((current) => ({ ...current, [day.value]: event.target.value }))
              }
            >
              {options.map((value) => (
                <option key={value} value={value}>
                  {value}
                </option>
              ))}
            </select>
          </label>
        ))}
      </div>
      <button className="knap primaer" type="submit" disabled={busy}>
        {busy ? 'Gemmer...' : 'Skift arbejdsplan og omregn saldo'}
      </button>
    </form>
  )
}
