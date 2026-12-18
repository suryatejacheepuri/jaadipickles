import * as path from 'node:path';
import { fileURLToPath } from 'node:url';

const testsDir = path.dirname(fileURLToPath(import.meta.url));

/** CI sets SCREENSHOT_DIR; local runs default under tests/FoodCommerce.E2ETests/screenshots. */
export function screenshotPhaseDir(phase: string, envOverrideKey?: string): string {
  const override = envOverrideKey ? process.env[envOverrideKey] : undefined;
  if (override) {
    return override;
  }

  const base = process.env['SCREENSHOT_DIR'] ?? path.join(testsDir, '..', 'screenshots');
  return path.join(base, phase);
}