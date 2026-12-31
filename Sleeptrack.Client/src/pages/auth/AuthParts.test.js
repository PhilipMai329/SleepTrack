// Tests des éléments de connexion.
import { describe, expect, it } from 'vitest';
import { emailError, passwordError } from './AuthParts.jsx';

const t = (key, ...args) => (args.length ? `${key}:${args.join('|')}` : key);

describe('passwordError', () => {
  it('accepte un mot de passe qui respecte les règles de l’API', () => {
    expect(passwordError('Secret123!', t, 'fr')).toBeNull();
  });

  it('nomme ce qui manque, comme la maquette', () => {
    expect(passwordError('sommeil2026', t, 'fr')).toBe('Password_Add:Password_Part_Upper et Password_Part_Symbol');
  });

  it('signale un mot de passe trop court', () => {
    expect(passwordError('Ab1!', t, 'fr')).toBe('Password_TooShort');
    expect(passwordError('', t, 'fr')).toBe('Account_Password_Required');
  });
});

describe('emailError', () => {
  it('demande une adresse complète', () => {
    expect(emailError('', t)).toBe('Login_Email_Required');
    expect(emailError('camille', t)).toBe('Login_Email_Invalid');
    expect(emailError(' camille@exemple.com ', t)).toBeNull();
  });
});
