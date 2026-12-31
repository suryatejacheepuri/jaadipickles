/** "Wheat Halwa500 g" → "Wheat Halwa (500 g)" for counter readability. */
export function formatPackLabelReadable(label: string): string {
  const trimmed = label.trim();
  if (!trimmed) {
    return trimmed;
  }

  const weightOnly = /^(\d+(?:\.\d+)?)\s*(g|kg)\s*$/i.exec(trimmed);
  if (weightOnly) {
    return formatWeightToken(Number(weightOnly[1]), weightOnly[2]);
  }

  const glued = /^(.+?\D)(\d+(?:\.\d+)?)\s*(g|kg)\s*$/i.exec(trimmed);
  if (glued) {
    const base = glued[1].trim();
    const weight = formatWeightToken(Number(glued[2]), glued[3]);
    return base ? `${base} (${weight})` : weight;
  }

  return trimmed;
}

function formatWeightToken(amount: number, unit: string): string {
  if (unit.toLowerCase() === 'kg') {
    return amount === 1 ? '1 kg' : `${amount} kg`;
  }

  return `${amount} g`;
}

/** Pack size shown on the counter cards (matches the POS mock: 300 g / 1 kg). */
export function formatPackLabel(netWeightGrams: number | null | undefined, fallbackName: string): string {
  if (netWeightGrams == null || netWeightGrams <= 0) {
    return formatPackLabelReadable(fallbackName);
  }

  if (netWeightGrams % 1000 === 0) {
    const kg = netWeightGrams / 1000;
    return kg === 1 ? '1 kg' : `${kg} kg`;
  }

  return `${netWeightGrams} g`;
}
