// Tests du bouton clair ou sombre.
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import ThemeToggle from './ThemeToggle.jsx';
import { THEME_KEY, currentTheme } from '../theme.js';

vi.mock('../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ t: (key) => key })
}));

function mockSystem(dark) {
  window.matchMedia = vi.fn().mockReturnValue({ matches: dark, addEventListener: vi.fn(), removeEventListener: vi.fn() });
}

describe('ThemeToggle', () => {
  beforeEach(() => {
    localStorage.clear();
    delete document.documentElement.dataset.theme;
    mockSystem(false);
  });
  afterEach(() => {
    cleanup();
    delete window.matchMedia;
  });

  it('suit le thème du système sans choix enregistré', () => {
    mockSystem(true);
    expect(currentTheme()).toBe('dark');
    render(<ThemeToggle />);
    expect(screen.getByRole('button', { name: 'Nav_ThemeDark' })).toHaveAttribute('aria-pressed', 'true');
  });

  it('passe en sombre, mémorise le choix et pose data-theme', () => {
    render(<ThemeToggle />);
    const button = screen.getByRole('button', { name: 'Nav_ThemeDark' });
    expect(button).toHaveAttribute('aria-pressed', 'false');
    fireEvent.click(button);
    expect(button).toHaveAttribute('aria-pressed', 'true');
    expect(localStorage.getItem(THEME_KEY)).toBe('dark');
    expect(document.documentElement.dataset.theme).toBe('dark');
    expect(document.querySelector('meta[name="theme-color"]').content).toBe('#2A2150');
  });

  it('revient en clair au deuxième clic', () => {
    localStorage.setItem(THEME_KEY, 'dark');
    render(<ThemeToggle />);
    fireEvent.click(screen.getByRole('button', { name: 'Nav_ThemeDark' }));
    expect(localStorage.getItem(THEME_KEY)).toBe('light');
    expect(document.documentElement.dataset.theme).toBe('light');
  });
});
