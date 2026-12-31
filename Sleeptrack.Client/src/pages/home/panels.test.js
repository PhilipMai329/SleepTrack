// Tests des panneaux de l'accueil.
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import initializeFeaturePanels from './panels.js';

let root;

beforeEach(() => {
  vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: vi.fn() }));
  root = document.createElement('div');
  root.innerHTML = `<div class="sd-content">
    <details class="sd-service" open><summary>Nuits</summary><div class="sd-service-body">Journal</div></details>
    <details class="sd-service"><summary>Habitudes</summary><div class="sd-service-body">Suivi</div></details>
  </div>`;
  document.body.append(root);
});

afterEach(() => { root.remove(); vi.unstubAllGlobals(); });

it('ouvre le contenu au survol de la souris et referme le panneau précédent', () => {
  const cleanup = initializeFeaturePanels(root);
  const panels = root.querySelectorAll('details');
  const hover = new MouseEvent('pointerenter', { clientX: 100, clientY: 100 });
  Object.defineProperty(hover, 'pointerType', { value: 'mouse' });
  panels[1].querySelector('summary').dispatchEvent(hover);
  expect(panels[1].open).toBe(true);
  expect(panels[0].open).toBe(false);
  cleanup();
});

it('garde les panneaux utilisables au clavier après un retour sur la page', () => {
  initializeFeaturePanels(root)();
  const cleanup = initializeFeaturePanels(root);
  const panels = root.querySelectorAll('details');
  panels[1].querySelector('summary').dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 0 }));
  expect(panels[1].open).toBe(true);
  expect(panels[0].open).toBe(false);
  cleanup();
});
