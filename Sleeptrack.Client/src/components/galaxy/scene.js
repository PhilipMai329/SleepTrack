// Scène du fond de galaxie.
import { currentTheme } from '../../theme.js';
import { createGalaxySprites, releaseGalaxySprites } from './sprites.js';

const SETTINGS = { speed: 8, brightness: .94, fog: .04 };
const wrap = (value, span) => ((value % span) + span) % span;

export function createGalaxyScene(canvas) {
  const context = canvas?.getContext('2d');
  if (!context) return () => {};

  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)');
  const systemTheme = window.matchMedia('(prefers-color-scheme: dark)');
  let dark = currentTheme() === 'dark';
  let sprites = createGalaxySprites(dark);
  let width = 1;
  let height = 1;
  let stars = [];
  let time = 0;
  let last = null;
  let frameId = null;

  function draw() {
    context.clearRect(0, 0, width, height);
    context.globalAlpha = SETTINGS.fog;
    for (const cloud of sprites.fog) {
      const x = wrap(cloud.x * width + 600 - time * SETTINGS.speed * cloud.speed, width + 1200) - 600;
      context.drawImage(cloud.image, x - cloud.image.width / 2, height * cloud.y - cloud.image.height / 2);
    }
    context.globalAlpha = SETTINGS.brightness;
    for (const galaxy of sprites.galaxies) {
      const x = wrap(galaxy.x * width + 400 - time * SETTINGS.speed * galaxy.speed, width + 800) - 400;
      context.drawImage(galaxy.image, x - galaxy.image.width / 2, height * galaxy.y - galaxy.image.height / 2);
    }
    for (const star of stars) {
      const x = wrap(star.x - time * SETTINGS.speed * star.layer, width + 12) - 6;
      context.globalAlpha = star.alpha * SETTINGS.brightness;
      context.fillStyle = dark ? (star.warm ? '#fff0d8' : '#e8ddff') : (star.warm ? '#927287' : '#8667a5');
      context.beginPath();
      context.arc(x, star.y, star.radius, 0, Math.PI * 2);
      context.fill();
      if (star.radius > 1.45) {
        context.globalAlpha *= .13;
        context.beginPath();
        context.arc(x, star.y, star.radius * 3.5, 0, Math.PI * 2);
        context.fill();
      }
    }
    context.globalAlpha = 1;
  }

  function resize() {
    const bounds = canvas.getBoundingClientRect();
    width = Math.max(1, bounds.width);
    height = Math.max(1, bounds.height);
    const ratio = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.round(width * ratio);
    canvas.height = Math.round(height * ratio);
    context.setTransform(ratio, 0, 0, ratio, 0, 0);
    stars = Array.from({ length: 340 }, () => ({
      x: Math.random() * (width + 12), y: Math.random() * height,
      radius: .45 + Math.random() * 1.25, alpha: .4 + Math.random() * .6,
      layer: .35 + Math.random() * 1.15, warm: Math.random() > .85
    }));
    draw();
  }

  function frame(now) {
    if (last !== null) time += Math.min((now - last) / 1000, .05);
    last = now;
    draw();
    frameId = requestAnimationFrame(frame);
  }

  function syncMotion() {
    if (frameId !== null) cancelAnimationFrame(frameId);
    frameId = null;
    last = null;
    const running = !document.hidden && !reduced.matches;
    canvas.dataset.motion = running ? 'running' : 'still';
    if (running) frameId = requestAnimationFrame(frame);
    else draw();
  }

  function updateTheme() {
    const nextDark = currentTheme() === 'dark';
    if (nextDark === dark) return;
    dark = nextDark;
    releaseGalaxySprites(sprites);
    sprites = createGalaxySprites(dark);
    draw();
  }

  const resizeObserver = new ResizeObserver(resize);
  const themeObserver = new MutationObserver(updateTheme);
  resizeObserver.observe(canvas);
  themeObserver.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
  reduced.addEventListener('change', syncMotion);
  systemTheme.addEventListener('change', updateTheme);
  document.addEventListener('visibilitychange', syncMotion);
  resize();
  syncMotion();

  return () => {
    if (frameId !== null) cancelAnimationFrame(frameId);
    resizeObserver.disconnect();
    themeObserver.disconnect();
    reduced.removeEventListener('change', syncMotion);
    systemTheme.removeEventListener('change', updateTheme);
    document.removeEventListener('visibilitychange', syncMotion);
    releaseGalaxySprites(sprites);
    canvas.width = canvas.height = 0;
  };
}
