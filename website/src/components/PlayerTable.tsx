'use client'
import { useState } from 'react'
import { Player, statusColor } from '@/lib/players'

export type Mark = 'needsReview' | 'flagged' | 'banned'

interface Props {
  players: Player[]
  // Only admins get these. The database rules also refuse them for anyone else.
  onMark?: (player: Player, mark: Mark) => void
}

export default function PlayerTable({ players, onMark }: Props) {
  const [search, setSearch] = useState('')
  const isAdmin = Boolean(onMark)

  const rows = players
    .filter(p => p.name.toLowerCase().includes(search.trim().toLowerCase()))
    .sort((a, b) => (isAdmin
      ? Number(b.needsReview) - Number(a.needsReview) || (b.risk ?? -1) - (a.risk ?? -1)
      : b.kills - a.kills))

  return (
    <div className="panel">
      <div className="p-4">
        <input className="input max-w-xs" placeholder="Search player" aria-label="Search player"
          value={search} onChange={e => setSearch(e.target.value)} />
      </div>
      <div className="overflow-x-auto">
        <table className="w-full tabular-nums">
          <thead>
            <tr>
              <th>Player</th><th>Kills</th><th>Deaths</th><th>K/D</th><th>Headshots</th><th>Weapon</th>
              {isAdmin && <><th>Risk</th><th>Status</th><th>Action</th></>}
            </tr>
          </thead>
          <tbody>
            {rows.map(p => (
              <tr key={p.uid}>
                <td className="font-medium">{p.name}</td>
                <td>{p.kills}</td>
                <td>{p.deaths}</td>
                <td>{p.kd}</td>
                <td>{p.headshotRate}%</td>
                <td>{p.weapon}</td>
                {onMark && (
                  <>
                    <td>{p.risk === null ? '--' : `${p.risk}%`}</td>
                    <td className={statusColor[p.status]}>{p.status}{p.needsReview && ', needs review'}</td>
                    <td className="space-x-2 whitespace-nowrap">
                      {p.needsReview && <button className="button" onClick={() => onMark(p, 'needsReview')}>Mark reviewed</button>}
                      <button className="button" onClick={() => onMark(p, 'flagged')}>{p.flagged ? 'Unflag' : 'Flag'}</button>
                      <button className="button" onClick={() => onMark(p, 'banned')}>{p.banned ? 'Unban' : 'Ban'}</button>
                    </td>
                  </>
                )}
              </tr>
            ))}
            {rows.length === 0 && <tr><td colSpan={9} className="text-muted">No players to show.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  )
}
