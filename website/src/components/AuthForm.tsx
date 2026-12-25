'use client'
import { FormEvent, useState } from 'react'
import { createUserWithEmailAndPassword, signInWithEmailAndPassword } from 'firebase/auth'
import { ref, set } from 'firebase/database'
import { auth, db } from '@/lib/firebase'

const messages: Record<string, string> = {
  'auth/email-already-in-use': 'This email already has an account.',
  'auth/weak-password': 'Password must be at least 6 characters.',
  'auth/invalid-credential': 'Wrong email or password.',
  'auth/too-many-requests': 'Too many attempts. Try again later.',
}

export default function AuthForm() {
  const [isSignup, setIsSignup] = useState(false)
  const [username, setUsername] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (!auth || !db) return
    setError('')

    const name = username.trim().toLowerCase()
    if (isSignup && !/^[a-z0-9_]{3,20}$/.test(name)) {
      setError('Username must be 3 to 20 letters, numbers or underscores.')
      return
    }

    setBusy(true)
    try {
      if (isSignup) {
        const { user } = await createUserWithEmailAndPassword(auth, email, password)
        await set(ref(db, `users/${user.uid}`), {
          username: name,
          email: user.email,
          role: 'player',
          createdAt: new Date().toISOString(),
        })
      } else {
        await signInWithEmailAndPassword(auth, email, password)
      }
    } catch (e: any) {
      setError(messages[e.code] ?? 'Something went wrong. Please try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} className="panel w-full max-w-sm space-y-4 p-6">
      <h2 className="text-lg font-semibold">{isSignup ? 'Create an account' : 'Sign in'}</h2>
      {isSignup && (
        <label className="block space-y-1 text-sm">
          <span>Username</span>
          <input className="input" value={username} onChange={e => setUsername(e.target.value)} required />
        </label>
      )}
      <label className="block space-y-1 text-sm">
        <span>Email</span>
        <input className="input" type="email" autoComplete="email" value={email} onChange={e => setEmail(e.target.value)} required />
      </label>
      <label className="block space-y-1 text-sm">
        <span>Password</span>
        <input className="input" type="password" autoComplete={isSignup ? 'new-password' : 'current-password'}
          value={password} onChange={e => setPassword(e.target.value)} required />
      </label>
      {error && <p role="alert" className="text-sm text-danger">{error}</p>}
      <button className="button-main w-full" disabled={busy}>{isSignup ? 'Create account' : 'Sign in'}</button>
      <button type="button" className="text-sm text-muted underline"
        onClick={() => { setIsSignup(!isSignup); setError('') }}>
        {isSignup ? 'I already have an account' : 'Create an account'}
      </button>
    </form>
  )
}
