// Règles de saisie des nuits et des habitudes.
import { addDays, parseDate, toIsoDate } from '../../format.js';

export const NIGHT_LIMITS = {
  sleepOnsetMinutes: [0, 720, 'SleepEntry_SleepOnsetMinutes_Range'],
  awakenings: [0, 50, 'SleepEntry_Awakenings_Range'],
  qualityRating: [1, 10, 'SleepEntry_QualityRating_Range'],
  refreshmentRating: [1, 10, 'SleepEntry_RefreshmentRating_Range']
};
export const NIGHT_TEXT_LIMITS = { notes: [1000, 'SleepEntry_Notes_MaxLength'], dreamJournal: [4000, 'SleepEntry_DreamJournal_MaxLength'] };

export const HABIT_LIMITS = {
  caffeineLastTime: [0, 24, 'HabitEntry_CaffeineLastTime_Range'],
  screenMinutesBeforeBed: [0, 360, 'HabitEntry_ScreenMinutesBeforeBed_Range'],
  alcoholDrinks: [0, 30, 'HabitEntry_AlcoholDrinks_Range'],
  exerciseMinutes: [0, 480, 'HabitEntry_ExerciseMinutes_Range'],
  napMinutes: [0, 360, 'HabitEntry_NapMinutes_Range'],
  stressLevel: [1, 10, 'HabitEntry_StressLevel_Range']
};
export const HABIT_TEXT_LIMITS = { notes: [1000, 'HabitEntry_Notes_MaxLength'] };

const isDate = (value) => /^\d{4}-\d{2}-\d{2}$/.test(value ?? '');
const isTime = (value) => /^\d{2}:\d{2}$/.test(value ?? '');

export function toInt(value) {
  const text = String(value ?? '').trim();
  return /^\d+$/.test(text) ? Number(text) : null;
}

function checkRanges(form, limits, textLimits, errors) {
  for (const [field, [min, max, key]] of Object.entries(limits)) {
    const value = toInt(form[field]);
    if (value === null || value < min || value > max) errors[field] = key;
  }
  for (const [field, [max, key]] of Object.entries(textLimits)) {
    if ((form[field] ?? '').length > max) errors[field] = key;
  }
}

export function nightTimes(date, bed, wake) {
  const bedDay = bed > wake ? toIsoDate(addDays(parseDate(date), -1)) : date;
  return { bedTime: `${bedDay}T${bed}:00`, wakeTime: `${date}T${wake}:00` };
}

export const timeOf = (value) => (value ?? '').slice(11, 16);

export function minutesInBed(entry) {
  return Math.round((new Date(entry.wakeTime) - new Date(entry.bedTime)) / 60000);
}

export const sameDay = (entries, date, id) => entries.find((entry) => entry.date === date && entry.id !== id) ?? null;

export function validateNight(form, entries, id) {
  const errors = {};
  if (!isDate(form.date)) errors.date = 'SleepEntry_Date_Required';
  else if (sameDay(entries, form.date, id)) errors.date = 'SleepEntry_Date_Duplicate';
  if (!isTime(form.bed)) errors.bedTime = 'SleepEntry_BedTime_Required';
  if (!isTime(form.wake)) errors.wakeTime = 'SleepEntry_WakeTime_Required';
  else if (form.bed === form.wake) errors.wakeTime = 'SleepEntry_WakeTime_AfterBedTime';
  checkRanges(form, NIGHT_LIMITS, NIGHT_TEXT_LIMITS, errors);
  return errors;
}

export function validateHabit(form, entries, id) {
  const errors = {};
  if (!isDate(form.date)) errors.date = 'HabitEntry_Date_Required';
  else if (sameDay(entries, form.date, id)) errors.date = 'HabitEntry_Date_Duplicate';
  checkRanges(form, HABIT_LIMITS, HABIT_TEXT_LIMITS, errors);
  return errors;
}

export function nightBody(form) {
  return {
    date: form.date,
    ...nightTimes(form.date, form.bed, form.wake),
    sleepOnsetMinutes: toInt(form.sleepOnsetMinutes),
    awakenings: toInt(form.awakenings),
    qualityRating: toInt(form.qualityRating),
    refreshmentRating: toInt(form.refreshmentRating),
    notes: form.notes.trim() || null,
    dreamJournal: form.dreamJournal.trim() || null
  };
}

export function habitBody(form) {
  const body = { date: form.date, notes: form.notes.trim() || null };
  for (const field of Object.keys(HABIT_LIMITS)) body[field] = toInt(form[field]);
  return body;
}

export function nightForm(entry, date, last) {
  if (entry) {
    return {
      date: entry.date,
      bed: timeOf(entry.bedTime),
      wake: timeOf(entry.wakeTime),
      sleepOnsetMinutes: String(entry.sleepOnsetMinutes),
      awakenings: String(entry.awakenings),
      qualityRating: String(entry.qualityRating),
      refreshmentRating: String(entry.refreshmentRating),
      notes: entry.notes ?? '',
      dreamJournal: entry.dreamJournal ?? ''
    };
  }
  return {
    date,
    bed: last ? timeOf(last.bedTime) : '',
    wake: last ? timeOf(last.wakeTime) : '',
    sleepOnsetMinutes: '',
    awakenings: '',
    qualityRating: '',
    refreshmentRating: '',
    notes: '',
    dreamJournal: ''
  };
}

export function habitForm(entry, date) {
  const form = { date: entry?.date ?? date, notes: entry?.notes ?? '' };
  for (const field of Object.keys(HABIT_LIMITS)) form[field] = entry ? String(entry[field]) : '';
  return form;
}

export function requestedDate(searchParams) {
  const value = searchParams.get('date');
  return isDate(value) ? value : toIsoDate(new Date());
}
