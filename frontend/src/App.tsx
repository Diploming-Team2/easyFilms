import { Route, Routes } from 'react-router'
import AuthPage from './pages/AuthPage'
import CheckoutPage from './pages/CheckoutPage'
import HomePage from './pages/HomePage'
import MoviesPage from './pages/MoviesPage'
import PlanPeriodPage from './pages/PlanPeriodPage'
import PlansLayout from './pages/PlansLayout'
import PlansPage from './pages/PlansPage'
import RegisterForm from './components/auth/RegisterForm'
import LoginForm from './components/auth/LoginForm'
import ForgotPasswordForm from './components/auth/ForgotPasswordForm'
import ResetPasswordForm from './components/auth/ResetPasswordForm'
import TermsPage from './pages/TermsPage'
import PrivacyPage from './pages/PrivacyPage'
import MainLayout from './components/layout/MainLayout'
import ProfileLayout from './components/layout/ProfileLayout'
import ProfileOverviewTab from './components/profile/ProfileOverviewTab'
import MyListTab from './components/profile/MyListTab'
import WatchHistoryTab from './components/profile/WatchHistoryTab'
import SubscriptionsTab from './components/profile/SubscriptionsTab'
import SettingsTab from './components/profile/SettingsTab'

function App() {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route element={<AuthPage />}>
        <Route path="/register" element={<RegisterForm />} />
        <Route path="/login" element={<LoginForm />} />
        <Route path="/forgot-password" element={<ForgotPasswordForm />} />
        <Route path="/reset-password" element={<ResetPasswordForm />} />
      </Route>
      <Route element={<PlansLayout />}>
        <Route path="/plans" element={<PlansPage />} />
        <Route path="/plans/period" element={<PlanPeriodPage />} />
      </Route>
      <Route element={<MainLayout />}>
        <Route path="/movies" element={<MoviesPage />} />
        <Route path="/plans/checkout" element={<CheckoutPage />} />
        <Route path="/terms" element={<TermsPage />} />
        <Route path="/privacy" element={<PrivacyPage />} />
        <Route path="/profile" element={<ProfileLayout />}>
          <Route index element={<ProfileOverviewTab />} />
          <Route path="list" element={<MyListTab />} />
          <Route path="history" element={<WatchHistoryTab />} />
          <Route path="subscriptions" element={<SubscriptionsTab />} />
          <Route path="settings" element={<SettingsTab />} />
        </Route>
      </Route>
    </Routes>
  )
}

export default App
