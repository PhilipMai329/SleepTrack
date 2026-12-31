// Tests de la mise en forme des dates.
import { describe, expect, it } from 'vitest';
import { clock, duration, nightRange } from './format.js';

const fr = {
  Format_Clock: '{0} h {1}',
  Format_Duration: '{0} h {1}',
  Dashboard_NightOfRange: 'Nuit du {0} au {1}'
};
const t = (key, ...args) => fr[key].replace(/\{(\d+)\}/g, (m, i) => args[i]);

describe('format', () => {
  it('écrit une heure de coucher après minuit comme une heure normale', () => {
    expect(clock(23.25, t)).toBe('23 h 15');
    expect(clock(24.5, t)).toBe('0 h 30');
    expect(clock(7, t)).toBe('7 h 00');
  });

  it('écrit une durée en heures et minutes', () => {
    expect(duration(7.27, t)).toBe('7 h 16');
    expect(duration(8, t)).toBe('8 h 00');
  });

  it("nomme la nuit par la veille et le jour du lever", () => {
    expect(nightRange('2026-11-27', 'fr', t)).toBe('Nuit du 26 au 27 nov.');
    expect(nightRange('2026-12-01', 'fr', t)).toBe('Nuit du 30 nov. au 1 déc.');
  });
});
