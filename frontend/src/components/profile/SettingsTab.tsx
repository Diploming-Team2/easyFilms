import { useState } from "react"
import AccordionItem, { Accordion } from "../ui/AccordionItem"

function SettingsTab() {
  const [language] = useState('Українська') //setLanguage
  const [subtitle] = useState('Українські') //setSubtitle
  const [quality] = useState('Авто') //setQuality
  const [password] = useState('Змінити') //setPassword
  const [notifications] = useState('Увімкнено') //setNotifications

  return (
    // finish
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Налаштування акаунта</h1>
      <Accordion className="mt-5 space-y-3">
        <AccordionItem
          id="language"
          badge="UA"
          title="Мова інтерфейсу"
          subtitle="Мова меню та підказок"
          value={language}
        >
          <p>test</p>
        </AccordionItem>
        <AccordionItem
          id="subtitle"
          badge="CC"
          title="Субтитри за замовчуванням"
          subtitle="Для фільмів і серіалів"
          value={subtitle}
        >
          <p>test</p>
        </AccordionItem>
        <AccordionItem
          id="quality"
          badge="HD"
          title="Якість відео"
          subtitle="Роздільна здатність відео"
          value={quality}
        >
          <p>test</p>
        </AccordionItem>
        <AccordionItem
          id="password"
          badge="PW"
          title="Пароль"
          subtitle="Востаннє змінено [дата]"
          value={password}
        >
          <p>test</p>
        </AccordionItem>
        <AccordionItem
          id="notifications"
          badge="NT"
          title="Сповіщення про нові серії"
          subtitle="Нові серії та роботи акторів"
          value={notifications}
        >
          <p>test</p>
        </AccordionItem>
      </Accordion>
    </div>
  )
}

export default SettingsTab