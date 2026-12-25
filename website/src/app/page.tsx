'use client'
import { useEffect, useState } from 'react'
import { onAuthStateChanged, User } from 'firebase/auth'
import AuthForm from '@/components/AuthForm'
import Dashboard from '@/components/Dashboard'
import { auth, isConfigured } from '@/lib/firebase'

export default function Home() {
  const [user, setUser] = useState<User | null>(null)

  useEffect(() => (auth ? onAuthStateChanged(auth, setUser) : undefined), [])

  if (user) return <Dashboard user={user} />

  return (
    <main className="mx-auto flex min-h-screen max-w-5xl flex-col justify-center gap-10 p-6 md:flex-row md:items-center">
      <div className="max-w-md space-y-4">
        <p className="font-semibold text-clean">SENTRIX AI</p>
        <h1 className="text-3xl font-semibold leading-tight">Cheat detection for AssaultCube matches</h1>
        <p className="text-muted">
          The desktop app records how you move, aim and shoot. A trained model checks each session, and you see your stats and the result here.
        </p>
      </div>
      {isConfigured
        ? <AuthForm />
        : <p className="panel max-w-sm p-6 text-sm">Firebase is not set up yet. Copy .env.example to .env.local, fill it in and restart.</p>}
    </main>
  )
}
