import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

// These rules mirror backend/FoodCommerce.Application/Auth/AuthValidation.cs. The server remains
// authoritative; client checks exist only for fast feedback.

export const PASSWORD_MIN_LENGTH = 10;
export const PASSWORD_MAX_LENGTH = 128;

export interface PasswordRequirement {
  readonly label: string;
  readonly met: boolean;
}

export function passwordRequirements(value: string): PasswordRequirement[] {
  return [
    { label: `${PASSWORD_MIN_LENGTH}+ characters`, met: value.length >= PASSWORD_MIN_LENGTH },
    { label: 'Uppercase letter', met: /\p{Lu}/u.test(value) },
    { label: 'Lowercase letter', met: /\p{Ll}/u.test(value) },
    { label: 'Number', met: /\d/.test(value) },
    { label: 'Symbol', met: /[^\p{L}\p{N}\s]/u.test(value) },
  ];
}

export const strongPassword: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const value: string = control.value ?? '';
  if (!value) {
    return null;
  }

  if (value.length > PASSWORD_MAX_LENGTH) {
    return { passwordTooLong: true };
  }

  if (/(.)\1{3,}/.test(value)) {
    return { passwordRepeats: true };
  }

  return passwordRequirements(value).every((r) => r.met) ? null : { weakPassword: true };
};

const EMAIL_PATTERN =
  /^[^@\s]+@[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?)*\.[A-Za-z]{2,}$/;

export const emailAddress: ValidatorFn = (control) => {
  const value: string = (control.value ?? '').trim();
  return !value || EMAIL_PATTERN.test(value) ? null : { email: true };
};

/** Normalises an Indian mobile to its 10 national digits, or null when invalid. */
export function normalizeIndianMobile(input: string | null | undefined): string | null {
  if (!input) {
    return null;
  }

  let compact = input.trim().replace(/[\s\-().]/g, '');
  if (compact.startsWith('+91')) {
    compact = compact.slice(3);
  } else if (compact.length === 12 && compact.startsWith('91')) {
    compact = compact.slice(2);
  } else if (compact.length === 11 && compact.startsWith('0')) {
    compact = compact.slice(1);
  }

  return /^[6-9]\d{9}$/.test(compact) ? compact : null;
}

export const indianMobile: ValidatorFn = (control) => {
  const value: string = control.value ?? '';
  return !value || normalizeIndianMobile(value) ? null : { mobile: true };
};

/** Sign-in identifier: email address or 10-digit Indian mobile (matches backend login). */
export const emailOrIndianMobile: ValidatorFn = (control) => {
  const value: string = (control.value ?? '').trim();
  if (!value) {
    return null;
  }

  if (value.includes('@')) {
    return EMAIL_PATTERN.test(value) ? null : { email: true };
  }

  return normalizeIndianMobile(value) ? null : { loginIdentifier: true };
};

export const fullName: ValidatorFn = (control) => {
  const value: string = (control.value ?? '').trim();
  if (!value) {
    return null;
  }

  if (value.length < 2) {
    return { nameTooShort: true };
  }

  return /^[\p{L}\p{M}][\p{L}\p{M} .'-]*$/u.test(value) ? null : { nameCharacters: true };
};

/** Group validator: the two named controls must hold the same value (error set on the second). */
export function matchingFields(source: string, confirm: string): ValidatorFn {
  return (group) => {
    const a = group.get(source);
    const b = group.get(confirm);
    if (!a || !b) {
      return null;
    }

    const mismatch = !!b.value && a.value !== b.value;
    const errors = { ...(b.errors ?? {}) };
    if (mismatch) {
      errors['mismatch'] = true;
    } else {
      delete errors['mismatch'];
    }

    b.setErrors(Object.keys(errors).length ? errors : null);
    return null;
  };
}

const MESSAGES: Record<string, string | ((label: string) => string)> = {
  required: (label) => `${label} is required.`,
  email: 'Enter a valid email address.',
  mobile: 'Enter a valid 10-digit Indian mobile number.',
  loginIdentifier: 'Enter a valid email address or 10-digit mobile number.',
  weakPassword: 'Use at least 10 characters with upper and lower case letters, a number and a symbol.',
  passwordTooLong: `Password must be at most ${PASSWORD_MAX_LENGTH} characters.`,
  passwordRepeats: 'Avoid repeating the same character 4 or more times in a row.',
  mismatch: 'Passwords do not match.',
  nameTooShort: 'Full name must be at least 2 characters.',
  nameCharacters: 'Use letters, spaces, apostrophes, dots and hyphens only.',
  maxlength: (label) => `${label} is too long.`,
  server: '',
};

/**
 * First user-facing message for a control, shown only once the user has interacted with it
 * (touched) or tried to submit. Server-provided messages are stored under the `server` key.
 */
export function controlError(control: AbstractControl | null, label: string, submitted: boolean): string | null {
  if (!control || !control.errors || !(control.touched || submitted)) {
    return null;
  }

  if (typeof control.errors['server'] === 'string') {
    return control.errors['server'];
  }

  for (const key of Object.keys(control.errors)) {
    const message = MESSAGES[key];
    if (message) {
      return typeof message === 'function' ? message(label) : message;
    }
  }

  return `${label} is invalid.`;
}
