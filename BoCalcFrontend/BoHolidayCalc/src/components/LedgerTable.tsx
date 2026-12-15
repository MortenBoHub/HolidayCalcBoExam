import type { LedgerEntryDto } from '../types'
import {
  accountLabel,
  entryTypeClass,
  entryTypeLabel,
  formatDate,
  formatDecimal,
} from '../utils/format'

export function LedgerTable({ entries }: { entries: LedgerEntryDto[] }) {
  if (entries.length === 0) {
    return <p className="tom-liste">Der er endnu ingen poster i ledgers.</p>
  }

  return (
    <div className="ledger-tabel">
      <table>
        <thead>
          <tr>
            <th>Dato</th>
            <th>Konto</th>
            <th>Type</th>
            <th className="tal">Timer</th>
            <th>Ansøgning</th>
            <th>Note</th>
          </tr>
        </thead>
        <tbody>
          {entries.map((entry) => (
            <tr key={entry.id}>
              <td>{formatDate(entry.occurredOn)}</td>
              <td>{accountLabel(entry.account)}</td>
              <td>
                <span className={entryTypeClass(entry.entryType)}>
                  {entryTypeLabel(entry.entryType)}
                </span>
              </td>
              <td className="tal">{formatDecimal(entry.hours)}</td>
              <td>{entry.requestId ? 'Ja' : 'Nej'}</td>
              <td>{entry.note ?? '-'}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
