export type ActorRole = 'Actor' | 'Producer' | 'VoiceActor' | 'Director'

export interface Actor {
  id: string
  name: string
  actorImageUrl: string | null
}

export interface ActorSubscription {
  actorId: string
  name: string
  actorImageUrl: string | null
  roles: ActorRole[]
  subscribedAt: string
}