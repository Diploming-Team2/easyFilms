function GoogleButton() {
  return (
    <>
      <div className="mt-[18px] flex items-center gap-3">
        <span className="h-px flex-1 bg-line" />
        <span className="text-[13px] leading-4 text-fg-muted">або</span>
        <span className="h-px flex-1 bg-line" />
      </div>

      <button
        type="button"
        disabled
        title="Скоро буде доступно"
        className="mt-[19px] h-12 w-full cursor-not-allowed rounded-[10px] border border-line-strong font-bold"
      >
        Продовжити з Google
      </button>
    </>
  )
}

export default GoogleButton
