import type { Metadata } from 'next'
import './globals.css'

export const metadata: Metadata = {
  title: 'SENTRIX AI',
  description: 'Player stats and cheat risk for AssaultCube matches',
}

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  )
}
