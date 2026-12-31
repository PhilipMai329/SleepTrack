// Décor de fond des pages.
import { lazy, Suspense } from 'react';

const GalaxyBackground = lazy(() => import('./galaxy/GalaxyBackground.jsx'));

export default function ThemedPage({ children }) {
  return (
    <div className="themed-page">
      <Suspense fallback={null}><GalaxyBackground /></Suspense>
      {children}
    </div>
  );
}
