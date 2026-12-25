export type Status = 'clean' | 'warning' | 'suspicious' | 'not checked'

export interface Player {
  uid: string
  name: string
  kills: number
  deaths: number
  kd: number
  headshotRate: number
  weapon: string
  matches: number
  lastUpdated: string | null
  // Share of the last session's time windows that the model flagged. Null before the first check.
  risk: number | null
  status: Status
  // Set by the desktop app after three suspicious sessions in a row. An admin clears it.
  needsReview: boolean
  flagged: boolean
  banned: boolean
}

export function toPlayer(uid: string, value: any): Player {
  const stats = value?.stats ?? {}
  const risk = value?.risk
  return {
    uid,
    name: stats.playerName ?? 'Unknown',
    kills: stats.kills ?? 0,
    deaths: stats.deaths ?? 0,
    kd: stats.kd ?? 0,
    headshotRate: stats.hsRatio ?? 0,
    weapon: stats.favWeapon ?? '-',
    matches: stats.matches ?? 0,
    lastUpdated: stats.lastUpdated ?? null,
    risk: risk?.score ?? null,
    status: risk?.status ?? 'not checked',
    needsReview: value?.needsReview === true,
    flagged: value?.flagged === true,
    banned: value?.banned === true,
  }
}

export const statusColor: Record<Status, string> = {
  clean: 'text-clean',
  warning: 'text-warning',
  suspicious: 'text-danger',
  'not checked': 'text-muted',
}
