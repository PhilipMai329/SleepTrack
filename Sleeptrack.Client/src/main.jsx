// Point d'entrée du client React.
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router';
import App from './App.jsx';
import { AuthProvider } from './auth/AuthContext.jsx';
import { TextsProvider } from './i18n/TextsContext.jsx';
import './styles/site.css';
import './styles/theme.css';
import './styles/app.css';
import './styles/public.css';
import './styles/experience.css';
import './styles/motion.css';

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <BrowserRouter>
      <TextsProvider>
        <AuthProvider>
          <App />
        </AuthProvider>
      </TextsProvider>
    </BrowserRouter>
  </StrictMode>
);
