import { Route, Routes } from 'react-router'
import AuthPage from './pages/AuthPage'
import HomePage from './pages/HomePage'
import RegisterForm from './components/auth/RegisterForm'

function App() {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route element={<AuthPage />}>
        <Route path="/register" element={<RegisterForm />} />
      </Route>
    </Routes>
  )
}

export default App
