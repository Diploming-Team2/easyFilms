import { useState } from "react"
import { Link } from "react-router"
import AccordionItem from "../ui/AccordionItem"
import heartIcon from "@/assets/profile/heartIcon.svg"
import { useActors } from "@/hooks/useActors"
import { ACTOR_ROLE_LABELS } from "@/utils/actorRoles"

function SubscriptionsTab() {
  const { data: favoriteActors = [], isLoading: loadingActors, isError: actorsError, } = useActors()

  const [openId, setOpenId] = useState<string | null>(null)
  const toggle = (id: string) => {
    setOpenId((prev) => (prev === id ? null : id))
  }
  
  return (
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Підписки на акторів</h1>
      {loadingActors ? (
          <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
        ) : actorsError || favoriteActors.length === 0 ? (
          <div className="mt-4 flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center">
            <img src={heartIcon} alt="Серце" width={56} height={56} className="justify-center" />

            <h3 className="mt-4 text-base font-bold text-fg">
              Ви ще ні на кого не підписані
            </h3>
            <p className="mt-1.5 max-w-xl text-sm text-fg-muted">
              Підписуйтесь на улюблених акторів і отримуйте сповіщення про їхні нові роботи.
            </p>
            <Link
              to="/actors"
              className="mt-6 rounded-xl bg-accent px-6 py-3 text-sm font-bold text-black transition-opacity hover:opacity-90"
            >
              Знайти акторів
            </Link>
          </div>
        ) : (
          <div className="mt-4 space-y-3">
            {favoriteActors.map((actor) => {
              const id = String(actor.actorId)
              const subtitle = actor.roles.map((role) => ACTOR_ROLE_LABELS[role] ?? role).join(' · ')

              return (
                <AccordionItem
                  key={id}
                  badge={
                    actor.actorImageUrl ? (
                      <img
                        src={actor.actorImageUrl}
                        alt={actor.name}
                        className="h-full w-full object-cover object-bottom"
                      />
                    ) : null
                  }
                  title={actor.name}
                  subtitle={subtitle}
                  value={"placeholder"} //placeholder here, finish
                  isOpen={openId === id}
                  onToggle={() => toggle(id)}
                >
                  <p>test</p>
                </AccordionItem>
              )
            })}
          </div>
        )}
    </div>
  )
}

export default SubscriptionsTab