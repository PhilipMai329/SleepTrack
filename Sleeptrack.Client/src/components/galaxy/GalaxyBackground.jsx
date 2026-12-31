// Fond de galaxie animé.
import { useEffect, useRef } from 'react';
import { createGalaxyScene } from './scene.js';
import './galaxy.css';

export default function GalaxyBackground() {
  const canvas = useRef(null);

  useEffect(() => createGalaxyScene(canvas.current), []);

  return <canvas ref={canvas} className="galaxy-background" aria-hidden="true" />;
}
