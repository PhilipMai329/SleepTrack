// Tests de la scène de galaxie.
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { createGalaxyScene } from './scene.js';
import { currentTheme } from '../../theme.js';
import { createGalaxySprites, releaseGalaxySprites } from './sprites.js';

vi.mock('../../theme.js', () => ({ currentTheme: vi.fn() }));
vi.mock('./sprites.js', () => ({
  createGalaxySprites: vi.fn(() => ({
    fog: [{ image: { width: 1000, height: 500 }, x: .65, y: .35, speed: .22 }],
    galaxies: [{ image: { width: 650, height: 650 }, x: .73, y: .34, speed: .4 }]
  })),
  releaseGalaxySprites: vi.fn()
}));

let canvas, context, reduced, systemTheme, resizeObserver, themeObserver, frame, hidden, cleanup;

beforeEach(() => {
  vi.clearAllMocks();
  hidden = false;
  vi.spyOn(document, 'hidden', 'get').mockImplementation(() => hidden);
  vi.spyOn(Math, 'random').mockReturnValue(.5);
  reduced = { matches: false, addEventListener: vi.fn(), removeEventListener: vi.fn() };
  systemTheme = { addEventListener: vi.fn(), removeEventListener: vi.fn() };
  vi.stubGlobal('matchMedia', query => query.includes('reduced-motion') ? reduced : systemTheme);
  vi.stubGlobal('requestAnimationFrame', vi.fn(callback => { frame = callback; return 12; }));
  vi.stubGlobal('cancelAnimationFrame', vi.fn());
  vi.stubGlobal('ResizeObserver', class {
    constructor(callback) { this.callback = callback; this.observe = vi.fn(); this.disconnect = vi.fn(); resizeObserver = this; }
  });
  vi.stubGlobal('MutationObserver', class {
    constructor(callback) { this.callback = callback; this.observe = vi.fn(); this.disconnect = vi.fn(); themeObserver = this; }
  });
  currentTheme.mockReturnValue('dark');
  canvas = document.createElement('canvas');
  canvas.getBoundingClientRect = () => ({ width: 1000, height: 700 });
  context = { clearRect: vi.fn(), setTransform: vi.fn(), drawImage: vi.fn(), beginPath: vi.fn(), arc: vi.fn(), fill: vi.fn() };
  canvas.getContext = () => context;
});

afterEach(() => {
  cleanup?.();
  cleanup = null;
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

it('déplace les étoiles et les galaxies vers la gauche sans agrandir les étoiles', () => {
  cleanup = createGalaxyScene(canvas);
  frame(100);
  const before = context.arc.mock.calls.at(-1);
  const galaxyBefore = context.drawImage.mock.calls.at(-1);
  frame(116);
  const after = context.arc.mock.calls.at(-1);
  const galaxyAfter = context.drawImage.mock.calls.at(-1);
  expect(after[0]).toBeLessThan(before[0]);
  expect(after.slice(1)).toEqual(before.slice(1));
  expect(galaxyAfter[1]).toBeLessThan(galaxyBefore[1]);
  expect(galaxyAfter[2]).toBe(galaxyBefore[2]);
});

it('garde une image fixe en mouvement réduit et suspend la boucle dans un onglet masqué', () => {
  reduced.matches = true;
  cleanup = createGalaxyScene(canvas);
  expect(canvas.dataset.motion).toBe('still');
  expect(context.arc).toHaveBeenCalled();
  expect(requestAnimationFrame).not.toHaveBeenCalled();
  reduced.matches = false;
  reduced.addEventListener.mock.calls[0][1]();
  expect(canvas.dataset.motion).toBe('running');
  hidden = true;
  document.dispatchEvent(new Event('visibilitychange'));
  expect(cancelAnimationFrame).toHaveBeenCalledWith(12);
  expect(canvas.dataset.motion).toBe('still');
  expect(requestAnimationFrame).toHaveBeenCalledOnce();
});

it('suit le thème et libère les observateurs, écouteurs et images en quittant la page', () => {
  cleanup = createGalaxyScene(canvas);
  expect(createGalaxySprites).toHaveBeenLastCalledWith(true);
  currentTheme.mockReturnValue('light');
  themeObserver.callback();
  expect(createGalaxySprites).toHaveBeenLastCalledWith(false);
  expect(releaseGalaxySprites).toHaveBeenCalledOnce();
  cleanup();
  cleanup = null;
  expect(resizeObserver.disconnect).toHaveBeenCalledOnce();
  expect(themeObserver.disconnect).toHaveBeenCalledOnce();
  expect(reduced.removeEventListener).toHaveBeenCalledWith('change', expect.any(Function));
  expect(systemTheme.removeEventListener).toHaveBeenCalledWith('change', expect.any(Function));
  expect(releaseGalaxySprites).toHaveBeenCalledTimes(2);
  expect(canvas.width).toBe(0);
  requestAnimationFrame.mockClear();
  document.dispatchEvent(new Event('visibilitychange'));
  expect(requestAnimationFrame).not.toHaveBeenCalled();
});

it('laisse la page fonctionner quand le dessin canvas est indisponible', () => {
  canvas.getContext = () => null;
  cleanup = createGalaxyScene(canvas);
  expect(requestAnimationFrame).not.toHaveBeenCalled();
  expect(createGalaxySprites).not.toHaveBeenCalled();
});
