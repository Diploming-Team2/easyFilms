import { Route, Routes } from 'react-router'
import AuthPage from './pages/AuthPage'
import HomePage from './pages/HomePage'
import PlanPeriodPage from './pages/PlanPeriodPage'
import PlansLayout from './pages/PlansLayout'
import PlansPage from './pages/PlansPage'
import RegisterForm from './components/auth/RegisterForm'
import LoginForm from './components/auth/LoginForm'
import ForgotPasswordForm from './components/auth/ForgotPasswordForm'
import ResetPasswordForm from './components/auth/ResetPasswordForm'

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
    </Routes>
  )
}

export default App
