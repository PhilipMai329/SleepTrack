// Tests des règles de saisie.
import { describe, expect, it } from 'vitest';
import { habitBody, habitForm, minutesInBed, nightBody, nightForm, nightTimes, validateHabit, validateNight } from './entries.js';

const filledNight = {
  date: '2026-11-27',
  bed: '23:10',
  wake: '07:05',
  sleepOnsetMinutes: '20',
  awakenings: '1',
  qualityRating: '8',
  refreshmentRating: '7',
  notes: '  Chambre chaude. ',
  dreamJournal: ''
};

describe('nuits', () => {
  it('place un coucher du soir la veille du réveil', () => {
    expect(nightTimes('2026-11-27', '23:10', '07:05')).toEqual({ bedTime: '2026-11-26T23:10:00', wakeTime: '2026-11-27T07:05:00' });
    expect(nightTimes('2026-12-01', '22:30', '06:30').bedTime).toBe('2026-11-30T22:30:00');
  });

  it('garde un coucher après minuit le jour du réveil', () => {
    expect(nightTimes('2026-11-27', '00:20', '06:40').bedTime).toBe('2026-11-27T00:20:00');
  });

  it('envoie des nombres et des notes sans espaces inutiles', () => {
    const body = nightBody(filledNight);
    expect(body).toMatchObject({ date: '2026-11-27', sleepOnsetMinutes: 20, awakenings: 1, qualityRating: 8, refreshmentRating: 7, notes: 'Chambre chaude.', dreamJournal: null });
    expect(minutesInBed(body)).toBe(7 * 60 + 55);
  });

  it('accepte une nuit complète', () => {
    expect(validateNight(filledNight, [], undefined)).toEqual({});
  });

  it('signale avec les clés des resx les champs vides ou hors bornes', () => {
    const errors = validateNight({ ...filledNight, date: '', sleepOnsetMinutes: '', awakenings: '51', qualityRating: '', refreshmentRating: '2.5' }, [], undefined);
    expect(errors).toEqual({
      date: 'SleepEntry_Date_Required',
      sleepOnsetMinutes: 'SleepEntry_SleepOnsetMinutes_Range',
      awakenings: 'SleepEntry_Awakenings_Range',
      qualityRating: 'SleepEntry_QualityRating_Range',
      refreshmentRating: 'SleepEntry_RefreshmentRating_Range'
    });
  });

  it('refuse un réveil à la même heure que le coucher', () => {
    expect(validateNight({ ...filledNight, wake: '23:10' }, [], undefined).wakeTime).toBe('SleepEntry_WakeTime_AfterBedTime');
  });

  it('refuse une deuxième nuit à la même date, sauf la nuit modifiée elle-même', () => {
    const entries = [{ id: 'a', date: '2026-11-27' }];
    expect(validateNight(filledNight, entries, undefined).date).toBe('SleepEntry_Date_Duplicate');
    expect(validateNight(filledNight, entries, 'a').date).toBeUndefined();
  });

  it('reprend les heures de la dernière nuit pour une nouvelle saisie', () => {
    const last = { bedTime: '2026-11-25T23:20:00', wakeTime: '2026-11-26T06:55:00' };
    expect(nightForm(null, '2026-11-27', last)).toMatchObject({ date: '2026-11-27', bed: '23:20', wake: '06:55', qualityRating: '' });
  });
});

describe('habitudes', () => {
  const filled = { date: '2026-11-26', caffeineLastTime: '6', screenMinutesBeforeBed: '30', alcoholDrinks: '0', exerciseMinutes: '45', napMinutes: '0', stressLevel: '4', notes: '' };

  it('accepte une journée complète et envoie des nombres', () => {
    expect(validateHabit(filled, [], undefined)).toEqual({});
    expect(habitBody(filled)).toEqual({ date: '2026-11-26', caffeineLastTime: 6, screenMinutesBeforeBed: 30, alcoholDrinks: 0, exerciseMinutes: 45, napMinutes: 0, stressLevel: 4, notes: null });
  });

  it('exige un niveau de stress et respecte les bornes de l’API', () => {
    const errors = validateHabit({ ...filled, stressLevel: '', caffeineLastTime: '25', notes: 'x'.repeat(1001) }, [], undefined);
    expect(errors).toEqual({ stressLevel: 'HabitEntry_StressLevel_Range', caffeineLastTime: 'HabitEntry_CaffeineLastTime_Range', notes: 'HabitEntry_Notes_MaxLength' });
  });

  it('refuse une deuxième journée à la même date', () => {
    expect(validateHabit(filled, [{ id: 'b', date: '2026-11-26' }], undefined).date).toBe('HabitEntry_Date_Duplicate');
  });

  it('remplit le formulaire d’une journée existante', () => {
    expect(habitForm({ date: '2026-11-26', caffeineLastTime: 6, screenMinutesBeforeBed: 30, alcoholDrinks: 1, exerciseMinutes: 0, napMinutes: 20, stressLevel: 5, notes: null }, 'x')).toMatchObject({ date: '2026-11-26', alcoholDrinks: '1', stressLevel: '5', notes: '' });
  });
});
