const methods = [
  { name: 'Банківська картка', available: true },
  { name: 'Apple Pay', available: false },
  { name: 'Google Pay', available: false },
]

function PaymentMethods() {
  return (
    <div className="mt-[15px] grid gap-2 lg:mt-[22px] lg:grid-cols-[repeat(3,250px)] lg:gap-5">
      {methods.map((method) => (
        <label
          key={method.name}
          className={`flex h-14 items-center rounded-xl border px-[15px] text-[15px] leading-[18px] lg:h-16 lg:rounded-[10px] ${
            method.available ? 'border-accent bg-accent-soft font-bold' : 'border-line bg-field text-fg-muted'
          }`}
        >
          <input
            type="radio"
            name="paymentMethod"
            defaultChecked={method.available}
            disabled={!method.available}
            className="mr-3 size-[18px] appearance-none rounded-full border-2 border-line checked:border-accent checked:bg-accent"
          />
          {method.name}
          {!method.available && <span className="ml-auto text-xs">Незабаром</span>}
        </label>
      ))}
    </div>
  )
}

export default PaymentMethods
