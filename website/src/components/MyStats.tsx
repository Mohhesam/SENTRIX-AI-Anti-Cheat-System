import { Player, statusColor } from '@/lib/players'

export default function MyStats({ player }: { player?: Player }) {
  if (!player) {
    return <p className="panel p-6 text-sm text-muted">No stats yet. Play a match from the desktop app and they will show here.</p>
  }

  const cards = [
    ['K/D', player.kd],
    ['Kills', player.kills],
    ['Deaths', player.deaths],
    ['Headshot rate', `${player.headshotRate}%`],
    ['Matches', player.matches],
    ['Top weapon', player.weapon],
  ]

  return (
    <div className="space-y-4">
      <div className="panel flex flex-wrap items-end justify-between gap-4 p-6">
        <div>
          <h2 className="text-2xl font-semibold">{player.name}</h2>
          <p className="text-sm text-muted">
            {player.lastUpdated ? `Updated ${new Date(player.lastUpdated).toLocaleString()}` : 'Not updated yet'}
          </p>
        </div>
        <div className={`sm:text-right ${statusColor[player.status]}`}>
          <p className="text-4xl font-semibold tabular-nums">{player.risk === null ? '--' : `${player.risk}%`}</p>
          <p className="text-sm">Last session: {player.status}</p>
        </div>
      </div>
      <dl className="grid grid-cols-2 gap-4 md:grid-cols-3">
        {cards.map(([label, value]) => (
          <div key={label} className="panel p-4">
            <dt className="text-xs text-muted">{label}</dt>
            <dd className="mt-1 text-xl font-semibold tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>
      <p className="text-sm text-muted">
        The percentage is the share of your last session that the model flagged. It is a hint for an admin to look at, not proof of cheating.
      </p>
    </div>
  )
}
