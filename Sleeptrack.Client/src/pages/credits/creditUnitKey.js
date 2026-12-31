// Mot crédit au singulier ou au pluriel.
export const creditUnitKey = (balance) =>
  balance === 0 ? 'Credits_Unit_Zero' : balance === 1 ? 'Credits_Unit_One' : 'Credits_Unit_Many';
