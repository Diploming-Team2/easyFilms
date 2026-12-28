import { useState } from 'react'

const durations = ['30 хв', '90 хв', '2+ години']
const moods = ['Легке', 'Напружене', 'Романтичне', 'Подумати', 'Посміятися', 'Аніме']

interface ChoiceGroupProps {
  label: string
  options: string[]
  selected: string
  onSelect: (option: string) => void
}

function ChoiceGroup({ label, options, selected, onSelect }: ChoiceGroupProps) {
  return (
    <div role="group" aria-label={label}>
      <p className="text-[13px] leading-4 text-fg-subtle">{label}</p>
      <div className="mt-2.5 flex flex-wrap gap-2">
        {options.map((option) => (
          <button
            key={option}
            type="button"
            onClick={() => onSelect(option)}
            aria-pressed={option === selected}
            className={`rounded-[20px] border px-4 py-[9px] text-sm leading-[17px] ${
              option === selected
                ? 'border-accent bg-accent font-bold text-on-accent'
                : 'border-line bg-field text-fg-subtle transition-colors hover:text-fg'
            }`}
          >
            {option}
          </button>
        ))}
      </div>
    </div>
  )
}

function TodayPicker() {
  const [duration, setDuration] = useState('90 хв')
  const [mood, setMood] = useState('Легке')

  return (
    <section className="grid gap-[18px] rounded-[18px] border border-[#1f4d33] bg-surface p-5 lg:grid-cols-[400px_1fr] lg:gap-x-10 lg:gap-y-3 lg:px-8 lg:py-7">
      <div>
        <span className="block w-fit rounded-xl bg-accent-soft px-3 py-[5px] text-xs leading-[15px] font-bold text-accent">
          ШІ-помічник
        </span>
        <h2 className="mt-3 text-[22px] leading-[27px] font-bold lg:text-[28px] lg:leading-[34px]">
          Що подивитися сьогодні?
        </h2>
        <p className="mt-3 text-sm leading-[21px] text-fg-subtle">
          Скажіть, скільки маєте часу й який настрій. ШІ-помічник підбере фільм або серіал саме для вас.
        </p>
      </div>

      <div className="space-y-[18px] lg:row-span-2">
        <ChoiceGroup label="Скільки часу" options={durations} selected={duration} onSelect={setDuration} />
        <ChoiceGroup label="Настрій" options={moods} selected={mood} onSelect={setMood} />
      </div>

      <button
        type="button"
        className="rounded-[10px] bg-accent px-6 py-3.5 text-[15px] leading-[18px] font-bold text-on-accent transition-opacity hover:opacity-90 lg:justify-self-start"
      >
        Підібрати з ШІ
        <svg viewBox="0 0 13 10" aria-hidden="true" className="ml-2 inline h-2.5 w-[13px] stroke-current stroke-2">
          <path d="M0 5h12M8 1l4 4-4 4" fill="none" />
        </svg>
      </button>
    </section>
  )
}

export default TodayPicker
