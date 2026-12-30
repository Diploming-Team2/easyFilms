import AccordionItem, { Accordion } from "../ui/AccordionItem"
import { EmptyState } from "../ui/EmptyState"
import heartIcon from "@/assets/profile/heartIcon.svg"
import { useActors } from "@/hooks/useActors"
import { ACTOR_ROLE_LABELS } from "@/utils/actorRoles"

function SubscriptionsTab() {
  const { data: favoriteActors = [], isLoading: loadingActors, isError: actorsError } = useActors()

  return (
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Підписки на акторів</h1>
      {loadingActors ? (
        <p className="mt-4 text-sm text-fg-muted">Завантаження...</p>
      ) : actorsError || favoriteActors.length === 0 ? (
        <EmptyState
          icon={heartIcon}
          iconAlt="Серце"
          title="Ви ще ні на кого не підписані"
          description="Підписуйтесь на улюблених акторів і отримуйте сповіщення про їхні нові роботи."
          actionLabel="Знайти акторів"
          actionTo="/actors"
        />
      ) : (
        <Accordion>
          {favoriteActors.map((actor) => {
            const id = String(actor.actorId)
            const subtitle = actor.roles.map((role) => ACTOR_ROLE_LABELS[role] ?? role).join(' · ')

            return (
              <AccordionItem
                key={id}
                id={id}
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
                value="placeholder" //placeholder here, finish
              >
                <p>test</p>
              </AccordionItem>
            )
          })}
        </Accordion>
      )}
    </div>
  )
}

export default SubscriptionsTab