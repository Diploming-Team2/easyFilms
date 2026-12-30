import Breadcrumbs from "@/components/ui/Breadcrumbs"

function PrivacyPage() {
  return (
    // max-w-[1100px]
    <div className="mx-auto px-6 mt-4">
      <Breadcrumbs
        items={[
          { label: 'Головна', to: '/' },
          { label: 'Політика конфіденційності' },
        ]}
      />
      <h1 className="text-3xl font-bold text-fg mt-8">Політика конфіденційності</h1>
      <p className="mt-2 text-sm text-fg-muted">Останнє оновлення: 18 грудня 2026 р.</p>
      <div className="mt-8 flex items-start gap-10">
        <aside className="sticky top-24 hidden w-[280px] shrink-0 rounded-2xl border border-line bg-surface p-6 lg:block">
          <p className="font-bold text-fg">Зміст</p>
          <nav className="mt-5 flex flex-col gap-4 text-sm text-fg-secondary">
            <a href="#s1" className="hover:text-accent">1. Хто ми</a>              
            <a href="#s2" className="hover:text-accent">2. Які дані ми збираємо</a>
            <a href="#s3" className="hover:text-accent">3. Як ми використовуємо дані</a>
            <a href="#s4" className="hover:text-accent">4. Спільний перегляд і ШІ-помічник</a>
            <a href="#s5" className="hover:text-accent">5. Файли cookie</a>
            <a href="#s6" className="hover:text-accent">6. Передача даних третім особам</a>
            <a href="#s7" className="hover:text-accent">7. Строки зберігання</a>
            <a href="#s8" className="hover:text-accent">8. Ваші права</a>
            <a href="#s9" className="hover:text-accent">9. Безпека та зміни</a>
          </nav>
        </aside>
        <main className="flex-1 space-y-6 leading-6 text-fg-secondary mb-30">
          <h2 id="s1" className="scroll-mt-24 text-xl font-bold text-fg">1. Хто ми</h2>
          <p>Володілець ваших персональних даних — [назва компанії], 
            що керує сервісом EF. Ця політика пояснює, які дані ми збираємо, навіщо їх використовуємо та як ви можете керувати ними.</p>
          <h2 id="s2" className="scroll-mt-24 text-xl font-bold text-fg">2. Які дані ми збираємо</h2>
          <p>Ми збираємо електронну пошту, ім’я в профілі, дані про підписку та платежі 
            (номер картки обробляє платіжний провайдер і ми його не зберігаємо), 
            історію переглядів, список «Мій список», підписки на акторів і технічні дані: тип пристрою, браузер, IP-адресу.</p>
          <h2 id="s3" className="scroll-mt-24 text-xl font-bold text-fg">3. Як ми використовуємо дані</h2>
          <p>Ми використовуємо дані, щоб надавати доступ до контенту, обробляти платежі, пропонувати рекомендації, 
            покращувати роботу сервісу та надсилати важливі повідомлення про акаунт і нові серії, на які ви підписалися.</p>
          <h2 id="s4" className="scroll-mt-24 text-xl font-bold text-fg">4. Спільний перегляд і ШІ-помічник</h2>
          <p>Під час спільного перегляду інші учасники кімнати бачать ваше ім’я та повідомлення в чаті. 
            Запити до ШІ-помічника ми використовуємо лише для підбору рекомендацій і покращення якості відповідей.</p>
          <h2 id="s5" className="scroll-mt-24 text-xl font-bold text-fg">5. Файли cookie</h2>
          <p>Ми використовуємо cookie, щоб зберігати вхід в акаунт, мову інтерфейсу та налаштування плеєра. 
            Аналітичні cookie допомагають зрозуміти, як користуються сервісом. Ви можете вимкнути їх у налаштуваннях браузера.</p>
          <h2 id="s6" className="scroll-mt-24 text-xl font-bold text-fg">6. Передача даних третім особам</h2>
          <p>Ми не продаємо ваші дані. Ми передаємо їх лише платіжним провайдерам, хмарним і аналітичним сервісам, 
            які працюють за нашим дорученням, а також державним органам, якщо цього вимагає закон.</p>
          <h2 id="s7" className="scroll-mt-24 text-xl font-bold text-fg">7. Строки зберігання даних</h2>
          <p>Дані акаунта ми зберігаємо, поки ви користуєтеся сервісом. Після видалення акаунта ми видаляємо або
            знеособлюємо дані протягом 30 днів, окрім тих, які закон вимагає зберігати довше.</p>
          <h2 id="s8" className="scroll-mt-24 text-xl font-bold text-fg">8. Ваші права</h2>
          <p>Ви можете отримати копію своїх даних, виправити їх, обмежити обробку, видалити акаунт або відкликати згоду на розсилки. 
            Для цього напишіть нам на privacy@[домен], і ми відповімо протягом 30 днів.</p>
          <h2 id="s9" className="scroll-mt-24 text-xl font-bold text-fg">9. Безпека та зміни</h2>
          <p>Ми захищаємо дані шифруванням і обмеженим доступом співробітників. 
            Якщо ми змінимо цю політику, нова редакція з’явиться на цій сторінці з оновленою датою.</p>
        </main>
      </div>
    </div>
  )
}

export default PrivacyPage
