'use client'
import { useEffect, useState } from 'react'
import { signOut, User } from 'firebase/auth'
import { onValue, ref, set } from 'firebase/database'
import { auth, db } from '@/lib/firebase'
import { Player, toPlayer } from '@/lib/players'
import MyStats from './MyStats'
import PlayerTable, { Mark } from './PlayerTable'

export default function Dashboard({ user }: { user: User }) {
  const [isAdmin, setIsAdmin] = useState(false)
  const [players, setPlayers] = useState<Player[]>([])
  const [loaded, setLoaded] = useState(false)
  const [error, setError] = useState('')
  const [tab, setTab] = useState<'me' | 'all'>('me')

  useEffect(() => {
    if (!db) return
    const stopRole = onValue(ref(db, `users/${user.uid}/role`),
      snap => setIsAdmin(snap.val() === 'admin'), () => setIsAdmin(false))
    const stopPlayers = onValue(ref(db, 'players'), snap => {
      setPlayers(Object.entries(snap.val() ?? {}).map(([uid, value]) => toPlayer(uid, value)))
      setLoaded(true)
    }, () => setError('Could not load players.'))
    return () => { stopRole(); stopPlayers() }
  }, [user.uid])

  async function mark(player: Player, key: Mark) {
    const next = !player[key]
    const action = { needsReview: 'Clear the review mark for', flagged: next ? 'Flag' : 'Unflag', banned: next ? 'Ban' : 'Unban' }[key]
    if (!db || !confirm(`${action} ${player.name}?`)) return
    try {
      setError('')
      await set(ref(db, `players/${player.uid}/${key}`), next)
    } catch {
      setError('This change was not saved.')
    }
  }

  const me = players.find(p => p.uid === user.uid)

  return (
    <div className="mx-auto max-w-5xl space-y-6 p-6">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="font-semibold">SENTRIX AI</h1>
        <nav className="flex gap-2">
          <button className={`button ${tab === 'me' ? 'border-clean' : ''}`} onClick={() => setTab('me')}>My stats</button>
          <button className={`button ${tab === 'all' ? 'border-clean' : ''}`} onClick={() => setTab('all')}>{isAdmin ? 'All players' : 'Leaderboard'}</button>
          <button className="button" onClick={() => auth && signOut(auth)}>Sign out</button>
        </nav>
      </header>
      {error && <p role="alert" className="text-sm text-danger">{error}</p>}
      {!loaded && !error && <p className="text-sm text-muted">Loading...</p>}
      {loaded && (tab === 'me' ? <MyStats player={me} /> : <PlayerTable players={players} onMark={isAdmin ? mark : undefined} />)}
    </div>
  )
}
