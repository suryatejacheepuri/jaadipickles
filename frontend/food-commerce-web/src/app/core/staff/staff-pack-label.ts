/** Pack size shown on the counter cards (matches the POS mock: 300 g / 1 kg). */
export function formatPackLabel(netWeightGrams: number | null | undefined, fallbackName: string): string {
  if (netWeightGrams == null || netWeightGrams <= 0) {
    return fallbackName;
  }

  if (netWeightGrams % 1000 === 0) {
    const kg = netWeightGrams / 1000;
    return kg === 1 ? '1 kg' : `${kg} kg`;
  }

  return `${netWeightGrams} g`;
}
