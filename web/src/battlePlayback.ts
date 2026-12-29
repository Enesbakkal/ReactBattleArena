export type PlaybackFighter = {
  side: string
  slotIndex: number
  baseHealth: number
}

export type PlaybackEvent = {
  targetSide: string
  targetSlot: number
  targetRemainingHealth: number
}

export function remainingHealth(
  fighters: PlaybackFighter[],
  events: PlaybackEvent[],
  side: string,
  slotIndex: number,
) {
  const fighter = fighters.find((f) => f.side === side && f.slotIndex === slotIndex)
  let hp = fighter?.baseHealth ?? 0

  for (const event of events) {
    if (event.targetSide === side && event.targetSlot === slotIndex) {
      hp = event.targetRemainingHealth
    }
  }

  return hp
}