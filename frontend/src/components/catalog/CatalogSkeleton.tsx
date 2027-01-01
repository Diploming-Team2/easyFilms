const cards = [1, 2, 3, 4, 5, 6, 7]

function CatalogSkeleton() {
  return (
    <div role="status" aria-label="Завантаження" className="mt-4 animate-pulse motion-reduce:animate-none lg:mt-0">
      <div className="h-[440px] rounded-2xl bg-surface lg:h-[522px] lg:rounded-[20px]" />
      <div className="mt-10 flex gap-3 overflow-hidden lg:gap-4">
        {cards.map((card) => (
          <div key={card} className="h-[200px] w-[140px] shrink-0 rounded-xl bg-surface lg:h-[269px] lg:w-[180px]" />
        ))}
      </div>
    </div>
  )
}

export default CatalogSkeleton
