import { useState } from "react"
import AccordionItem from "../ui/AccordionItem"

function SettingsTab() {
    const [openId, setOpenId] = useState<string | null>(null)
    const [language] = useState('Українська') //setLanguage
    const [subtitle] = useState('Українські') //setSubtitle
    const [quality] = useState('Авто') //setQuality
    const [password] = useState('Змінити') //setPassword
    const [notifications] = useState('Увімкнено') //setNotifications
  
    const toggle = (id: string) => {
      setOpenId((prev) => (prev === id ? null : id))
    }
  
  return (
    // finish
    <div className="flex flex-col mb-6">
      <h1 className="text-[22px] font-bold text-fg">Налаштування акаунта</h1>
      <div className="mt-5 space-y-3">
          <AccordionItem
            badge="UA"
            title="Мова інтерфейсу"
            subtitle="Мова меню та підказок"
            value={language}
            isOpen={openId === 'language'}
            onToggle={() => toggle('language')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="CC"
            title="Субтитри за замовчуванням"
            subtitle="Для фільмів і серіалів"
            value={subtitle}
            isOpen={openId === 'subtitle'}
            onToggle={() => toggle('subtitle')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="HD"
            title="Якість відео"
            subtitle="Роздільна здатність відео"
            value={quality}
            isOpen={openId === 'quality'}
            onToggle={() => toggle('quality')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="PW"
            title="Пароль"
            subtitle="Востаннє змінено [дата]"
            value={password}
            isOpen={openId === 'password'}
            onToggle={() => toggle('password')}
          >
            <p>test</p>
          </AccordionItem>
          <AccordionItem
            badge="NT"
            title="Сповіщення про нові серії"
            subtitle="Нові серії та роботи акторів"
            value={notifications}
            isOpen={openId === 'notifications'}
            onToggle={() => toggle('notifications')}
          >
            <p>test</p>
          </AccordionItem>
        </div>
    </div>
  )
}

export default SettingsTab